using Avalonia;
using Avalonia.Media;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop.Rendering;

internal static class DiagramRouting
{
    internal enum Axis { Horizontal, Vertical }

    private const double PortGap = 18;
    private const double Epsilon = 0.001;

    // The authored geometry gives each edge a stable preference as its nodes move.
    internal static Axis PreferredAxis(Rect from, Rect to)
    {
        var horizontal = Gap(from, to, Axis.Horizontal);
        var vertical = Gap(from, to, Axis.Vertical);
        return vertical >= PortGap && (horizontal < PortGap || vertical < horizontal)
            ? Axis.Vertical : Axis.Horizontal;
    }

    internal static Point[] Route(Rect from, Rect to, Size viewport, Axis preferred, double lane)
    {
        var other = preferred == Axis.Horizontal ? Axis.Vertical : Axis.Horizontal;
        return Orthogonal(from, to, preferred, lane) ?? Orthogonal(from, to, other, lane) ??
            DirectOrOverlap(from, to, viewport, lane);
    }

    internal static double NodeRadius(Rect rect) =>
        Math.Min(PlayerTheme.CornerRadius, Math.Min(rect.Width, rect.Height) / 4);

    internal static StreamGeometry? RoundedPath(Point[] route)
    {
        if (route.Length <= 2) return null;
        var path = new StreamGeometry();
        using var drawing = path.Open();
        drawing.BeginFigure(route[0], isFilled: false);
        for (int i = 1; i < route.Length - 1; i++)
        {
            Vector before = route[i - 1] - route[i];
            Vector after = route[i + 1] - route[i];
            var radius = Math.Min(10, Math.Min(before.Length, after.Length) / 2);
            if (radius < Epsilon)
            {
                drawing.LineTo(route[i]);
                continue;
            }
            drawing.LineTo(route[i] + before / before.Length * radius);
            drawing.QuadraticBezierTo(route[i], route[i] + after / after.Length * radius);
        }
        drawing.LineTo(route[^1]);
        drawing.EndFigure(isClosed: false);
        return path;
    }

    private static double Gap(Rect from, Rect to, Axis axis) => axis == Axis.Horizontal
        ? Math.Max(to.Left - from.Right, from.Left - to.Right)
        : Math.Max(to.Top - from.Bottom, from.Top - to.Bottom);

    private static Point[]? Orthogonal(Rect from, Rect to, Axis axis, double lane)
    {
        var gap = Gap(from, to, axis);
        if (gap <= Epsilon) return null;

        bool vertical = axis == Axis.Vertical;
        bool forward = vertical ? to.Center.Y > from.Center.Y : to.Center.X > from.Center.X;
        var start = Face(from, vertical, forward, lane);
        var end = Face(to, vertical, !forward, lane);
        double crossDistance = vertical ? end.X - start.X : end.Y - start.Y;
        if (Math.Abs(crossDistance) < Epsilon) return [start, end];
        if (gap < PortGap) return null;

        // Keep the turning channel between the two faces. Lane offsets also
        // separate the ports of authored parallel and reciprocal connectors.
        double offset = Math.Clamp(lane, -gap / 4, gap / 4);
        if (vertical)
        {
            double y = (start.Y + end.Y) / 2 + offset;
            return [start, new Point(start.X, y), new Point(end.X, y), end];
        }
        double x = (start.X + end.X) / 2 + offset;
        return [start, new Point(x, start.Y), new Point(x, end.Y), end];
    }

    private static Point Face(Rect rect, bool vertical, bool farSide, double lane)
    {
        var crossSize = vertical ? rect.Width : rect.Height;
        var offset = Math.Clamp(lane, -crossSize / 4, crossSize / 4);
        return vertical
            ? new Point(rect.Center.X + offset, farSide ? rect.Bottom : rect.Top)
            : new Point(farSide ? rect.Right : rect.Left, rect.Center.Y + offset);
    }

