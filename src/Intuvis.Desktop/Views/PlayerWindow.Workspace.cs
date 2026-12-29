using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Intuvis.Core;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop.Views;

internal sealed partial class PlayerWindow
{
    private const double ExplorerWidth = 228;
    private const double ExplorerBreakpoint = 1040;
    private const double FooterBreakpoint = 720;

    private readonly Grid _workspace = new() { RowDefinitions = new RowDefinitions("Auto,*") };
    private readonly Grid _workspaceBody = new() { ColumnDefinitions = new ColumnDefinitions("0,*") };
    private readonly Border _explorerPane = new() { Width = ExplorerWidth, HorizontalAlignment = HorizontalAlignment.Left, ZIndex = 2 };
    private readonly Border _explorerScrim = new() { Background = PlayerTheme.OverlayScrim, ZIndex = 1, IsVisible = false };
    private readonly Button _explorerToggle = IconButton("Show slide explorer", "sidebar");
    private readonly ListBox _slides = new() { AutoScrollToSelectedItem = true };
    private readonly ListBox _steps = new()
    {
        AutoScrollToSelectedItem = true,
        ItemsPanel = new FuncTemplate<Panel?>(() => new VirtualizingStackPanel { Orientation = Orientation.Horizontal })
    };
    private readonly Grid _footerLayout = new() { RowSpacing = PlayerTheme.SpacingXs, ColumnSpacing = PlayerTheme.SpacingMd };
    private readonly StackPanel _footerSlide = new();
    private readonly Grid _footerSteps = new();
    private readonly Border _footerActions = new();
    private bool _explorerExpanded = true;
    private bool _explorerOverlay;
    private bool _compactExplorer;
    private bool _syncingNavigation;
    private PresentationDocument? _listedDocument;

    private Control BuildWorkspace()
    {
        var context = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("36,*,Auto,36"),
            ColumnSpacing = PlayerTheme.SpacingSm,
            MinHeight = PlayerTheme.ControlMinHeight,
            Margin = new Thickness(PlayerTheme.SpacingMd, PlayerTheme.SpacingXs, PlayerTheme.SpacingMd, PlayerTheme.SpacingXs)
        };
        _deckTitle.TextTrimming = TextTrimming.CharacterEllipsis;
        _deckTitle.TextWrapping = TextWrapping.NoWrap;
        _deckTitle.MaxLines = 1;
        _explorerToggle.Click += (_, _) => ToggleExplorer();
        _closePresentation.Click += (_, _) => CloseDeck();
        context.Children.Add(_explorerToggle);
        Grid.SetColumn(_deckTitle, 1);
        context.Children.Add(_deckTitle);
        ConfigureRefocus();
        Grid.SetColumn(_refocus, 2);
        context.Children.Add(_refocus);
        Grid.SetColumn(_closePresentation, 3);
        context.Children.Add(_closePresentation);
        _workspace.Children.Add(new Border
        {
            Background = PlayerTheme.Surface,
            BorderBrush = PlayerTheme.BorderSubtle,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = context
        });

        ConfigureSelection(_slides, "Slides", vertical: true);
        ConfigureSelection(_steps, "Steps", vertical: false);
        _slides.SelectionChanged += (_, _) =>
        {
            if (!_syncingNavigation && _slides.SelectedIndex >= 0) SelectSlide(_slides.SelectedIndex);
        };
        _steps.SelectionChanged += (_, _) =>
        {
            if (!_syncingNavigation && _steps.SelectedIndex >= 0) SelectStep(_steps.SelectedIndex);
        };

        var heading = Label(PlayerTheme.CaptionSize, PlayerTheme.TextSecondary, FontWeight.SemiBold);
        heading.Text = "Slides";
        heading.Margin = new Thickness(PlayerTheme.SpacingLg, PlayerTheme.SpacingLg, PlayerTheme.SpacingMd, PlayerTheme.SpacingSm);
        AutomationProperties.SetHeadingLevel(heading, 2);
        var explorer = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        explorer.Children.Add(heading);
        Grid.SetRow(_slides, 1);
        explorer.Children.Add(_slides);
        _explorerPane.Background = PlayerTheme.Surface;
        _explorerPane.BorderBrush = PlayerTheme.BorderSubtle;
        _explorerPane.BorderThickness = new Thickness(0, 0, 1, 0);
        _explorerPane.Child = explorer;

