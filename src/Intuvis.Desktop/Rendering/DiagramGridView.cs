using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Rendering.Composition;
using Intuvis.Desktop.Motion;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop.Rendering;

// The base grid is retained. A foreground-independent compositor layer paints
// the traveling crest at those same points, below labels, nodes and edges.
internal sealed class DiagramGridView : Control, IDisposable
{
    private readonly Dot[] _dots;
    private CompositionCustomVisual? _wave;
    private bool _active;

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
                double offset = 2 * Math.PI * (x / 310 + y / 470);
                dots.Add(new Dot(new Point(x, y), Math.Sin(offset), Math.Cos(offset)));
            }
        _dots = dots.ToArray();
        PlayerTheme.Changed += RefreshTheme;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (ElementComposition.GetElementVisual(this) is not { } element) return;
        _wave = element.Compositor.CreateCustomVisual(new WaveDrawing(_dots));
        _wave.Size = new Vector(Width, Height);
        ElementComposition.SetElementChildVisual(this, _wave);
        RefreshTheme();
        if (_active) _wave.SendHandlerMessage(true);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ReleaseWave();
        base.OnDetachedFromVisualTree(e);
    }

    private void ReleaseWave()
    {
        if (_wave is null) return;
        _wave.SendHandlerMessage(false);
        ElementComposition.SetElementChildVisual(this, null);
        _wave = null;
    }

    private void RefreshTheme()
    {
        if (_wave is not null)
        {
            var crest = Color.Parse(PlayerTheme.IsLight ? "#8065B0" : "#9C8CDE");
            var paint = new ImmutableSolidColorBrush[WaveDrawing.BrushLevels];
            for (int i = 0; i < paint.Length; i++)
                paint[i] = new ImmutableSolidColorBrush(Color.FromArgb((byte)Math.Round(185d * i / (paint.Length - 1)),
                    crest.R, crest.G, crest.B));
            _wave.SendHandlerMessage(paint);
        }
        InvalidateVisual();
    }

    public void SetActive(bool active)
    {
        if (_active == active) return;
        _active = active;
        _wave?.SendHandlerMessage(active);
    }

    public override void Render(DrawingContext context)
    {
        context.DrawRectangle(PlayerTheme.DiagramCanvas, null, new Rect(0, 0, Width, Height));
        using var opacity = context.PushOpacity(0.48);
        foreach (var dot in _dots)
            context.DrawEllipse(PlayerTheme.DiagramGrid, null, dot.Position, 0.95, 0.95);
    }

    public void Dispose()
    {
        ReleaseWave();
        PlayerTheme.Changed -= RefreshTheme;
    }

    private readonly record struct Dot(Point Position, double Sin, double Cos);

    private sealed class WaveDrawing(Dot[] dots) : AmbientVisualHandler(TimeSpan.FromMilliseconds(22))
    {
        public const int BrushLevels = 128;
        private ImmutableSolidColorBrush[]? _paint;
        protected override void SetPalette(object palette) => _paint = (ImmutableSolidColorBrush[])palette;

        protected override void DrawFrame(ImmediateDrawingContext drawingContext, double seconds)
        {
            if (_paint is not { } paint) return;
            double phase = 2 * Math.PI * seconds / 5.6;
            double sin = Math.Sin(phase), cos = Math.Cos(phase);
            double strength = Math.Clamp(seconds / 0.27, 0, 1);
            foreach (var dot in dots)
            {
                double wave = 0.5 + 0.5 * (cos * dot.Cos + sin * dot.Sin);
                int index = (int)((BrushLevels - 1) * wave * wave * strength);
                if (index > 0) drawingContext.DrawEllipse(paint[index], null, dot.Position, 0.95, 0.95);
            }
        }
    }
}
