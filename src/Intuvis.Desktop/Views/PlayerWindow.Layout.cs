using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Intuvis.Core;
using Intuvis.Desktop.Rendering;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop.Views;

internal sealed partial class PlayerWindow
{
    private const double WorkAreaWidth = 1440;
    private const double ChromeHeight = 48;
    private readonly Button _open = ActionButton("Open JSON", "quiet");
    private readonly Button _welcomeOpen = ActionButton("Open JSON", "primary");
    private readonly Button _immersiveEntry = IconButton("Enter immersive mode", "expand", "F11");
    private readonly Button _immersiveExit = ActionButton("Exit immersive mode", "quiet", "collapse");
    private readonly Button _previous = ActionButton("Previous", "quiet", "left");
    private readonly Button _next = ActionButton("Continue", "primary", "right", iconLast: true);
    private readonly Button _restart = IconButton("Restart presentation", "restart");
    private readonly TextBlock _deckTitle = Label(PlayerTheme.ControlSize, PlayerTheme.TextSecondary, FontWeight.Medium);
    private readonly TextBlock _slideTitle = Label(PlayerTheme.TitleSize, PlayerTheme.TextPrimary, FontWeight.SemiBold);
    private readonly TextBlock _slidePosition = Label(PlayerTheme.MetadataSize, PlayerTheme.TextPrimary, FontWeight.SemiBold);
    private readonly TextBlock _stepPosition = Label(PlayerTheme.MetadataSize, PlayerTheme.TextSecondary);
    private readonly TextBlock _busy = Label(PlayerTheme.CaptionSize, PlayerTheme.TextSecondary);
    private readonly SelectableTextBlock _diagnosticText = new()
    {
        FontSize = PlayerTheme.CaptionSize,
        Foreground = PlayerTheme.TextPrimary,
        TextWrapping = TextWrapping.Wrap
    };
    private readonly ProgressBar _progress = new()
    {
        Height = 3, MinHeight = 3, MinWidth = 0, Maximum = 1,
        Background = PlayerTheme.BorderSubtle, Foreground = PlayerTheme.Accent,
        CornerRadius = new CornerRadius(2)
    };
    private readonly ContentControl _lesson = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch };
    private readonly StackPanel _page = new() { Spacing = PlayerTheme.SpacingSm };
    private readonly Grid _lessonStage = new();
    private readonly Button _closePresentation = IconButton("Close presentation", "close-document");
    private readonly ScrollViewer _reading = new()
    {
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalContentAlignment = HorizontalAlignment.Stretch,
        Focusable = true, IsTabStop = false
    };
    private readonly Border _importError = new() { IsVisible = false };
    private readonly Grid _standardChrome = new();
    private readonly ContentControl _welcome = new();
    private readonly Border _footer = new();

    private void BuildWindow()
    {
        Title = "Intuvis";
        Width = 1440;
        Height = 840;
        MinWidth = 540;
        MinHeight = 460;
        Background = PlayerTheme.Canvas;
        Foreground = PlayerTheme.TextPrimary;
        FontFamily = PlayerTheme.ReadingFont;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto") };
        root.Children.Add(BuildChrome());
        var notices = new StackPanel { MaxWidth = WorkAreaWidth };
        _busy.Text = "Validating presentation…";
        _busy.IsVisible = false;
        _busy.Margin = new Thickness(PlayerTheme.ContentPadding, PlayerTheme.SpacingSm);
        notices.Children.Add(_busy);
        notices.Children.Add(BuildImportError());
        Grid.SetRow(notices, 1);
        root.Children.Add(notices);

        var stage = new Panel();
        _welcome.Content = BuildWelcome();
        _welcome.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        _welcome.VerticalContentAlignment = VerticalAlignment.Stretch;
        _reading.Content = BuildLesson();
        _reading.SizeChanged += (_, _) =>
        {
            UpdateReadingStage();
            _view?.UpdateViewport(_reading.Bounds.Height, _immersive);
        };
        stage.Children.Add(_welcome);
        stage.Children.Add(BuildWorkspace());
        Grid.SetRow(stage, 2);
        root.Children.Add(stage);
        Grid.SetRow(_footer, 3);
        root.Children.Add(BuildFooter());
        Content = root;
    }

    private Control BuildChrome()
    {
        var brandName = Label(PlayerTheme.BrandSize, PlayerTheme.TextPrimary, FontWeight.SemiBold);
        brandName.Text = "Intuvis";
        var brand = Row(PlayerTheme.SpacingSm, PlayerIcon("brand", 22, PlayerTheme.Accent), brandName);
        brand.Margin = new Thickness(PlayerTheme.SpacingMd, 0, 0, 0);
        _standardChrome.ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto");
        _standardChrome.Children.Add(brand);

        var paste = ActionButton("Paste JSON", "quiet");
        _open.Click += async (_, _) => await OpenAsync();
        paste.Click += async (_, _) => await PasteAsync();
        _immersiveEntry.Click += (_, _) => SetImmersive(true);
        ToolTip.SetTip(_open, "Open a local JSON presentation (Ctrl+O)");
        ToolTip.SetTip(paste, "Paste a JSON presentation from the clipboard");
        var settings = IconButton("Settings", "settings");
        settings.Flyout = BuildSettings();
        var actions = Row(PlayerTheme.SpacingXs, _open, paste, settings, _immersiveEntry);
        actions.Margin = new Thickness(0, 0, PlayerTheme.SpacingSm, 0);
        WindowDecorationProperties.SetElementRole(actions, WindowDecorationsElementRole.User);
        Grid.SetColumn(actions, 2);
        _standardChrome.Children.Add(actions);

        if (OperatingSystem.IsWindows())
        {
            // Win32 handles the caption roles, including drag, resize and the system menu.
            WindowDecorations = WindowDecorations.BorderOnly;
            ExtendClientAreaToDecorationsHint = true;
            ExtendClientAreaTitleBarHeightHint = ChromeHeight;
            WindowDecorationProperties.SetElementRole(_standardChrome, WindowDecorationsElementRole.TitleBar);
            var minimize = CaptionButton("Minimize window", "minimize", WindowDecorationsElementRole.MinimizeButton);
            var maximize = CaptionButton("Maximize window", "maximize", WindowDecorationsElementRole.MaximizeButton);
            var close = CaptionButton("Close window", "close", WindowDecorationsElementRole.CloseButton);
            minimize.Click += (_, _) => WindowState = WindowState.Minimized;
            maximize.Click += (_, _) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            close.Click += (_, _) => Close();
            PropertyChanged += (_, e) =>
            {
                if (e.Property == WindowStateProperty)
                {
                    var maximized = WindowState == WindowState.Maximized;
                    var label = maximized ? "Restore window" : "Maximize window";
                    maximize.Content = PlayerIcon(maximized ? "restore" : "maximize", 14);
                    NameButton(maximize, label, label);
                }
            };
            var captions = Row(0, minimize, maximize, close);
            Grid.SetColumn(captions, 3);
            _standardChrome.Children.Add(captions);
        }

        _immersiveExit.IsVisible = false;
        _immersiveExit.HorizontalAlignment = HorizontalAlignment.Right;
        _immersiveExit.VerticalAlignment = VerticalAlignment.Center;
        _immersiveExit.Margin = new Thickness(0, 0, PlayerTheme.SpacingMd, 0);
        _immersiveExit.Click += (_, _) => SetImmersive(false);
        ToolTip.SetTip(_immersiveExit, "Exit immersive mode (Escape or F11)");
        WindowDecorationProperties.SetElementRole(_immersiveExit, WindowDecorationsElementRole.User);
        var chrome = new Panel { Height = ChromeHeight, Background = Brushes.Transparent };
        WindowDecorationProperties.SetElementRole(chrome, WindowDecorationsElementRole.TitleBar);
        chrome.Children.Add(_standardChrome);
        chrome.Children.Add(_immersiveExit);
        return new Border
        {
            Child = chrome, Background = PlayerTheme.Surface,
            BorderBrush = PlayerTheme.BorderSubtle, BorderThickness = new Thickness(0, 0, 0, 1)
        };
    }

    private Flyout BuildSettings()
    {
        var title = Label(PlayerTheme.SectionSize, PlayerTheme.TextPrimary, FontWeight.SemiBold);
        title.Text = "Settings";
        var toggle = new ToggleSwitch
        {
            Content = "Semantic motion", IsChecked = _preferences.Enabled,
            OnContent = "On", OffContent = "Off", FontSize = PlayerTheme.ControlSize
        };
        AutomationProperties.SetName(toggle, "Presentation animations");
        ToolTip.SetTip(toggle, "Animate slide changes, highlights and diagram movement.");
        var result = Label(PlayerTheme.CaptionSize, PlayerTheme.Warning);
        result.IsVisible = false;
        toggle.Click += (_, _) =>
        {
            var enabled = toggle.IsChecked == true;
            if (!enabled) _view?.StopAndSettle();
            result.IsVisible = !_preferences.TrySetEnabled(enabled, out var error);
            result.Text = error;
        };
        var settings = new StackPanel { Width = 320, Spacing = PlayerTheme.SpacingSm };
        settings.Children.Add(title);
        var theme = new ComboBox { ItemsSource = Enum.GetNames<ThemePreference>(),
            SelectedIndex = (int)_preferences.Theme, HorizontalAlignment = HorizontalAlignment.Stretch };
        AutomationProperties.SetName(theme, "Theme");
        var themeLabel = Label(PlayerTheme.ControlSize, PlayerTheme.TextPrimary, FontWeight.SemiBold);
        themeLabel.Text = "Theme";
        settings.Children.Add(themeLabel);
        settings.Children.Add(theme);
        theme.SelectionChanged += (_, _) =>
        {
            if (theme.SelectedIndex < 0) return;
            result.IsVisible = !_preferences.TrySetTheme((ThemePreference)theme.SelectedIndex, out var error);
            result.Text = error;
            ApplyThemePreference();
        };
        settings.Children.Add(toggle);
        var ambient = new ToggleSwitch { Content = "Diagram ambience", IsChecked = _preferences.AmbientEnabled,
            OnContent = "On", OffContent = "Off", FontSize = PlayerTheme.ControlSize };
        AutomationProperties.SetName(ambient, "Ambient motion");
        ToolTip.SetTip(ambient, "Slow diagram background wave. Follows system reduced-motion settings.");
        ambient.Click += (_, _) =>
        {
            result.IsVisible = !_preferences.TrySetAmbientEnabled(ambient.IsChecked == true, out var error);
            result.Text = error;
            OnAmbientPreferenceChanged();
        };
        settings.Children.Add(ambient);
        var workspaceAmbient = new ToggleSwitch { Content = "Workspace ambience", IsChecked = _preferences.WorkspaceAmbientEnabled,
            OnContent = "On", OffContent = "Off", FontSize = PlayerTheme.ControlSize };
        AutomationProperties.SetName(workspaceAmbient, "Workspace ambience");
        ToolTip.SetTip(workspaceAmbient, "Very slow background light in the reading area.");
        workspaceAmbient.Click += (_, _) =>
        {
            result.IsVisible = !_preferences.TrySetWorkspaceAmbientEnabled(workspaceAmbient.IsChecked == true, out var error);
            result.Text = error;
            OnAmbientPreferenceChanged();
        };
        settings.Children.Add(workspaceAmbient);
        BuildReadingSettings(settings, result);
        settings.Children.Add(result);
        var scroll = new ScrollViewer { Content = settings, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(0, 0, 10, 0) };
        var flyout = new Flyout
        {
            Content = scroll, Placement = PlacementMode.BottomEdgeAlignedRight,
            VerticalOffset = PlayerTheme.SpacingXs, FlyoutPresenterClasses = { "player-settings" }
        };
        flyout.Opening += (_, _) => scroll.MaxHeight = Math.Max(240, ClientSize.Height - 104);
        return flyout;
    }

    private Control BuildWelcome()
    {
        var name = Label(PlayerTheme.SectionSize, PlayerTheme.TextPrimary, FontWeight.SemiBold);
        name.Text = "Intuvis";
        CenterText(name);
        var tagline = Label(PlayerTheme.WelcomeTitleSize, PlayerTheme.TextPrimary, FontWeight.SemiBold);
        tagline.Text = "See it. Understand it.";
        CenterText(tagline);
        var guidance = Label(PlayerTheme.BodySize, PlayerTheme.TextSecondary);
        guidance.Text = "Open a JSON presentation to explore explanations, code and diagrams one step at a time.";
        guidance.MaxWidth = 450;
        guidance.LineHeight = PlayerTheme.LineHeightBody;
        CenterText(guidance);
        var mark = new Border
        {
            Width = 76, Height = 76, CornerRadius = new CornerRadius(22),
            Background = PlayerTheme.AccentSurface, BorderBrush = PlayerTheme.BorderStrong,
            BorderThickness = new Thickness(1), Child = PlayerIcon("brand", 42, PlayerTheme.Accent),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, PlayerTheme.SpacingSm)
        };
        var paste = ActionButton("Paste JSON", icon: "paste");
        _welcomeOpen.Content = ButtonContent("Open JSON", "open", false);
        _welcomeOpen.Click += async (_, _) => await OpenAsync();
        paste.Click += async (_, _) => await PasteAsync();
        var actions = Row(PlayerTheme.SpacingMd, _welcomeOpen, paste);
        actions.HorizontalAlignment = HorizontalAlignment.Center;
        actions.Margin = new Thickness(0, PlayerTheme.SpacingSm, 0, 0);
        var welcome = new StackPanel
        {
            Spacing = PlayerTheme.SpacingSm, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(PlayerTheme.ContentPadding, PlayerTheme.SpacingMd, PlayerTheme.ContentPadding, PlayerTheme.SpacingXl)
        };
        foreach (var item in new Control[] { mark, name, tagline, guidance, actions }) welcome.Children.Add(item);
        return new ScrollViewer
        {
            Content = welcome, HorizontalContentAlignment = HorizontalAlignment.Stretch,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
    }

    private static void CenterText(TextBlock text)
    {
        text.TextAlignment = TextAlignment.Center;
        text.HorizontalAlignment = HorizontalAlignment.Center;
    }

    private Control BuildLesson()
    {
        _slideTitle.Margin = new Thickness(0, 0, 0, PlayerTheme.SpacingXs);
        AutomationProperties.SetHeadingLevel(_slideTitle, 1);
        _page.Children.Add(_slideTitle);
        _page.Children.Add(_lesson);
        _lessonStage.Children.Add(_page);
        return _lessonStage;
    }

    private Control BuildFooter()
    {
        _previous.Click += (_, _) => Move(-1);
        _next.Click += (_, _) => Move(1);
        _next.MinWidth = 122;
        _restart.Click += (_, _) => Restart();
        ToolTip.SetTip(_previous, "Previous step or slide (Left arrow)");
        AutomationProperties.SetName(_progress, "Slide progress");
        _footerSlide.Spacing = 6;
        _footerSlide.VerticalAlignment = VerticalAlignment.Center;
        _footerSlide.Children.Add(_slidePosition);
        _footerSlide.Children.Add(_progress);
        _footerSteps.ColumnDefinitions = new ColumnDefinitions("Auto,*");
        _footerSteps.ColumnSpacing = PlayerTheme.SpacingMd;
        _footerSteps.VerticalAlignment = VerticalAlignment.Center;
        _footerSteps.Children.Add(_stepPosition);
        Grid.SetColumn(_steps, 1);
        _footerSteps.Children.Add(_steps);
        _footerActions.Child = Row(PlayerTheme.SpacingSm, _restart, _previous, _next);
        _footerActions.HorizontalAlignment = HorizontalAlignment.Right;
        _footerLayout.Children.Add(_footerSlide);
        _footerLayout.Children.Add(_footerSteps);
        _footerLayout.Children.Add(_footerActions);
        _footer.Background = PlayerTheme.Surface;
        _footer.BorderBrush = PlayerTheme.BorderSubtle;
        _footer.BorderThickness = new Thickness(0, 1, 0, 0);
        _footer.Child = _footerLayout;
        return _footer;
    }

    private Control BuildImportError()
    {
        var title = Label(PlayerTheme.ControlSize, PlayerTheme.Error, FontWeight.SemiBold);
        title.Text = "Intuvis could not open or display the presentation";
        var dismiss = IconButton("Dismiss message", "close");
        dismiss.Click += (_, _) => { _importError.IsVisible = false; (_session is null ? _welcomeOpen : _open).Focus(); };
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        header.Children.Add(title);
        Grid.SetColumn(dismiss, 1);
        header.Children.Add(dismiss);
        var details = new StackPanel();
        details.Children.Add(header);
        details.Children.Add(new ScrollViewer
        {
            Content = _diagnosticText, MaxHeight = 112,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalContentAlignment = HorizontalAlignment.Stretch
        });
        _importError.Margin = new Thickness(PlayerTheme.ContentPadding, PlayerTheme.SpacingSm);
        _importError.Padding = new Thickness(PlayerTheme.SpacingMd, PlayerTheme.SpacingXs, PlayerTheme.SpacingSm, PlayerTheme.SpacingMd);
        _importError.Background = PlayerTheme.ErrorSurface;
        _importError.CornerRadius = new CornerRadius(PlayerTheme.CornerRadius);
        _importError.Child = details;
        return _importError;
    }

    private void UpdateSessionControls(PresentationSession? session)
    {
        Title = session is null ? "Intuvis" : $"{session.Document.Title} — Intuvis";
        _welcome.IsVisible = session is null;
        _workspace.IsVisible = _footer.IsVisible = _immersiveEntry.IsVisible = session is not null;
        SynchronizeNavigation(session);
        if (session is null)
        {
            _explorerOverlay = false;
            SetImmersive(false);
            UpdateExplorerVisibility();
            return;
        }

        var current = session.Current;
        var slideCount = session.Document.Slides.Length;
        var stepCount = current.Slide.Steps.Length;
        _deckTitle.Text = session.Document.Title;
        _slideTitle.Text = current.Slide.Title;
        UpdateLearningPage();
        _slidePosition.Text = $"Slide {session.SlideIndex + 1} of {slideCount}";
        _stepPosition.Text = $"Step {session.StepIndex + 1} of {stepCount}";
        _progress.Value = (session.SlideIndex + 1d) / slideCount;
        if ((!session.CanMovePrevious && (_previous.IsFocused || _restart.IsFocused)) ||
            (!session.CanMoveNext && _next.IsFocused))
            _reading.Focus();
        _previous.IsEnabled = _restart.IsEnabled = session.CanMovePrevious;
        _next.IsEnabled = session.CanMoveNext;
        var nextLabel = !session.CanMoveNext ? "Complete" : session.StepIndex + 1 < stepCount ? "Continue" : "Next slide";
        _next.Content = ButtonContent(nextLabel, session.CanMoveNext ? "right" : "check", true);
        NameButton(_next, nextLabel, session.CanMoveNext ? $"{nextLabel} (Right arrow)" : "Presentation complete");
    }

    private void UpdateLearningPage()
    {
        if (_session is not { } session) return;
        var reading = _preferences.Reading;
        var metrics = AdaptiveLearningLayout.ForSlide(session.Current.Slide, reading, _immersive);
        _slideTitle.FontFamily = reading.FontFamily;
        _slideTitle.FontSize = reading.TitleSize;
        _page.MaxWidth = metrics.MaxWidth;
        _page.HorizontalAlignment = metrics.Center ? HorizontalAlignment.Center : HorizontalAlignment.Stretch;
        _page.Margin = new Thickness(metrics.Padding, metrics.Spacing, metrics.Padding, metrics.Padding);
        _page.Spacing = metrics.Spacing;
        UpdateReadingStage();
    }

    private void UpdateReadingStage()
    {
        double height = _reading.Bounds.Height;
        if (height <= 0 || _session is not { } session) return;
        // Center self-contained pages within the available height. Multi-step
        // pages retain a stable top anchor as their authored content appears.
        bool center = session.Current.Slide.Steps.Length == 1 && (_immersive || height >= 680);
        _lessonStage.MinHeight = center ? height : 0;
        _page.VerticalAlignment = center ? VerticalAlignment.Center : VerticalAlignment.Top;
        var margin = _page.Margin;
        double top = _immersive && !center ? Math.Clamp(height * 0.055, 20, 48) :
            AdaptiveLearningLayout.ForSlide(session.Current.Slide, _preferences.Reading, _immersive).Spacing;
        _page.Margin = new Thickness(margin.Left, top, margin.Right, margin.Bottom);
    }
}
