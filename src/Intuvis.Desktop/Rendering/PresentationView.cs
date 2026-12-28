using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Intuvis.Core;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop.Rendering;

// Materialize only the visible leaves of the validated layout, in reading order.
internal sealed class PresentationView : IDisposable
{
    private readonly List<IDisposable> _resources = [];
    public Control Content { get; }

    public PresentationView(ResolvedState state)
    {
        try
        {
            var elements = state.Slide.Elements.ToDictionary(e => e.Id, StringComparer.Ordinal);
            Content = CreateLayout(state.Slide.Layout, state, elements)
                ?? new StackPanel();
        }
        catch { Dispose(); throw; }
    }

    private Control? CreateLayout(LayoutNode node, ResolvedState state,
        IReadOnlyDictionary<string, PresentationElement> elements)
    {
        switch (node)
        {
            case ElementLayout leaf:
                return state.IsVisible(leaf.ElementId) ? CreateElement(elements[leaf.ElementId], state) : null;
            case StackLayout group:
                var stack = new StackPanel { Spacing = PlayerTheme.SpacingLg };
                foreach (var child in group.Children)
                    if (CreateLayout(child, state, elements) is { } view) stack.Children.Add(view);
                return stack.Children.Count == 0 ? null : stack;
            case SplitLayout split:
                var left = CreateLayout(split.Left, state, elements);
                var right = CreateLayout(split.Right, state, elements);
                if (left is null) return right;
                if (right is null) return left;
                return new ResponsiveSplitGrid(left, right, split.Ratio);
            default:
                throw new InvalidOperationException("Unsupported validated layout.");
        }
    }

    private Control CreateElement(PresentationElement element, ResolvedState state) => element switch
    {
        TextElement text => new TextBlock
        {
            Text = text.Text, TextWrapping = TextWrapping.Wrap,
            FontSize = text.Role == TextRole.Heading ? PlayerTheme.HeadingSize :
                text.Role == TextRole.Caption ? PlayerTheme.CaptionSize : PlayerTheme.BodySize,
            FontWeight = text.Role == TextRole.Heading ? FontWeight.SemiBold : FontWeight.Normal,
            Foreground = text.Role == TextRole.Caption ? PlayerTheme.Muted : PlayerTheme.Text
        },
        CodeElement code => CreateCode(code, state),
        DiagramElement diagram => CreateDiagram(diagram, state),
        _ => throw new InvalidOperationException("Unsupported validated element.")
    };

    private Control CreateCode(CodeElement code, ResolvedState state)
    {
        var view = new CodeView(code, state.Step.Emphasis.OfType<CodeEmphasis>().Where(e => e.ElementId == code.Id));
        _resources.Add(view);
        return view;
    }

    private Control CreateDiagram(DiagramElement diagram, ResolvedState state)
    {
        var view = new DiagramView(diagram, state);
        _resources.Add(view);
        return new DiagramViewport(view, diagram.Viewport.Width, diagram.Viewport.Height);
    }

    public void Dispose()
    {
        foreach (var resource in _resources) resource.Dispose();
        _resources.Clear();
    }
}

// A native Grid switches its definitions at measure time, using its own available
// region width (not the window width), so nested splits reflow independently.
internal sealed class ResponsiveSplitGrid : Grid
{
    private readonly Control _right;
    private readonly double _leftWeight;
    private readonly double _rightWeight;
    private bool? _stacked;

    public ResponsiveSplitGrid(Control left, Control right, SplitRatio ratio)
    {
        _right = right;
        (_leftWeight, _rightWeight) = ratio switch
        {
            SplitRatio.WideLeft => (2, 1),
            SplitRatio.WideRight => (1, 2),
            _ => (1, 1)
        };
        ColumnSpacing = RowSpacing = PlayerTheme.SpacingLg;
        left.VerticalAlignment = right.VerticalAlignment = VerticalAlignment.Top;
        Children.Add(left);
        Children.Add(right);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var regionWidth = (availableSize.Width - ColumnSpacing)
            * Math.Min(_leftWeight, _rightWeight) / (_leftWeight + _rightWeight);
        var stacked = regionWidth < PlayerTheme.SplitMinRegionWidth;
        if (_stacked != stacked)
        {
            _stacked = stacked;
            ColumnDefinitions = stacked ? new ColumnDefinitions("*") :
                new ColumnDefinitions
                {
                    new ColumnDefinition(new GridLength(_leftWeight, GridUnitType.Star)),
                    new ColumnDefinition(new GridLength(_rightWeight, GridUnitType.Star))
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
    private const double MinimumScale = 0.8;
    private readonly Viewbox _viewbox;
    private readonly double _logicalWidth;
    private readonly double _logicalHeight;

    public DiagramViewport(Control view, double width, double height)
    {
        _logicalWidth = width;
        _logicalHeight = height;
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

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = Math.Clamp(availableSize.Width, _logicalWidth * MinimumScale, _logicalWidth);
        if (_viewbox.Width != width)
        {
            _viewbox.Width = width;
            _viewbox.Height = _logicalHeight * width / _logicalWidth;
        }
        return base.MeasureOverride(availableSize);
    }
}
