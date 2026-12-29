using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Intuvis.Core;
using Intuvis.Desktop.Motion;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop.Rendering;

// Materialize only the visible leaves of the validated layout, in reading order.
internal sealed class PresentationView : IDisposable
{
    private readonly List<IDisposable> _resources = [];
    private readonly List<Action<double>> _effects = [];
    private readonly List<Action<double, bool>> _viewportUpdates = [];
    private readonly List<DiagramGridView> _grids = [];
    public IReadOnlyList<DiagramGridView> Grids => _grids;
    private readonly FrameTransition? _transition;
    private TimeSpan _duration;
    private readonly ResolvedState? _previous;
    private readonly ReadingProfile _reading;
    private readonly bool _guidedFocus;
    public Control Content { get; }

    public PresentationView(ResolvedState state, ResolvedState? previous = null, bool animate = false,
        ReadingProfile? reading = null, bool guidedFocus = false)
    {
        _reading = reading ?? ReadingProfile.Default;
        _guidedFocus = guidedFocus;
        _previous = animate && previous is not null && previous.SlideIndex == state.SlideIndex &&
            ReferenceEquals(previous.Slide, state.Slide) ? previous : null;
        try
        {
            var elements = state.Slide.Elements.ToDictionary(e => e.Id, StringComparer.Ordinal);
            Content = CreateLayout(state.Slide.Layout, state, elements)
                ?? new StackPanel();
            if (animate && previous is not null && _previous is null)
                AddEffect(p => Content.Opacity = 0.58 + 0.42 * p, PlayerTheme.SlideFadeDuration);
            if (_effects.Count > 0)
                _transition = new FrameTransition(Content, _duration, ApplyProgress);
        }
        catch { Dispose(); throw; }
    }

    private Control? CreateLayout(LayoutNode node, ResolvedState state,
        IReadOnlyDictionary<string, PresentationElement> elements, bool nested = false, double explanation = 0)
    {
        switch (node)
        {
            case ElementLayout leaf:
                if (!state.IsVisible(leaf.ElementId)) return null;
                var element = elements[leaf.ElementId] is DiagramElement diagram
                    ? CreateDiagram(diagram, state, explanation) : CreateElement(elements[leaf.ElementId], state);
                if (_previous is not null && !_previous.IsVisible(leaf.ElementId))
                    AddEffect(p => element.Opacity = 0.38 + 0.62 * p, PlayerTheme.AppearanceDuration);
                return element;
            case StackLayout group:
                var stack = new StackPanel { Spacing = nested ? _reading.RelatedSpacing : _reading.GroupSpacing };
                // Reserve room for authored prose in the same stack as a visual.
                // A measured line estimate includes newlines and long paragraphs.
                double textBudget = group.Children.OfType<ElementLayout>()
                    .Where(leaf => state.IsVisible(leaf.ElementId))
                    .Select(leaf => elements[leaf.ElementId]).OfType<TextElement>()
                    .Sum(text => text.Text.Split('\n').Sum(line => Math.Max(1, Math.Ceiling(line.Length / 53d))) *
                        _reading.BodyLineHeight + _reading.RelatedSpacing);
                foreach (var child in group.Children)
                    if (CreateLayout(child, state, elements, nested: true, explanation + textBudget) is { } view) stack.Children.Add(view);
                return stack.Children.Count == 0 ? null : stack;
            case SplitLayout split:
                var left = CreateLayout(split.Left, state, elements, nested: true, explanation);
                var right = CreateLayout(split.Right, state, elements, nested: true, explanation);
                if (left is null) return right;
                if (right is null) return left;
                return new ResponsiveSplitGrid(left, right, split.Ratio, StopAndSettle,
                    ComfortableWidth(split.Left, state, elements), ComfortableWidth(split.Right, state, elements),
                    _reading.GroupSpacing);
            default:
                throw new InvalidOperationException("Unsupported validated layout.");
        }
    }

    // Child splits can reflow independently. A visible diagram needs more room
    // than a paragraph; do not truncate it merely to keep a two-column layout.
    private double ComfortableWidth(LayoutNode node, ResolvedState state,
        IReadOnlyDictionary<string, PresentationElement> elements) => node switch
    {
        ElementLayout leaf when state.IsVisible(leaf.ElementId)
            && elements[leaf.ElementId] is DiagramElement diagram =>
                DiagramViewport.ComfortableRegionWidth(diagram.Viewport.Width),
        ElementLayout leaf when state.IsVisible(leaf.ElementId)
            && elements[leaf.ElementId] is CodeElement =>
                Math.Clamp(340 * _reading.CodeSize / 15, 320, 400),
        StackLayout group => group.Children.Select(child => ComfortableWidth(child, state, elements))
            .DefaultIfEmpty(PlayerTheme.SplitMinRegionWidth).Max(),
        SplitLayout split => Math.Max(ComfortableWidth(split.Left, state, elements),
            ComfortableWidth(split.Right, state, elements)),
        _ => PlayerTheme.SplitMinRegionWidth
    };

