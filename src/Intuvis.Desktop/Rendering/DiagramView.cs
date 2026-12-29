using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Media;
using Intuvis.Core;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop.Rendering;

/// <summary>
/// Draws validated diagram primitives in their logical viewport. All edge endpoints
/// derive from the same node rectangles; there is no recursive graph traversal.
/// The host can wrap this control in a uniformly scaling Viewbox.
/// </summary>
internal sealed class DiagramView : Control, IDisposable
{
    private static readonly Pen EdgePen = new(PlayerTheme.TextMuted, 1.65, lineCap: PenLineCap.Round);
    private static readonly Pen ActiveEdgePen = new(PlayerTheme.AccentSecondary, 2.2, lineCap: PenLineCap.Round);
    private static readonly Pen NodePen = new(PlayerTheme.TextMuted, 1.1);
    private static readonly Pen HighlightPen = new(PlayerTheme.Accent, 2.4);
    private static readonly Pen HaloPen = new(PlayerTheme.DiagramHalo, 9);
    private static readonly Pen TransitionEdgePen = new(PlayerTheme.Accent, 3.4, lineCap: PenLineCap.Round);
    private readonly DiagramElement _diagram;
    private readonly ReadingProfile _reading;
    private readonly Dictionary<string, Rect> _rectangles;
    private readonly Dictionary<string, Rect> _targetRectangles;
    private readonly Dictionary<string, Rect> _previousRectangles;
    private readonly HashSet<string> _previousEmphasis;
    private double _progress = 1;
    private readonly HashSet<string> _emphasis;
    private readonly Dictionary<string, (DiagramRouting.Axis Axis, double Lane)> _edgeRoutes;
    private readonly Dictionary<string, FormattedText> _nodeLabels;
    private readonly Dictionary<string, FormattedText> _edgeLabels;
    private bool _disposed;

    public DiagramView(DiagramElement diagram, ResolvedState target,
        ResolvedState? previous = null, bool animate = false, ReadingProfile? reading = null)
    {
        _diagram = diagram;
        _reading = reading ?? ReadingProfile.Default;
        Width = diagram.Viewport.Width;
        Height = diagram.Viewport.Height;
        ClipToBounds = true;
        _targetRectangles = diagram.Nodes.ToDictionary(n => n.Id, n =>
        {
            var b = target.GetNodeBounds(diagram.Id, n.Id);
            return new Rect(b.X, b.Y, b.Width, b.Height);
        }, StringComparer.Ordinal);
        _emphasis = target.Step.Emphasis.OfType<NodeEmphasis>()
            .Where(e => e.ElementId == diagram.Id)
            .Select(e => e.NodeId).ToHashSet(StringComparer.Ordinal);

        // Previous positions are valid only for the same immutable slide in the
        // active document and a diagram already visible in the previous state.
        bool canAnimate = animate && previous is not null &&
            previous.SlideIndex == target.SlideIndex &&
            ReferenceEquals(previous.Slide, target.Slide) &&
            previous.IsVisible(diagram.Id);
        _previousRectangles = canAnimate
            ? diagram.Nodes.ToDictionary(n => n.Id, n =>
            {
                var b = previous!.GetNodeBounds(diagram.Id, n.Id);
                return new Rect(b.X, b.Y, b.Width, b.Height);
            }, StringComparer.Ordinal)
            : new Dictionary<string, Rect>(_targetRectangles, StringComparer.Ordinal);
        _previousEmphasis = canAnimate
            ? previous!.Step.Emphasis.OfType<NodeEmphasis>()
                .Where(e => e.ElementId == diagram.Id)
                .Select(e => e.NodeId).ToHashSet(StringComparer.Ordinal)
            : new HashSet<string>(_emphasis, StringComparer.Ordinal);
        _rectangles = new Dictionary<string, Rect>(_targetRectangles, StringComparer.Ordinal);
        if (canAnimate) SetProgress(0);

        var authoredBounds = diagram.Nodes.ToDictionary(n => n.Id,
            n => new Rect(n.Bounds.X, n.Bounds.Y, n.Bounds.Width, n.Bounds.Height), StringComparer.Ordinal);
        _edgeRoutes = diagram.Edges.ToDictionary(e => e.Id,
            e => (DiagramRouting.PreferredAxis(authoredBounds[e.From], authoredBounds[e.To]), LaneOffset(e)),
            StringComparer.Ordinal);
        _nodeLabels = diagram.Nodes.Where(n => n.Bounds.Width > 7 && n.Bounds.Height > 8)
            .ToDictionary(n => n.Id, CreateNodeLabel, StringComparer.Ordinal);
        _edgeLabels = diagram.Edges.Where(e => !string.IsNullOrWhiteSpace(e.Label) && Width >= 20 && Height >= 18)
            .ToDictionary(e => e.Id, e => CreateEdgeLabel(e.Label!), StringComparer.Ordinal);
        AccessibilitySummary = MakeSummary();
        AutomationProperties.SetName(this, AccessibilitySummary);
        AutomationProperties.SetHelpText(this,
            "Directed diagram. Highlighted nodes use a brighter outline and, where there is room, a dot.");
        PlayerTheme.Changed += InvalidateVisual;
    }

