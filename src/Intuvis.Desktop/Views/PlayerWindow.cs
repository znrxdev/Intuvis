using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using Avalonia.Styling;
using AvaloniaEdit;
using Intuvis.Core;
using Intuvis.Desktop.Import;
using Intuvis.Desktop.Motion;
using Intuvis.Desktop.Rendering;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop.Views;

internal sealed partial class PlayerWindow : Window
{
    private PresentationSession? _session;
    private PresentationView? _view;
    private CancellationTokenSource? _pendingImport;
    private bool _closed;
    private bool _pickerOpen;
    private int _pickerGeneration;
    private bool _immersive;
    private readonly AnimationPreferences _preferences;

    public PlayerWindow(StartupRequest startup) : this(startup, AnimationPreferences.Load()) { }

    internal PlayerWindow(StartupRequest startup, AnimationPreferences preferences)
    {
        _preferences = preferences;
        ApplyThemePreference();
        ActualThemeVariantChanged += (_, _) => PlayerTheme.SetLight(ActualThemeVariant == ThemeVariant.Light);
        Activated += (_, _) => { if (!SemanticMotionAllowed) _view?.StopAndSettle(); };
        BuildWindow();
        ConfigureAmbientMotion();
        UpdateSessionControls(null);
        AddHandler(KeyDownEvent, OnPlayerKeyDown, RoutingStrategies.Tunnel);

        Opened += async (_, _) =>
        {
            if (startup.Error is not null) ShowError(startup.Error);
            else if (startup.Path is not null) await LoadAsync(token => LocalInput.ReadFileAsync(startup.Path, token));
        };
        Closed += (_, _) =>
        {
            _closed = true;
            CancelImport();
            _view?.Dispose();
            _view = null;
            _ambientMotion?.Dispose();
            _workspaceAmbient.Dispose();
        };
    }