    private Control CreateElement(PresentationElement element, ResolvedState state) => element switch
    {
        TextElement text => CreateText(text),
        CodeElement code => CreateCode(code, state),
        _ => throw new InvalidOperationException("Unsupported validated element.")
    };

    // Keep authored roles and reading order. Bound the measure of prose on large displays.
    private TextBlock CreateText(TextElement text) => new()
    {
        Text = text.Text,
        TextWrapping = TextWrapping.Wrap,
        HorizontalAlignment = HorizontalAlignment.Left,
        MaxWidth = _reading.ReadingMeasure,
        FontFamily = _reading.FontFamily,
        FontSize = text.Role == TextRole.Heading ? _reading.HeadingSize :
            text.Role == TextRole.Caption ? _reading.CaptionSize : _reading.BodySize,
        LineHeight = text.Role == TextRole.Heading ? _reading.HeadingSize * 1.35 :
            text.Role == TextRole.Caption ? _reading.CaptionSize * 1.55 : _reading.BodyLineHeight,
        FontWeight = text.Role == TextRole.Heading ? FontWeight.SemiBold : FontWeight.Normal,
        Foreground = text.Role == TextRole.Caption ? PlayerTheme.Muted : PlayerTheme.Text
    };

    private Control CreateCode(CodeElement code, ResolvedState state)
    {
        var target = state.Step.Emphasis.OfType<CodeEmphasis>().Where(e => e.ElementId == code.Id);
        var prior = _previous is not null && _previous.IsVisible(code.Id)
            ? _previous.Step.Emphasis.OfType<CodeEmphasis>().Where(e => e.ElementId == code.Id) : null;
        var view = new CodeView(code, target, prior, _reading, _guidedFocus);
        if (view.HasEmphasisChange) AddEffect(view.SetProgress, PlayerTheme.EmphasisDuration);
        _resources.Add(view);
        _viewportUpdates.Add(view.UpdateViewport);
        return view;
    }

    private Control CreateDiagram(DiagramElement diagram, ResolvedState state, double explanation)
    {
        var prior = _previous is not null && _previous.IsVisible(diagram.Id) ? _previous : null;
        bool changed = prior is not null &&
            (!prior.Step.Emphasis.OfType<NodeEmphasis>().Where(e => e.ElementId == diagram.Id).ToHashSet()
                .SetEquals(state.Step.Emphasis.OfType<NodeEmphasis>().Where(e => e.ElementId == diagram.Id))
             || diagram.Nodes.Any(n => prior.GetNodeBounds(diagram.Id, n.Id) != state.GetNodeBounds(diagram.Id, n.Id)));
        var view = new DiagramView(diagram, state, prior, changed, _reading);
        if (changed) AddEffect(view.SetProgress, PlayerTheme.DiagramMotionDuration);
        _resources.Add(view);
        var stack = new StackPanel();
        var grid = new DiagramGridView(diagram.Viewport.Width, diagram.Viewport.Height);
        _grids.Add(grid);
        _resources.Add(grid);
        var layers = new Panel { Width = diagram.Viewport.Width, Height = diagram.Viewport.Height };
        layers.Children.Add(grid);
        layers.Children.Add(view);
        var viewport = new DiagramViewport(layers, diagram.Viewport.Width, diagram.Viewport.Height, _reading);
        viewport.ExplanationReserve = explanation;
        stack.Children.Add(new Border
        {
            Background = PlayerTheme.SurfaceElevated,
            BorderBrush = PlayerTheme.BorderSubtle,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(PlayerTheme.SpacingMd, PlayerTheme.SpacingSm),
            Child = new TextBlock
            {
                Text = "Diagram", Foreground = PlayerTheme.TextPrimary,
                FontFamily = _reading.FontFamily, FontSize = _reading.CaptionSize, FontWeight = FontWeight.SemiBold
            }
        });
        stack.Children.Add(new Border
        {
            Background = PlayerTheme.DiagramCanvas,
            Padding = new Thickness(PlayerTheme.SpacingSm, PlayerTheme.SpacingMd),
            Child = viewport
        });
        var description = new Expander
        {
            Classes = { "diagram-description" },
            Header = "Diagram description",
            MinWidth = 0, MinHeight = 32,
            Background = Brushes.Transparent, BorderBrush = Brushes.Transparent,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Padding = new Thickness(PlayerTheme.SpacingSm),
            Content = new SelectableTextBlock
            {
                Text = view.AccessibilitySummary,
                TextWrapping = TextWrapping.Wrap,
                FontFamily = _reading.FontFamily,
                FontSize = _reading.CaptionSize,
                LineHeight = _reading.CaptionSize * 1.55,
                Foreground = PlayerTheme.Muted
            }
        };
        stack.Children.Add(new Border
        {
            Background = PlayerTheme.Surface,
            BorderBrush = PlayerTheme.BorderSubtle,
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(PlayerTheme.SpacingXs),
            Child = description
        });
        var panel = new Border
        {
            Background = PlayerTheme.Surface,
            BorderBrush = PlayerTheme.BorderSubtle,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(PlayerTheme.CornerRadius),
            ClipToBounds = true,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            MaxWidth = viewport.MaximumWidth + 2 * PlayerTheme.SpacingSm + 2,
            Child = stack
        };
        _viewportUpdates.Add((height, immersive) =>
        {
            viewport.UpdateViewport(height, immersive);
            panel.MaxWidth = viewport.MaximumWidth + 2 * PlayerTheme.SpacingSm + 2;
        });

        if (_guidedFocus)
        {
            bool emphasized = state.Step.Emphasis.Any(item => item.ElementId == diagram.Id);
            bool wasEmphasized = prior?.Step.Emphasis.Any(item => item.ElementId == diagram.Id) ?? emphasized;
            var outline = new SolidColorBrush(FocusCue.PanelColor(emphasized));
            panel.BorderBrush = outline;
            void RefreshOutline() => outline.Color = FocusCue.PanelColor(emphasized);
            PlayerTheme.Changed += RefreshOutline;
            _themeCleanup.Add(() => PlayerTheme.Changed -= RefreshOutline);
            if (wasEmphasized != emphasized)
                AddEffect(p => outline.Color = FocusCue.Mix(FocusCue.PanelColor(wasEmphasized),
                    FocusCue.PanelColor(emphasized), p), PlayerTheme.EmphasisDuration);
            if (emphasized) AutomationProperties.SetHelpText(panel, "Contains nodes highlighted in this step.");
        }
        return panel;
    }

