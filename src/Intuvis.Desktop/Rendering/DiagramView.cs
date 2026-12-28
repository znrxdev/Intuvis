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
    private static readonly Pen EdgePen = new(PlayerTheme.TextMuted, 1.6);
    private static readonly Pen ActiveEdgePen = new(PlayerTheme.AccentSecondary, 2);
    private static readonly Pen NodePen = new(PlayerTheme.TextMuted, 1.1);
    private static readonly Pen HighlightPen = new(PlayerTheme.Accent, 2.4);
    private readonly DiagramElement _diagram;
    private readonly Dictionary<string, Rect> _rectangles;
    private readonly Dictionary<string, Rect> _targetRectangles;
    private readonly Dictionary<string, Rect> _previousRectangles;
    private readonly HashSet<string> _previousEmphasis;
    private double _progress = 1;
    private readonly HashSet<string> _emphasis;
    private readonly Dictionary<string, double> _edgeLanes;
    private bool _disposed;

    public DiagramView(DiagramElement diagram, ResolvedState target,
        ResolvedState? previous = null, bool animate = false)
    {
        _diagram = diagram;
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

        _edgeLanes = diagram.Edges.ToDictionary(e => e.Id, LaneOffset, StringComparer.Ordinal);
        AccessibilitySummary = MakeSummary();
        AutomationProperties.SetName(this, AccessibilitySummary);
        AutomationProperties.SetHelpText(this,
            "Directed diagram. Highlighted nodes are marked with an asterisk.");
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
        context.DrawRectangle(PlayerTheme.DiagramCanvas, null, viewport);
        using var clip = context.PushClip(viewport);
        DrawGrid(context, viewport);

        // Connections behind the nodes. Labels are drawn last to remain legible.
        var edgeLabels = new List<(string Text, Point Anchor)>();
        foreach (var edge in _diagram.Edges)
        {
            var route = GetRoute(_rectangles[edge.From], _rectangles[edge.To], _edgeLanes[edge.Id]);
            DrawConnector(context, route, EdgePen);
            double strength = Math.Max(EmphasisStrength(edge.From), EmphasisStrength(edge.To));
            if (strength > 0)
            {
                using var opacity = context.PushOpacity(strength * 0.8);
                DrawConnector(context, route, ActiveEdgePen);
            }
            if (!string.IsNullOrWhiteSpace(edge.Label))
                edgeLabels.Add((edge.Label, route.Length == 3 ? route[1] : LongestSegmentMidpoint(route)));
        }

        foreach (var node in _diagram.Nodes)
            DrawNode(context, node);
        foreach (var (text, anchor) in edgeLabels)
            DrawEdgeLabel(context, text, anchor);
    }

    private static void DrawGrid(DrawingContext context, Rect viewport)
    {
        // Keep the background quiet, and cap drawing cost for large logical viewports.
        double spacing = Math.Max(24, Math.Sqrt(viewport.Width * viewport.Height / 500));
        using var opacity = context.PushOpacity(0.58);
        for (double y = spacing / 2; y < viewport.Height; y += spacing)
            for (double x = spacing / 2; x < viewport.Width; x += spacing)
                context.DrawEllipse(PlayerTheme.DiagramGrid, null, new Point(x, y), 1, 1);
    }

    private double EmphasisStrength(string id) =>
        Lerp(_previousEmphasis.Contains(id) ? 1 : 0, _emphasis.Contains(id) ? 1 : 0);

    private void DrawNode(DrawingContext context, DiagramNode node)
    {
        var rect = _rectangles[node.Id];
        bool highlighted = _emphasis.Contains(node.Id);
        bool hasText = rect.Width > 7 && rect.Height > 8;
        DrawNodeSurface(context, rect, PlayerTheme.SurfaceElevated, NodePen, 0.72);
        double strength = EmphasisStrength(node.Id);
        if (strength > 0)
        {
            using var emphasisOpacity = context.PushOpacity(strength);
            DrawNodeSurface(context, rect, PlayerTheme.AccentSurface, HighlightPen);
        }

        if (!hasText) return; // The complete label remains in the text summary.
        double padding = Math.Min(PlayerTheme.SpacingSm, Math.Min(rect.Width, rect.Height) * 0.12);
        double fontSize = Math.Max(7, Math.Min(PlayerTheme.SectionSize, (rect.Height - 2 * padding) * 0.55));
        var text = new FormattedText((highlighted ? "* " : "") + node.Text,
            CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            new Typeface(PlayerTheme.ReadingFont, FontStyle.Normal,
                highlighted ? FontWeight.SemiBold : FontWeight.Normal),
            fontSize, PlayerTheme.Text)
        {
            MaxTextWidth = Math.Max(1, rect.Width - 2 * padding),
            MaxTextHeight = Math.Max(1, rect.Height - 2 * padding),
            TextAlignment = TextAlignment.Center,
            Trimming = TextTrimming.CharacterEllipsis
        };
        using var clip = context.PushClip(rect);
        context.DrawText(text, new Point(rect.X + padding,
            rect.Y + Math.Max(padding, (rect.Height - text.Height) / 2)));
    }

    private static double NodeRadius(Rect rect) =>
        Math.Min(PlayerTheme.CornerRadius, Math.Min(rect.Width, rect.Height) / 4);

    private static void DrawNodeSurface(DrawingContext context, Rect rect, IBrush fill, Pen border, double borderOpacity = 1)
    {
        double radius = NodeRadius(rect);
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
        return string.CompareOrdinal(edge.From, edge.To) <= 0 ? lane : -lane;
    }

    private Point[] GetRoute(Rect from, Rect to, double laneOffset)
    {
        Vector direction = to.Center - from.Center;
        if (direction.Length > 0.001)
        {
            var start = NodeExit(from, direction);
            var end = NodeExit(to, -direction);
            Vector gap = end - start;
            if ((gap.X * direction.X + gap.Y * direction.Y) > 0.001)
            {
                if (Math.Abs(laneOffset) < 0.001) return [start, end];
                var normal = new Vector(-direction.Y, direction.X) / direction.Length;
                var mid = from.Center + direction / 2 + normal * laneOffset;
                // Leave a little room for visible connector strokes at the viewport edge.
                double marginX = Math.Min(3, Width / 2);
                double marginY = Math.Min(3, Height / 2);
                mid = new Point(Math.Clamp(mid.X, marginX, Width - marginX),
                    Math.Clamp(mid.Y, marginY, Height - marginY));
                return [NodeExit(from, mid - from.Center), mid,
                    NodeExit(to, mid - to.Center)];
            }
        }

        // Overlapping or coincident centers are legal; bend around one side rather
        // than attempting a zero-length normalization or drawing a reversed arrow.
        // When no free margin exists, this best-effort route stays clipped to the viewport.
        double freeRight = Width - Math.Max(from.Right, to.Right);
        double freeLeft = Math.Min(from.Left, to.Left);
        double freeBottom = Height - Math.Max(from.Bottom, to.Bottom);
        double freeTop = Math.Min(from.Top, to.Top);
        double room = Math.Max(Math.Max(freeRight, freeLeft), Math.Max(freeBottom, freeTop));
        if (room == freeRight || room == freeLeft)
        {
            bool right = room == freeRight;
            double fx = right ? from.Right : from.Left;
            double tx = right ? to.Right : to.Left;
            double lane = (right ? Math.Max(fx, tx) : Math.Min(fx, tx)) +
                (right ? 1 : -1) * Math.Min(18, room * 0.8);
            double fy = from.Top + from.Height / 3;
            double ty = to.Top + to.Height * 2 / 3;
            return [new Point(fx, fy), new Point(lane, fy), new Point(lane, ty), new Point(tx, ty)];
        }
        else
        {
            bool bottom = room == freeBottom;
            double fy = bottom ? from.Bottom : from.Top;
            double ty = bottom ? to.Bottom : to.Top;
            double lane = (bottom ? Math.Max(fy, ty) : Math.Min(fy, ty)) +
                (bottom ? 1 : -1) * Math.Min(18, room * 0.8);
            double fx = from.Left + from.Width / 3;
            double tx = to.Left + to.Width * 2 / 3;
            return [new Point(fx, fy), new Point(fx, lane), new Point(tx, lane), new Point(tx, ty)];
        }
    }

    internal static Point RectangleExit(Rect rect, Vector direction)
    {
        double tx = Math.Abs(direction.X) < 0.001 ? double.PositiveInfinity
            : rect.Width / (2 * Math.Abs(direction.X));
        double ty = Math.Abs(direction.Y) < 0.001 ? double.PositiveInfinity
            : rect.Height / (2 * Math.Abs(direction.Y));
        double t = Math.Min(tx, ty);
        return double.IsFinite(t) ? rect.Center + direction * t : rect.Center;
    }

    // Route to the drawn rounded boundary, not the invisible rectangular corner.
    // The rectangle still comes exclusively from the interpolated logical state.
    private static Point NodeExit(Rect rect, Vector direction)
    {
        var exit = RectangleExit(rect, direction);
        double radius = NodeRadius(rect);
        if (direction.Length < 0.001 || radius <= 0) return exit;

        Vector local = exit - rect.Center;
        double innerX = rect.Width / 2 - radius;
        double innerY = rect.Height / 2 - radius;
        if (Math.Abs(local.X) <= innerX || Math.Abs(local.Y) <= innerY) return exit;

        var corner = new Vector(Math.Sign(local.X) * innerX, Math.Sign(local.Y) * innerY);
        var unit = direction / direction.Length;
        double projection = unit.X * corner.X + unit.Y * corner.Y;
        double discriminant = radius * radius - (corner.X * corner.X + corner.Y * corner.Y - projection * projection);
        if (discriminant < 0) return exit;
        double distance = projection + Math.Sqrt(discriminant);
        return distance >= 0 ? rect.Center + unit * distance : exit;
    }

    private static void DrawConnector(DrawingContext context, Point[] route, Pen pen)
    {
        for (int i = 1; i < route.Length; i++)
            context.DrawLine(pen, route[i - 1], route[i]);
        DrawArrow(context, route[^2], route[^1], pen);
    }

    private static void DrawArrow(DrawingContext context, Point from, Point tip, Pen pen)
    {
        Vector segment = tip - from;
        if (segment.Length < 0.001) return;
        var u = segment / segment.Length;
        var normal = new Vector(-u.Y, u.X);
        double length = Math.Min(10, segment.Length);
        var back = tip - u * length;
        context.DrawLine(pen, tip, back + normal * (length * 0.43));
        context.DrawLine(pen, tip, back - normal * (length * 0.43));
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

    private void DrawEdgeLabel(DrawingContext context, string label, Point anchor)
    {
        if (Width < 20 || Height < 18) return;
        var text = new FormattedText(label, CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight, new Typeface(PlayerTheme.ReadingFont),
            PlayerTheme.BodySize, PlayerTheme.TextSecondary)
        {
            MaxTextWidth = Math.Min(160, Width - 8),
            MaxLineCount = 1,
            Trimming = TextTrimming.CharacterEllipsis
        };
        double x = Math.Clamp(anchor.X - text.Width / 2, 4, Math.Max(4, Width - text.Width - 4));
        double y = Math.Clamp(anchor.Y - text.Height - 4, 2, Math.Max(2, Height - text.Height - 2));
        context.DrawRectangle(PlayerTheme.DiagramCanvas, null,
            new Rect(x - 3, y - 1, text.Width + 6, text.Height + 2), 4, 4);
        context.DrawText(text, new Point(x, y));
    }

    private string MakeSummary()
    {
        var names = _diagram.Nodes.ToDictionary(n => n.Id, n => $"{n.Text} ({n.Id})",
            StringComparer.Ordinal);
        var lines = new List<string> { "Diagram nodes:" };
        foreach (var node in _diagram.Nodes)
            lines.Add($"{names[node.Id]}{(_emphasis.Contains(node.Id) ? " [highlighted]" : "")}");
        if (!_diagram.Edges.IsEmpty)
        {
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
        _disposed = true;
    }
}