    private async Task OpenAsync()
    {
        if (_pickerOpen || _closed) return;
        _pickerOpen = true;
        _open.IsEnabled = _welcomeOpen.IsEnabled = false;
        var generation = ++_pickerGeneration;
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Open local presentation", AllowMultiple = false,
                FileTypeFilter = [new FilePickerFileType("JSON presentations") { Patterns = ["*.json"] }]
            });
            var item = files.FirstOrDefault();
            if (item is null || _closed || generation != _pickerGeneration) return;
            var path = item.TryGetLocalPath();
            if (path is null) { ShowError("Choose a local JSON file."); return; }
            await LoadAsync(token => LocalInput.ReadFileAsync(path, token));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            if (generation == _pickerGeneration && !_closed) ShowError("The file picker could not open the document.");
        }
        finally
        {
            _pickerOpen = false;
            if (!_closed) _open.IsEnabled = _welcomeOpen.IsEnabled = true;
        }
    }

    private async Task PasteAsync()
    {
        ++_pickerGeneration;
        await LoadAsync(async token =>
        {
            var text = await (Clipboard?.TryGetTextAsync() ?? Task.FromResult<string?>(null));
            token.ThrowIfCancellationRequested();
            if (text is null) throw new InvalidDataException("The clipboard has no plain-text JSON.");
            return LocalInput.EncodeClipboard(text);
        });
    }

    // Keep the selected deck visible while validating a replacement off the UI thread.
    private async Task LoadAsync(Func<CancellationToken, Task<ReadOnlyMemory<byte>>> acquire)
    {
        CancelImport();
        if (_closed) return;
        var request = new CancellationTokenSource();
        _pendingImport = request;
        var token = request.Token;
        _busy.IsVisible = true;
        _importError.IsVisible = false;
        try
        {
            var bytes = await acquire(token);
            var result = await Task.Run(() => PresentationLoader.Load(bytes, token), token);
            if (_pendingImport != request || token.IsCancellationRequested || _closed) return;
            if (!result.Success)
            {
                ShowError(string.Join("\n", result.Diagnostics.Select(d => $"{d.Code} • {d.Path}: {d.Message}")));
                return;
            }
            var candidate = new PresentationSession(result.Document!);
            ApplyView(CreatePresentationView(candidate.Current), candidate);
            _lastTransitionFrom = null;
            _reading.Focus();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.EncoderFallbackException)
        {
            if (_pendingImport == request && !_closed)
                ShowError(ex is InvalidDataException or System.Text.EncoderFallbackException
                    ? ex is InvalidDataException ? ex.Message : "Clipboard contains invalid Unicode."
                    : "Could not read the selected local JSON file.");
        }
        catch (Exception)
        {
            if (_pendingImport == request && !_closed) ShowError("The presentation could not be rendered. The prior deck is unchanged.");
        }
        finally
        {
            if (_pendingImport == request)
            {
                _pendingImport = null;
                _busy.IsVisible = false;
            }
            request.Dispose();
        }
    }

    private void CancelImport()
    {
        var pending = _pendingImport;
        _pendingImport = null;
        pending?.Cancel();
    }

    private void ApplyView(PresentationView view, PresentationSession candidate, bool preserveReadingOffset = false)
    {
        var prior = _view;
        prior?.StopAndSettle();
        var priorContent = _lesson.Content;
        var priorOffset = _reading.Offset;
        try
        {
            _lesson.Content = view.Content;
            if (!preserveReadingOffset) _reading.Offset = default;
        }
        catch
        {
            _lesson.Content = priorContent;
            _reading.Offset = priorOffset;
            view.Dispose();
            throw;
        }

        // Commit only after successful view construction and attachment.
        _refocusFlyout?.Hide();
        _view = view;
        _session = candidate;
        _ambientMotion?.SetGrids(view.Grids);
        UpdateSessionControls(candidate);
        view.UpdateViewport(_reading.Bounds.Height, _immersive);
        try { view.Start(); }
        catch (Exception ex) { view.StopAndSettle(); System.Diagnostics.Trace.WriteLine($"Animation skipped: {ex.GetType().Name}"); }
        try { prior?.Dispose(); }
        catch (Exception ex) { System.Diagnostics.Trace.WriteLine($"Prior view cleanup failed: {ex.GetType().Name}"); }
    }

    private void Move(int direction)
    {
        Navigate(session => direction < 0 ? session.MovePrevious() : session.MoveNext(), animate: true);
    }

    private void SelectSlide(int index)
    {
        if (_session is { } session && index != session.SlideIndex)
            Navigate(state => state.MoveTo(index, 0), animate: false);
    }

    private void SelectStep(int index)
    {
        if (_session is { } session && index >= 0)
            Navigate(state => state.MoveTo(state.SlideIndex, index), animate: Math.Abs(session.StepIndex - index) == 1);
    }

    private void Restart() => Navigate(session => session.Restart(), animate: false, preserveWithinSlide: false);

    private void Navigate(Func<PresentationSession, bool> select, bool animate, bool preserveWithinSlide = true)
    {
        if (_session is not { } session) return;
        var previous = session.Current;
        if (!select(session)) return;
        _view?.StopAndSettle();
        try
        {
            ApplyView(CreatePresentationView(session.Current, previous, animate && SemanticMotionAllowed), session,
                preserveReadingOffset: preserveWithinSlide && previous.SlideIndex == session.SlideIndex);
            _lastTransitionFrom = animate ? previous : null;
        }
        catch (Exception)
        {
            session.MoveTo(previous.SlideIndex, previous.StepIndex);
            SynchronizeNavigation(session);
            ShowError("Could not render this presentation state.");
        }
    }

    private void CloseDeck()
    {
        ++_pickerGeneration;
        CancelImport();
        _busy.IsVisible = false;
        _session = null;
        _refocusFlyout?.Hide();
        _lastTransitionFrom = null;
        _ambientMotion?.SetGrids([]);
        _view?.Dispose();
        _view = null;
        _lesson.Content = null;
        _importError.IsVisible = false;
        UpdateSessionControls(null);
        OnAmbientPreferenceChanged();
        _welcomeOpen.Focus();
    }

    private void ShowError(string message)
    {
        if (_closed) return;
        _diagnosticText.Text = message;
        _importError.IsVisible = true;
    }

    private void SetImmersive(bool enabled)
    {
        if (enabled && _session is null || _immersive == enabled) return;
        // Mode only changes chrome visibility. The session, view and reading offset stay in place.
        _immersive = enabled;
        _standardChrome.IsVisible = !enabled;
        _immersiveExit.IsVisible = enabled;
        _closePresentation.IsVisible = !enabled;
        _explorerOverlay = false;
        UpdateExplorerVisibility();
        UpdateLearningPage();
        _view?.UpdateViewport(_reading.Bounds.Height, _immersive);
        (enabled ? _immersiveExit : _immersiveEntry).Focus();
    }

    private async void OnPlayerKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers == KeyModifiers.None)
        {
            if (e.Key == Key.Escape && _explorerOverlay)
            {
                e.Handled = true;
                CloseExplorerOverlay();
                return;
            }
            if (e.Key == Key.Escape && _immersive || e.Key == Key.F11 && _session is not null)
            {
                e.Handled = true;
                SetImmersive(e.Key == Key.F11 && !_immersive);
                return;
            }
        }
        if (e.Key == Key.O && e.KeyModifiers == KeyModifiers.Control)
        {
            e.Handled = true;
            await OpenAsync();
            return;
        }
        if (e.Key == Key.R && e.KeyModifiers == KeyModifiers.Control && _session is not null)
        {
            e.Handled = true;
            _refocusFlyout?.ShowAt(_refocus);
            return;
        }
        if (e.KeyModifiers != KeyModifiers.None || e.Key is not (Key.Left or Key.Right)) return;
        if (e.Source is Avalonia.Visual source && (source is TextEditor or TextBox or SelectableTextBlock ||
            source.GetVisualAncestors().Any(v => v is TextEditor or TextBox or SelectableTextBlock ||
                v == _steps || v == _slides ||
                v is ScrollViewer && v != _reading))) return;
        if (ReferenceEquals(e.Source, _steps) || ReferenceEquals(e.Source, _slides)) return;
        e.Handled = true;
        Move(e.Key == Key.Left ? -1 : 1);
    }

    private PresentationView CreatePresentationView(ResolvedState state, ResolvedState? previous = null, bool animate = false) =>
        new(state, previous, animate, _preferences.Reading, _preferences.GuidedFocus);

    private bool SemanticMotionAllowed => _preferences.Enabled && MotionAccessibility.AllowsAnimations;

    private void ApplyThemePreference()
    {
        _view?.StopAndSettle();
        var variant = _preferences.Theme switch
        {
            ThemePreference.Light => ThemeVariant.Light,
            ThemePreference.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default
        };
        if (Application.Current is { } app) app.RequestedThemeVariant = variant;
        RequestedThemeVariant = variant;
        PlayerTheme.SetLight(ActualThemeVariant == ThemeVariant.Light);
    }

    private void OnReadingPreferencesChanged()
    {
        if (_session is not { } session) return;
        try
        {
            ApplyView(CreatePresentationView(session.Current), session, preserveReadingOffset: true);
        }
        catch (Exception)
        {
            ShowError("Could not apply the reading preferences.");
        }
    }
}