    private readonly List<Action> _themeCleanup = [];

    public void UpdateViewport(double height, bool immersive)
    {
        if (!double.IsFinite(height) || height <= 0) return;
        foreach (var update in _viewportUpdates) update(height, immersive);
    }

    // Exactly one finite clock drives all effects in the selected view.
    private void AddEffect(Action<double> effect, TimeSpan duration)
    {
        effect(0);
        _effects.Add(effect);
        if (duration > _duration) _duration = duration;
    }

    private void ApplyProgress(double progress)
    {
        foreach (var effect in _effects)
        {
            try { effect(progress); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.WriteLine($"Visual effect skipped: {ex.GetType().Name}");
            }
        }
    }

    public void Start() => _transition?.Start();
    public void StopAndSettle()
    {
        // Cancelling optional animation cannot invalidate an already selected step.
        try { _transition?.StopAndSettle(); }
        catch (Exception ex) { System.Diagnostics.Trace.WriteLine($"Animation cleanup failed: {ex.GetType().Name}"); }
    }

    public void Dispose()
    {
        _transition?.Dispose();
        foreach (var cleanup in _themeCleanup) cleanup();
        _themeCleanup.Clear();
        foreach (var resource in _resources)
        {
            try { resource.Dispose(); }
            catch (Exception ex) { System.Diagnostics.Trace.WriteLine($"View cleanup failed: {ex.GetType().Name}"); }
        }
        _resources.Clear();
        _viewportUpdates.Clear();
        _grids.Clear();
    }
}

// A native Grid switches its definitions at measure time, using its own available
// region width (not the window width), so nested splits reflow independently.
internal sealed class ResponsiveSplitGrid : Grid
{
    private readonly Control _right;
    private readonly double _leftWeight;
    private readonly double _rightWeight;
    private readonly double _leftMinWidth;
    private readonly double _rightMinWidth;
    private bool? _stacked;
    private readonly Action _onReflow;

    public ResponsiveSplitGrid(Control left, Control right, SplitRatio ratio, Action onReflow)
        : this(left, right, ratio, onReflow, PlayerTheme.SplitMinRegionWidth, PlayerTheme.SplitMinRegionWidth) { }