        _explorerScrim.PointerPressed += (_, e) => { e.Handled = true; CloseExplorerOverlay(); };
        Grid.SetColumn(_explorerScrim, 1);
        Grid.SetColumn(_reading, 1);
        Grid.SetColumn(_workspaceAmbient, 1);
        _workspaceBody.Children.Add(_workspaceAmbient);
        _workspaceBody.Children.Add(_reading);
        _workspaceBody.Children.Add(_explorerScrim);
        _workspaceBody.Children.Add(_explorerPane);
        Grid.SetRow(_workspaceBody, 1);
        _workspace.Children.Add(_workspaceBody);

        SizeChanged += (_, e) =>
        {
            bool compact = e.NewSize.Width < ExplorerBreakpoint;
            if (compact != _compactExplorer) _explorerOverlay = false;
            _compactExplorer = compact;
            UpdateExplorerVisibility();
        };
        return _workspace;
    }

    private static void ConfigureSelection(ListBox list, string label, bool vertical)
    {
        list.Background = Brushes.Transparent;
        list.BorderThickness = default;
        list.Padding = vertical ? new Thickness(PlayerTheme.SpacingMd, 0, PlayerTheme.SpacingMd, PlayerTheme.SpacingMd) : default;
        AutomationProperties.SetName(list, label);
        ScrollViewer.SetHorizontalScrollBarVisibility(list, vertical ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto);
        ScrollViewer.SetVerticalScrollBarVisibility(list, vertical ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled);
    }

    private void ToggleExplorer()
    {
        if (_compactExplorer)
        {
            _explorerOverlay = !_explorerOverlay;
            UpdateExplorerVisibility();
            if (_explorerOverlay)
                Dispatcher.UIThread.Post(() =>
                {
                    if (_explorerOverlay) _slides.ContainerFromIndex(_slides.SelectedIndex)?.Focus();
                }, DispatcherPriority.Loaded);
        }
        else
        {
            _explorerExpanded = !_explorerExpanded;
            UpdateExplorerVisibility();
        }
    }

    private void CloseExplorerOverlay()
    {
        _explorerOverlay = false;
        UpdateExplorerVisibility();
        _explorerToggle.Focus();
    }

    private void UpdateExplorerVisibility()
    {
        var shown = _session is not null && !_immersive;
        var docked = shown && !_compactExplorer && _explorerExpanded;
        var overlay = shown && _compactExplorer && _explorerOverlay;
        var explorerHadFocus = _slides.IsKeyboardFocusWithin;
        _workspaceBody.ColumnDefinitions[0].Width = new GridLength(docked ? ExplorerWidth : 0);
        Grid.SetColumn(_explorerPane, overlay ? 1 : 0);
        _explorerPane.IsVisible = docked || overlay;
        _explorerScrim.IsVisible = overlay;
        _explorerToggle.IsVisible = shown;
        var toggleLabel = _explorerPane.IsVisible ? "Hide slide explorer" : "Show slide explorer";
        NameButton(_explorerToggle, toggleLabel, toggleLabel);
        _explorerToggle.Classes.Set("explorer-open", _explorerPane.IsVisible);
        if (explorerHadFocus && !_explorerPane.IsVisible && shown) _explorerToggle.Focus();
        if (_explorerPane.IsVisible) RevealSelection(_slides);
        ArrangeFooter(docked);
    }

    private void ArrangeFooter(bool docked)
    {
        var compact = ClientSize.Width > 0 && ClientSize.Width < FooterBreakpoint;
        var slideWidth = docked ? ExplorerWidth - PlayerTheme.SpacingLg : 155;
        if (_footerLayout.ColumnDefinitions.Count == (compact ? 2 : 3) &&
            (compact || _footerLayout.ColumnDefinitions[0].Width.Value == slideWidth)) return;

        _footerLayout.Margin = new Thickness(PlayerTheme.SpacingLg, PlayerTheme.SpacingSm);
        _footerLayout.ColumnDefinitions = compact
            ? new ColumnDefinitions("*,Auto")
            : new ColumnDefinitions { new(new GridLength(slideWidth)), new(GridLength.Star), new(GridLength.Auto) };
        _footerLayout.RowDefinitions = new RowDefinitions(compact ? "Auto,Auto" : "Auto");
        Grid.SetRow(_footerSlide, compact ? 1 : 0);
        Grid.SetColumn(_footerSteps, compact ? 0 : 1);
        Grid.SetColumnSpan(_footerSteps, compact ? 2 : 1);
        Grid.SetRow(_footerActions, compact ? 1 : 0);
        Grid.SetColumn(_footerActions, compact ? 1 : 2);
        _progress.MaxWidth = docked ? 188 : 138;
        _progress.HorizontalAlignment = HorizontalAlignment.Left;
        _progress.Width = _progress.MaxWidth;
    }

    private void SynchronizeNavigation(PresentationSession? session)
    {
        _syncingNavigation = true;
        try
        {
            var document = session?.Document;
            if (!ReferenceEquals(_listedDocument, document))
            {
                _listedDocument = document;
                _slides.ItemsSource = document?.Slides.Select((slide, index) => SlideItem(slide, index)).ToArray();
            }
            var stepCount = session?.Current.Slide.Steps.Length ?? 0;
            if (_steps.ItemCount != stepCount)
                _steps.ItemsSource = Enumerable.Range(0, stepCount).Select(index => StepItem(index, index + 1 < stepCount)).ToArray();
            _steps.IsVisible = stepCount > 1;
            _slides.SelectedIndex = session?.SlideIndex ?? -1;
            _steps.SelectedIndex = session?.StepIndex ?? -1;
            for (int i = 0; i < _steps.ItemCount; i++)
                if (_steps.Items[i] is ListBoxItem step) step.Classes.Set("visited", i < _steps.SelectedIndex);
        }
        finally { _syncingNavigation = false; }
        UpdateExplorerVisibility();
        RevealSelection(_steps);
    }

    private static void RevealSelection(ListBox list)
    {
        var index = list.SelectedIndex;
        if (index < 0 || !list.IsEffectivelyVisible) return;
        // A newly shown sidebar or step row may need one layout pass before scrolling.
        Dispatcher.UIThread.Post(() =>
        {
            if (list.IsEffectivelyVisible && list.SelectedIndex == index) list.ScrollIntoView(index);
        }, DispatcherPriority.Loaded);
    }

    private static ListBoxItem SlideItem(Slide slide, int index)
    {
        var number = Label(PlayerTheme.MetadataSize, PlayerTheme.TextSecondary, FontWeight.SemiBold);
        number.Text = (index + 1).ToString("D2");
        var title = Label(PlayerTheme.CaptionSize, PlayerTheme.TextPrimary, FontWeight.Medium);
        title.Text = slide.Title;
        title.LineHeight = 18;
        title.MaxLines = 2;
        title.TextTrimming = TextTrimming.CharacterEllipsis;
        var content = new Grid { ColumnDefinitions = new ColumnDefinitions("28,*") };
        content.Children.Add(number);
        Grid.SetColumn(title, 1);
        content.Children.Add(title);

        var item = new ListBoxItem { Content = content, Classes = { "lesson-choice", "slide-choice" } };
        AutomationProperties.SetName(item, $"Slide {index + 1}. {slide.Title}");
        ToolTip.SetTip(item, slide.Title);
        return item;
    }

    private static ListBoxItem StepItem(int index, bool hasFollowingStep)
    {
        var item = new ListBoxItem { Content = (index + 1).ToString(), Classes = { "lesson-choice", "step-choice" } };
        if (hasFollowingStep) item.Classes.Add("timeline-linked");
        var label = $"Step {index + 1}";
        AutomationProperties.SetName(item, label);
        ToolTip.SetTip(item, label);
        return item;
    }
}