    private static Point[] DirectOrOverlap(Rect from, Rect to, Size viewport, double lane)
    {
        Vector direction = to.Center - from.Center;
        if (direction.Length > Epsilon)
        {
            var start = NodeExit(from, direction);
            var end = NodeExit(to, -direction);
            Vector gap = end - start;
            if ((gap.X * direction.X + gap.Y * direction.Y) > Epsilon)
            {
                if (Math.Abs(lane) < Epsilon) return [start, end];
                var normal = new Vector(-direction.Y, direction.X) / direction.Length;
                if (direction.X < 0 || direction.X == 0 && direction.Y < 0) normal = -normal;
                var mid = from.Center + direction / 2 + normal * lane;
                double insetX = Math.Min(3, viewport.Width / 2);
                double insetY = Math.Min(3, viewport.Height / 2);
                mid = new Point(Math.Clamp(mid.X, insetX, viewport.Width - insetX),
                    Math.Clamp(mid.Y, insetY, viewport.Height - insetY));
                return [NodeExit(from, mid - from.Center), mid, NodeExit(to, mid - to.Center)];
            }
        }

        // Overlap is legal. Route around the side with most room, using distinct
        // positions on the two faces even when the rectangles coincide.
        double freeRight = viewport.Width - Math.Max(from.Right, to.Right);
        double freeLeft = Math.Min(from.Left, to.Left);
        double freeBottom = viewport.Height - Math.Max(from.Bottom, to.Bottom);
        double freeTop = Math.Min(from.Top, to.Top);
        double room = Math.Max(Math.Max(freeRight, freeLeft), Math.Max(freeBottom, freeTop));
        if (room == freeRight || room == freeLeft)
        {
            bool right = room == freeRight;
            var start = Face(from, false, right, -from.Height / 6);
            var end = Face(to, false, right, to.Height / 6);
            double x = (right ? Math.Max(start.X, end.X) : Math.Min(start.X, end.X)) +
                (right ? 1 : -1) * Math.Min(18, room * 0.8);
            return [start, new Point(x, start.Y), new Point(x, end.Y), end];
        }
        bool bottom = room == freeBottom;
        var a = Face(from, true, bottom, -from.Width / 6);
        var b = Face(to, true, bottom, to.Width / 6);
        double y = (bottom ? Math.Max(a.Y, b.Y) : Math.Min(a.Y, b.Y)) +
            (bottom ? 1 : -1) * Math.Min(18, room * 0.8);
        return [a, new Point(a.X, y), new Point(b.X, y), b];
    }

    private static Point NodeExit(Rect rect, Vector direction)
    {
        double tx = Math.Abs(direction.X) < Epsilon ? double.PositiveInfinity
            : rect.Width / (2 * Math.Abs(direction.X));
        double ty = Math.Abs(direction.Y) < Epsilon ? double.PositiveInfinity
            : rect.Height / (2 * Math.Abs(direction.Y));
        double t = Math.Min(tx, ty);
        if (!double.IsFinite(t)) return rect.Center;

        var exit = rect.Center + direction * t;
        double radius = NodeRadius(rect);
        Vector local = exit - rect.Center;
        double innerX = rect.Width / 2 - radius;
        double innerY = rect.Height / 2 - radius;
        if (Math.Abs(local.X) <= innerX || Math.Abs(local.Y) <= innerY) return exit;

        // At a corner, intersect the ray with the rounded surface.
        var corner = new Vector(Math.Sign(local.X) * innerX, Math.Sign(local.Y) * innerY);
        var unit = direction / direction.Length;
        double projection = unit.X * corner.X + unit.Y * corner.Y;
        double discriminant = radius * radius - (corner.X * corner.X + corner.Y * corner.Y - projection * projection);
        if (discriminant < 0) return exit;
        double distance = projection + Math.Sqrt(discriminant);
        return distance >= 0 ? rect.Center + unit * distance : exit;
    }
}
