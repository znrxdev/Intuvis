using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using AvaloniaEdit;
using Intuvis.Core;
using Intuvis.Desktop.Import;
using Intuvis.Desktop.Motion;
using Intuvis.Desktop.Rendering;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop.Views;

internal sealed class PlayerWindow : Window
{
    private readonly TextBlock _title = new() { Text = "Intuvis", FontSize = PlayerTheme.TitleSize, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _slide = new() { FontSize = PlayerTheme.HeadingSize, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _position = new() { Text = "No presentation open", VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, FontSize = 13 };
    private readonly Button _open = new() { Content = "Open JSON" };
    private readonly Button _paste = new() { Content = "Paste JSON" };
    private readonly Button _close = new() { Content = "Close deck", IsEnabled = false };
    private readonly Button _previous = new() { Content = "Previous", IsEnabled = false };
    private readonly Button _next = new() { Content = "Next", IsEnabled = false };
    private readonly Button _restart = new() { Content = "Restart", IsEnabled = false };
    private readonly ScrollViewer _reading = new() { HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
    private readonly Border _importError = new() { IsVisible = false, Padding = new Thickness(12), CornerRadius = new CornerRadius(6), Background = new SolidColorBrush(Color.Parse("#493130")) };
    private readonly TextBlock _diagnosticText = new() { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.PeachPuff };
    private PresentationSession? _session;
    private PresentationView? _view;
    private CancellationTokenSource? _pendingImport;
    private bool _closed;
    private bool _pickerOpen;
    private int _pickerGeneration;
    private readonly AnimationPreferences _preferences;
    private readonly CheckBox _animations = new() { Content = "Enable animations", VerticalAlignment = VerticalAlignment.Center };

    public PlayerWindow(StartupRequest startup) : this(startup, AnimationPreferences.Load()) { }

    internal PlayerWindow(StartupRequest startup, AnimationPreferences preferences)
    {
        _preferences = preferences;
        _animations.IsChecked = preferences.Enabled;
        _next.Background = PlayerTheme.Accent;
        _next.Foreground = PlayerTheme.AccentForeground;
        _next.FontWeight = FontWeight.SemiBold;
        Title = "Intuvis";
        Background = PlayerTheme.Background;
        Foreground = PlayerTheme.Text;
        FontFamily = PlayerTheme.ReadingFont;
        Width = 1100; Height = 760; MinWidth = 520; MinHeight = 480;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        var toolbar = new WrapPanel { Orientation = Orientation.Horizontal, ItemWidth = double.NaN, ItemHeight = double.NaN };
        foreach (var button in new[] { _open, _paste, _close })
        {
            button.Margin = new Thickness(0, 0, PlayerTheme.SpacingSm, PlayerTheme.SpacingXs);
            button.MinHeight = PlayerTheme.ControlMinHeight;
            toolbar.Children.Add(button);
        }
        toolbar.Children.Add(_animations);
        var header = new StackPanel { Spacing = PlayerTheme.SpacingSm, Margin = new Thickness(PlayerTheme.ContentPadding, 16, PlayerTheme.ContentPadding, 10) };
        header.Children.Add(_title);
        header.Children.Add(toolbar);
        header.Children.Add(_status);

        _importError.Margin = new Thickness(PlayerTheme.ContentPadding, 0, PlayerTheme.ContentPadding, PlayerTheme.SpacingSm);
        _importError.Child = new ScrollViewer { Content = _diagnosticText, MaxHeight = 160 };
        // The reading ScrollViewer owns the flexible area, not an unbounded stack.
        var content = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,Auto,*,Auto") };
        content.Children.Add(new Border { Child = header, Background = PlayerTheme.Surface });
        Grid.SetRow(_importError, 1); content.Children.Add(_importError);
        _slide.Margin = new Thickness(PlayerTheme.ContentPadding, PlayerTheme.SpacingLg, PlayerTheme.ContentPadding, PlayerTheme.SpacingXs);
        Grid.SetRow(_slide, 2); content.Children.Add(_slide);
        _reading.Margin = new Thickness(PlayerTheme.ContentPadding, PlayerTheme.SpacingSm, PlayerTheme.ContentPadding, PlayerTheme.SpacingMd);
        Grid.SetRow(_reading, 3); content.Children.Add(_reading);
        var nav = new WrapPanel { Margin = new Thickness(PlayerTheme.ContentPadding, PlayerTheme.SpacingMd, PlayerTheme.ContentPadding, PlayerTheme.SpacingSm) };
        foreach (var item in new Control[] { _previous, _next, _restart, _position })
        { item.Margin = new Thickness(0, 0, PlayerTheme.SpacingMd, PlayerTheme.SpacingXs); if (item is Button b) b.MinHeight = PlayerTheme.ControlMinHeight; nav.Children.Add(item); }
        var footer = new Border { Child = nav, Background = PlayerTheme.Surface };
        Grid.SetRow(footer, 4); content.Children.Add(footer);
        Content = content;

        _animations.Click += (_, _) =>
        {
            var enabled = _animations.IsChecked == true;
            if (!enabled) _view?.StopAndSettle();
            if (!_preferences.TrySetEnabled(enabled, out var error))
            {
                _animations.IsChecked = _preferences.Enabled;
                _status.Text = error ?? "Could not save animation preference.";
            }
        };
        _open.Click += async (_, _) => await OpenAsync();
        _paste.Click += async (_, _) => await PasteAsync();
        _close.Click += (_, _) => CloseDeck();
        _previous.Click += (_, _) => Move(-1);
        _next.Click += (_, _) => Move(1);
        _restart.Click += (_, _) => Restart();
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
        };
        SetEmpty();
    }

    private void SetEmpty()
    {
        _title.Text = "Intuvis";
        _slide.Text = "See it. Understand it.";
        _reading.Content = new TextBlock
        {
            Text = "Open a local JSON presentation or explicitly paste a document from the clipboard.\nIntuvis never executes lesson code.",
            FontSize = 18, TextWrapping = TextWrapping.Wrap
        };
        _position.Text = "No presentation open";
        _previous.IsEnabled = _next.IsEnabled = _restart.IsEnabled = _close.IsEnabled = false;
    }

    private async Task OpenAsync()
    {
        if (_pickerOpen || _closed) return;
        _pickerOpen = true;
        _open.IsEnabled = false;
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
            if (!_closed) _open.IsEnabled = true;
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

    // The prior valid deck stays selected during validation, and wins on failure.
    private async Task LoadAsync(Func<CancellationToken, Task<ReadOnlyMemory<byte>>> acquire)
    {
        CancelImport();
        if (_closed) return;
        var request = new CancellationTokenSource();
        _pendingImport = request;
        var token = request.Token;
        _status.Text = "Validating presentation…";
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
            var view = new PresentationView(candidate.Current);
            ApplyView(view, candidate);
            _status.Text = "Presentation loaded.";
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
            if (_pendingImport == request) _pendingImport = null;
            request.Dispose();
        }
    }

    private void CancelImport()
    {
        var pending = _pendingImport;
        _pendingImport = null;
        pending?.Cancel();
    }

    private void ApplyView(PresentationView view, PresentationSession candidate)
    {
        var prior = _view;
        prior?.StopAndSettle();
        var priorContent = _reading.Content;
        var priorOffset = _reading.Offset;
        var priorTitle = _title.Text;
        var priorSlide = _slide.Text;
        var priorPosition = _position.Text;
        var priorButtons = (_previous.IsEnabled, _next.IsEnabled, _restart.IsEnabled, _close.IsEnabled);
        try
        {
            _reading.Content = view.Content;
            _reading.Offset = default;
            var current = candidate.Current;
            _title.Text = candidate.Document.Title;
            _slide.Text = current.Slide.Title;
            _position.Text = $"Slide {candidate.SlideIndex + 1} / {candidate.Document.Slides.Length}   |   Step {candidate.StepIndex + 1} / {current.Slide.Steps.Length}";
            _previous.IsEnabled = candidate.CanMovePrevious;
            _next.IsEnabled = candidate.CanMoveNext;
            _restart.IsEnabled = candidate.SlideIndex != 0 || candidate.StepIndex != 0;
            _close.IsEnabled = true;
        }
        catch
        {
            _reading.Content = priorContent;
            _reading.Offset = priorOffset;
            _title.Text = priorTitle;
            _slide.Text = priorSlide;
            _position.Text = priorPosition;
            (_previous.IsEnabled, _next.IsEnabled, _restart.IsEnabled, _close.IsEnabled) = priorButtons;
            view.Dispose();
            throw;
        }
        // Commit only after successful view construction and attachment.
        _view = view;
        _session = candidate;
        try { view.Start(); }
        catch (Exception ex) { view.StopAndSettle(); System.Diagnostics.Trace.WriteLine($"Animation skipped: {ex.GetType().Name}"); }
        try { prior?.Dispose(); }
        catch (Exception ex) { System.Diagnostics.Trace.WriteLine($"Prior view cleanup failed: {ex.GetType().Name}"); }
    }

    private void Move(int direction)
    {
        if (_session is null) return;
        var previous = _session.Current;
        if (!(direction < 0 ? _session.MovePrevious() : _session.MoveNext())) return;
        _view?.StopAndSettle();
        try { ApplyView(new PresentationView(_session.Current, previous, _preferences.Enabled), _session); }
        catch (Exception)
        {
            if (direction < 0) _session.MoveNext(); else _session.MovePrevious();
            ShowError("Could not render this presentation state.");
        }
    }

    private void Restart()
    {
        if (_session is null || (_session.SlideIndex == 0 && _session.StepIndex == 0)) return;
        try
        {
            var candidate = new PresentationSession(_session.Document);
            ApplyView(new PresentationView(candidate.Current), candidate);
        }
        catch (Exception) { ShowError("Could not restart the presentation."); }
    }

    private void CloseDeck()
    {
        ++_pickerGeneration;
        CancelImport();
        _session = null;
        _view?.Dispose();
        _view = null;
        _status.Text = "";
        _importError.IsVisible = false;
        SetEmpty();
    }

    private void ShowError(string message)
    {
        if (_closed) return;
        _status.Text = "Import or player error";
        _diagnosticText.Text = message;
        _importError.IsVisible = true;
    }

    private async void OnPlayerKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.O && e.KeyModifiers == KeyModifiers.Control)
        {
            e.Handled = true;
            await OpenAsync();
            return;
        }
        if (e.KeyModifiers != KeyModifiers.None || e.Key is not (Key.Left or Key.Right)) return;
        if (e.Source is Avalonia.Visual source && (source is TextEditor or TextBox or ScrollViewer ||
            source.GetVisualAncestors().Any(v => v is TextEditor or TextBox or ScrollViewer))) return;
        e.Handled = true;
        Move(e.Key == Key.Left ? -1 : 1);
    }
}