    // The host may also expose this as selectable/readable text below the diagram.
    public string AccessibilitySummary { get; }

    /// <summary>
    /// Applies the presentation-owned eased scalar. All rendered geometry (nodes,
    /// labels, connectors and arrowheads) uses the same interpolated rectangles.
    /// </summary>
    public void SetProgress(double progress)
    {
        if (_disposed) return;
        _progress = double.IsFinite(progress) ? Math.Clamp(progress, 0, 1) : 1;
        foreach (var node in _diagram.Nodes)
        {
            var from = _previousRectangles[node.Id];
            var to = _targetRectangles[node.Id];
            _rectangles[node.Id] = _progress >= 1 ? to : _progress <= 0 ? from :
                new Rect(Lerp(from.X, to.X), Lerp(from.Y, to.Y),
                    Lerp(from.Width, to.Width), Lerp(from.Height, to.Height));
        }
        InvalidateVisual();
    }

    public void Settle() => SetProgress(1);

    private double Lerp(double from, double to) => from + (to - from) * _progress;

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (_disposed) return;

        var viewport = new Rect(0, 0, Width, Height);
        using var clip = context.PushClip(viewport);

        // Connections behind the nodes. Labels are drawn last to remain legible.
        var edgeLabels = new List<(FormattedText Text, Point Anchor)>();
        foreach (var edge in _diagram.Edges)
        {
            var route = GetRoute(edge);
            var path = DiagramRouting.RoundedPath(route);
            DrawConnector(context, route, path, EdgePen);
            double strength = Math.Max(EmphasisStrength(edge.From), EmphasisStrength(edge.To));
            if (strength > 0)
            {
                using var opacity = context.PushOpacity(strength * 0.8);
                DrawConnector(context, route, path, ActiveEdgePen);
            }
            // A finite emphasis wash follows changes to the endpoints of an
            // existing authored edge. No inferred traversal or direction is added.
            if (_progress is > 0 and < 1 &&
                (EndpointChanged(edge.From) || EndpointChanged(edge.To)))
            {
                using var opacity = context.PushOpacity(0.32 * Math.Sin(Math.PI * _progress));
                DrawConnector(context, route, path, TransitionEdgePen);
            }
            if (_edgeLabels.TryGetValue(edge.Id, out var label))
                edgeLabels.Add((label, LongestSegmentMidpoint(route)));
        }

