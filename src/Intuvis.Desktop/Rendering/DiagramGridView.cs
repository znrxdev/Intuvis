using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop.Rendering;

// One retained drawing layer per diagram. Only the dot opacity changes.
internal sealed class DiagramGridView : Control, IDisposable
{
    private const int Levels = 32;
    private readonly Dot[] _dots;
    private readonly SolidColorBrush[] _brushes = new SolidColorBrush[Levels];
    private double _phase;
    private bool _moving;

    public DiagramGridView(double width, double height)
    {
        Width = width;
        Height = height;
        IsHitTestVisible = false;
        double spacing = Math.Max(22, Math.Sqrt(width * height / 520));
        var dots = new List<Dot>();
        for (double y = spacing / 2; y < height; y += spacing)
            for (double x = spacing / 2; x < width; x += spacing)
            {
                double offset = 2 * Math.PI * (x / 360 + y / 620);
                dots.Add(new Dot(new Point(x, y), Math.Sin(offset), Math.Cos(offset)));
            }
        _dots = dots.ToArray();
        for (int i = 0; i < Levels; i++) _brushes[i] = new SolidColorBrush();
        RefreshTheme();
        PlayerTheme.Changed += RefreshTheme;
    }

    private void RefreshTheme()
    {
        var tone = FocusCue.ColorOf(PlayerTheme.DiagramGrid);
        for (int i = 0; i < Levels; i++)
            _brushes[i].Color = Color.FromArgb((byte)Math.Round(tone.A * (0.31 + 0.42 * i / (Levels - 1))), tone.R, tone.G, tone.B);
        InvalidateVisual();
    }

    public void SetPhase(double phase, bool moving)
    {
        if (!_moving && !moving) return;
        _phase = phase;
        _moving = moving;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        context.DrawRectangle(PlayerTheme.DiagramCanvas, null, new Rect(0, 0, Width, Height));
        double sin = Math.Sin(_phase), cos = Math.Cos(_phase);
        foreach (var dot in _dots)
        {
            int level = _moving ? (int)Math.Round((Levels - 1) * (0.5 + 0.5 * (sin * dot.Cos - cos * dot.Sin))) : (Levels - 1) / 2;
            context.DrawEllipse(_brushes[Math.Clamp(level, 0, Levels - 1)], null, dot.Position, 0.95, 0.95);
        }
    }

    public void Dispose() => PlayerTheme.Changed -= RefreshTheme;

    private readonly record struct Dot(Point Position, double Sin, double Cos);
}