    public ResponsiveSplitGrid(Control left, Control right, SplitRatio ratio, Action onReflow,
        double leftMinWidth, double rightMinWidth, double spacing = PlayerTheme.SpacingLg)
    {
        _right = right;
        _onReflow = onReflow;
        _leftMinWidth = leftMinWidth;
        _rightMinWidth = rightMinWidth;
        (_leftWeight, _rightWeight) = ratio switch
        {
            SplitRatio.WideLeft => (2, 1),
            SplitRatio.WideRight => (1, 2),
            _ => (1, 1)
        };
        ColumnSpacing = RowSpacing = spacing;
        left.VerticalAlignment = right.VerticalAlignment = VerticalAlignment.Top;
        Children.Add(left);
        Children.Add(right);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var availableWidth = Math.Max(0, availableSize.Width - ColumnSpacing);
        // Respect the authored ratio when both regions fit it. A wide visual
        // may borrow space from the other region before the split has to stack.
        var minimum = _leftMinWidth + _rightMinWidth;
        if (_leftWeight > _rightWeight) minimum = Math.Max(minimum, 2 * _rightMinWidth);
        if (_rightWeight > _leftWeight) minimum = Math.Max(minimum, 2 * _leftMinWidth);
        var stacked = availableWidth < minimum;
        if (_stacked != stacked)
        {
            if (_stacked.HasValue) _onReflow();
            _stacked = stacked;
            ColumnDefinitions = stacked ? new ColumnDefinitions("*") :
                new ColumnDefinitions
                {
                    new ColumnDefinition(new GridLength(_leftWeight, GridUnitType.Star)) { MinWidth = _leftMinWidth },
                    new ColumnDefinition(new GridLength(_rightWeight, GridUnitType.Star)) { MinWidth = _rightMinWidth }
                };
            RowDefinitions = new RowDefinitions(stacked ? "Auto,Auto" : "Auto");
            SetRow(_right, stacked ? 1 : 0);
            SetColumn(_right, stacked ? 0 : 1);
        }
        return base.MeasureOverride(availableSize);
    }
}

// Fit the whole logical viewport uniformly until labels would become too small.
// Below that threshold a local scrollbar preserves the diagram's readable scale.
internal sealed class DiagramViewport : Grid
{
    private const double MinimumScale = 0.72;
    // Exceptionally wide authored canvases remain scrollable rather than imposing
    // an unbounded minimum width on the composition.
    public static double ComfortableRegionWidth(double logicalWidth) =>
        Math.Clamp(logicalWidth * MinimumScale + 2 * PlayerTheme.SpacingSm + 2,
            PlayerTheme.SplitMinRegionWidth, 760);
    private readonly Viewbox _viewbox;
    private readonly double _logicalWidth;
    private readonly double _logicalHeight;
    private readonly ReadingProfile _reading;
    private double _maximumScale;
    private double _heightLimit = double.PositiveInfinity;
    public double ExplanationReserve { get; set; }
    public double MaximumWidth => _logicalWidth * Math.Max(MinimumScale,
        Math.Min(_maximumScale, _heightLimit / _logicalHeight));

    public DiagramViewport(Control view, double width, double height, ReadingProfile? reading = null)
    {
        _logicalWidth = width;
        _logicalHeight = height;
        _reading = reading ?? ReadingProfile.Default;
        _maximumScale = 1;
        _viewbox = new Viewbox
        {
            Child = view, Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        Children.Add(new ScrollViewer
        {
            Content = _viewbox,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled
        });
    }

    public void UpdateViewport(double height, bool immersive)
    {
        var scale = _reading.Density switch
        {
            PresentationDensity.Compact => 1.18,
            PresentationDensity.Immersive => 1.5,
            _ => 1.35
        };
        if (immersive) scale += 0.15;
        // A wide diagram can grow to stay readable, but a tall diagram does
        // not consume the whole reading area simply because width is available.
        var available = Math.Max(0, height - 98 - Math.Min(ExplanationReserve, height * 0.42));
        var heightLimit = Math.Min(height * (immersive ? 0.68 : 0.61), available);
        if (_maximumScale == scale && _heightLimit == heightLimit) return;
        _maximumScale = scale;
        _heightLimit = heightLimit;
        InvalidateMeasure();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = Math.Clamp(availableSize.Width, _logicalWidth * MinimumScale, MaximumWidth);
        // Keep the logical canvas centered when it fits, but left-anchor overflow
        // so the horizontal scrollbar reveals the full diagram from its origin.
        _viewbox.HorizontalAlignment = width <= availableSize.Width ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        if (Children[0] is ScrollViewer scroll) scroll.HorizontalContentAlignment = _viewbox.HorizontalAlignment;
        if (_viewbox.Width != width)
        {
            _viewbox.Width = width;
            _viewbox.Height = _logicalHeight * width / _logicalWidth;
        }
        return base.MeasureOverride(availableSize);
    }
}