        foreach (var node in _diagram.Nodes)
            DrawHalo(context, node.Id);
        foreach (var node in _diagram.Nodes)
            DrawNode(context, node);
        foreach (var (text, anchor) in edgeLabels)
            DrawEdgeLabel(context, text, anchor);
    }

    private double EmphasisStrength(string id) =>
        Lerp(_previousEmphasis.Contains(id) ? 1 : 0, _emphasis.Contains(id) ? 1 : 0);

    private bool EndpointChanged(string id) => _previousRectangles[id] != _targetRectangles[id] ||
        _previousEmphasis.Contains(id) != _emphasis.Contains(id);

    private void DrawHalo(DrawingContext context, string id)
    {
        double strength = EmphasisStrength(id);
        if (strength <= 0) return;
        var rect = _rectangles[id];
        var radius = DiagramRouting.NodeRadius(rect);
        using var opacity = context.PushOpacity(strength);
        context.DrawRectangle(null, HaloPen, rect, radius, radius);
    }

    private void DrawNode(DrawingContext context, DiagramNode node)
    {
        var rect = _rectangles[node.Id];
        DrawNodeSurface(context, rect, PlayerTheme.SurfaceElevated, NodePen, 0.72);
        double strength = EmphasisStrength(node.Id);
        if (strength > 0)
        {
            using var emphasisOpacity = context.PushOpacity(strength);
            DrawNodeSurface(context, rect, PlayerTheme.AccentSurface, HighlightPen);
            if (rect.Width >= 26 && rect.Height >= 28)
                context.DrawEllipse(PlayerTheme.Accent, null, new Point(rect.X + 8, rect.Y + 8), 2.3, 2.3);
        }

        if (!_nodeLabels.TryGetValue(node.Id, out var label)) return;
        using var clip = context.PushClip(rect);
        context.DrawText(label, new Point(rect.X + LabelPadding(rect.Width, rect.Height),
            rect.Y + Math.Max(0, (rect.Height - label.Height) / 2)));
    }

    private static double LabelPadding(double width, double height) =>
        Math.Min(PlayerTheme.SpacingSm, Math.Min(width, height) * 0.12);

    private FormattedText CreateNodeLabel(DiagramNode node)
    {
        var bounds = node.Bounds;
        double padding = LabelPadding(bounds.Width, bounds.Height);
        // Logical coordinates still bound glyphs. The viewport scales every
        // label, node and connector together.
        double fontSize = Math.Max(7, Math.Min(20 * _reading.BodySize / PlayerTheme.BodySize,
            (bounds.Height - 2 * padding) * 0.55));
        double textWidth = Math.Max(1, bounds.Width - 2 * padding);
        var measured = Format(fontSize, FontWeight.SemiBold);
        // Fit common short labels on one line at both weights. Keep a readable
        // type size for longer labels and let the bounded text formatter wrap them.
        double fittedSize = measured.Width > textWidth
            ? Math.Max(Math.Min(15 * _reading.BodySize / PlayerTheme.BodySize, fontSize),
                fontSize * textWidth / (measured.Width + 1))
            : fontSize;
        var text = _emphasis.Contains(node.Id) && fittedSize == fontSize
            ? measured
            : Format(fittedSize, _emphasis.Contains(node.Id) ? FontWeight.SemiBold : FontWeight.Normal);
        text.MaxTextWidth = textWidth;
        text.MaxTextHeight = Math.Max(1, bounds.Height - 2 * padding);
        text.TextAlignment = TextAlignment.Center;
        text.Trimming = TextTrimming.CharacterEllipsis;
        return text;

        FormattedText Format(double size, FontWeight weight) => new(node.Text,
            CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            new Typeface(_reading.FontFamily, FontStyle.Normal, weight), size, PlayerTheme.Text);
    }

    private static void DrawNodeSurface(DrawingContext context, Rect rect, IBrush fill, Pen border, double borderOpacity = 1)
    {
        double radius = DiagramRouting.NodeRadius(rect);
        context.DrawRectangle(fill, null, rect, radius, radius);

        // Inset the stroke so authored nodes at the viewport boundary retain their outline.
        double inset = border.Thickness / 2;
        if (rect.Width <= 2 * inset || rect.Height <= 2 * inset) return;
        var inner = new Rect(rect.X + inset, rect.Y + inset,
            rect.Width - 2 * inset, rect.Height - 2 * inset);
        double innerRadius = Math.Max(0, radius - inset);
        using var outlineOpacity = context.PushOpacity(borderOpacity);
        context.DrawRectangle(null, border, inner, innerRadius, innerRadius);
    }

    private double LaneOffset(DiagramEdge edge)
    {
        // Distinct lanes for ordinary reciprocal/parallel edges avoid completely
        // covering one direction or label with another. Dense diagrams may still
        // need the full text summary.
        var siblings = _diagram.Edges.Where(e =>
            (e.From == edge.From && e.To == edge.To) ||
            (e.From == edge.To && e.To == edge.From)).ToArray();
        if (siblings.Length <= 1) return 0;
        int index = Array.FindIndex(siblings, e => e.Id == edge.Id);
        double lane = (index / (double)(siblings.Length - 1) - 0.5) * 40;
        return lane;
    }

    private Point[] GetRoute(DiagramEdge edge)
    {
        var (axis, lane) = _edgeRoutes[edge.Id];
        return DiagramRouting.Route(_rectangles[edge.From], _rectangles[edge.To], new Size(Width, Height), axis, lane);
    }

    private static void DrawConnector(DrawingContext context, Point[] route, Geometry? path, Pen pen)
    {
        if (path is null) context.DrawLine(pen, route[0], route[^1]);
        else context.DrawGeometry(null, pen, path);

        // The last nonzero segment is the arrow's incoming tangent.
        for (int i = route.Length - 2; i >= 0; i--)
        {
            Vector tangent = route[^1] - route[i];
            if (tangent.Length < 0.001) continue;
            DrawArrow(context, route[i], route[^1], pen);
            break;
        }
    }

    private static void DrawArrow(DrawingContext context, Point from, Point tip, Pen pen)
    {
        Vector segment = tip - from;
        if (segment.Length < 0.001) return;
        var u = segment / segment.Length;
        var normal = new Vector(-u.Y, u.X);
        double length = Math.Min(9, segment.Length);
        var back = tip - u * length;
        context.DrawLine(pen, tip, back + normal * (length * 0.38));
        context.DrawLine(pen, tip, back - normal * (length * 0.38));
    }

    private static Point LongestSegmentMidpoint(Point[] route)
    {
        Point result = route[0];
        double best = -1;
        for (int i = 1; i < route.Length; i++)
        {
            Vector delta = route[i] - route[i - 1];
            if (delta.Length <= best) continue;
            best = delta.Length;
            result = route[i - 1] + delta / 2;
        }
        return result;
    }

    private FormattedText CreateEdgeLabel(string label) =>
        new(label, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            new Typeface(_reading.FontFamily), _reading.BodySize, PlayerTheme.TextSecondary)
        {
            MaxTextWidth = Math.Min(160, Width - 8),
            MaxLineCount = 1,
            Trimming = TextTrimming.CharacterEllipsis
        };

    private void DrawEdgeLabel(DrawingContext context, FormattedText text, Point anchor)
    {
        double x = Math.Clamp(anchor.X - text.Width / 2, 4, Math.Max(4, Width - text.Width - 4));
        double y = Math.Clamp(anchor.Y - text.Height - 4, 2, Math.Max(2, Height - text.Height - 2));
        context.DrawRectangle(PlayerTheme.DiagramCanvas, null,
            new Rect(x - 3, y - 1, text.Width + 6, text.Height + 2), 4, 4);
        context.DrawText(text, new Point(x, y));
    }

    private string MakeSummary()
    {
        var repeatedLabels = _diagram.Nodes.GroupBy(n => n.Text, StringComparer.Ordinal)
            .Where(group => group.Count() > 1).Select(group => group.Key).ToHashSet(StringComparer.Ordinal);
        var names = _diagram.Nodes.ToDictionary(n => n.Id,
            n => repeatedLabels.Contains(n.Text) ? $"{n.Text} ({n.Id})" : n.Text, StringComparer.Ordinal);
        var lines = new List<string>();
        if (_emphasis.Count > 0)
        {
            var highlighted = _diagram.Nodes.Where(n => _emphasis.Contains(n.Id)).Select(n => names[n.Id]);
            lines.Add($"Highlighted: {string.Join(", ", highlighted)}");
            lines.Add("");
        }
        lines.Add($"Nodes: {string.Join(", ", _diagram.Nodes.Select(node => names[node.Id]))}");
        if (!_diagram.Edges.IsEmpty)
        {
            lines.Add("");
            lines.Add("Directed connections:");
            foreach (var edge in _diagram.Edges)
                lines.Add($"{names[edge.From]} to {names[edge.To]}{(string.IsNullOrWhiteSpace(edge.Label) ? "" : $": {edge.Label}")}");
        }
        return string.Join(Environment.NewLine, lines);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new DiagramPeer(this);

    private sealed class DiagramPeer(DiagramView owner) : ControlAutomationPeer(owner)
    {
        protected override string GetNameCore() => owner.AccessibilitySummary;
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;
    }

    public void Dispose()
    {
        PlayerTheme.Changed -= InvalidateVisual;
        _disposed = true;
    }
}





