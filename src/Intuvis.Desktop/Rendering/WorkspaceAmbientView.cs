using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Rendering.Composition;
using Intuvis.Desktop.Motion;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop.Rendering;

// A work-area-sized compositor layer behind text and panels. Global brush
// opacity is baked into each gradient to avoid compositing a full-size group.
internal sealed class WorkspaceAmbientView : Control, IDisposable
{
    private CompositionCustomVisual? _surface;
    private bool _active;

    public WorkspaceAmbientView()
    {
        IsHitTestVisible = false;
        ClipToBounds = true;
        PlayerTheme.Changed += RefreshTheme;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (ElementComposition.GetElementVisual(this) is not { } host) return;
        _surface = host.Compositor.CreateCustomVisual(new WorkspaceDrawing());
        _surface.Size = new Vector(Bounds.Width, Bounds.Height);
        ElementComposition.SetElementChildVisual(this, _surface);
        RefreshTheme();
        if (_active) _surface.SendHandlerMessage(true);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_surface is not null) _surface.Size = new Vector(finalSize.Width, finalSize.Height);
        return base.ArrangeOverride(finalSize);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ReleaseSurface();
        base.OnDetachedFromVisualTree(e);
    }

    private void ReleaseSurface()
    {
        if (_surface is null) return;
        _surface.SendHandlerMessage(false);
        ElementComposition.SetElementChildVisual(this, null);
        _surface = null;
    }

    public void SetActive(bool active)
    {
        if (_active == active) return;
        _active = active;
        _surface?.SendHandlerMessage(active);
    }

    private void RefreshTheme()
    {
        if (_surface is null) return;
        _surface.SendHandlerMessage(new Washes(
            CreateWash(FocusCue.ColorOf(PlayerTheme.Accent), PlayerTheme.IsLight ? 0.094 : 0.145, 0.17, 0.20, 0.82, 0.79),
            CreateWash(FocusCue.ColorOf(PlayerTheme.Information), PlayerTheme.IsLight ? 0.062 : 0.105, 0.88, 0.80, 0.87, 0.79)));
    }

    private static IImmutableBrush[] CreateWash(Color tone, double peak, double x, double y, double rx, double ry)
    {
        var brushes = new IImmutableBrush[64];
        var center = new RelativePoint(x, y, RelativeUnit.Relative);
        for (int i = 0; i < brushes.Length; i++)
        {
            double opacity = peak * i / (brushes.Length - 1);
            Color Stop(double distance) => Color.FromArgb((byte)Math.Round(255 * opacity * distance), tone.R, tone.G, tone.B);
            brushes[i] = new RadialGradientBrush
            {
                Center = center,
                GradientOrigin = center,
                RadiusX = new RelativeScalar(rx, RelativeUnit.Relative),
                RadiusY = new RelativeScalar(ry, RelativeUnit.Relative),
                GradientStops = [new GradientStop(Stop(1), 0), new GradientStop(Stop(0.29), 0.52), new GradientStop(Stop(0), 1)]
            }.ToImmutable();
        }
        return brushes;
    }

    public void Dispose()
    {
        ReleaseSurface();
        PlayerTheme.Changed -= RefreshTheme;
    }

    private sealed record Washes(IImmutableBrush[] Violet, IImmutableBrush[] Cool);

    private sealed class WorkspaceDrawing() : AmbientVisualHandler(TimeSpan.FromMilliseconds(30))
    {
        private Washes? _washes;
        protected override void SetPalette(object palette) => _washes = (Washes)palette;

        protected override void DrawFrame(ImmediateDrawingContext drawingContext, double seconds)
        {
            if (_washes is not { } washes) return;
            var size = EffectiveSize;
            // The transparent radii finish inside these bounds. Avoid shading
            // the whole window twice to render light anchored at two corners.
            var upper = new Rect(0, 0, size.X * 0.78, size.Y * 0.83);
            var lower = new Rect(size.X * 0.31, size.Y * 0.28, size.X * 0.69, size.Y * 0.72);
            drawingContext.DrawRectangle(AtPhase(washes.Violet, seconds, 5.8, 0), null, upper);
            drawingContext.DrawRectangle(AtPhase(washes.Cool, seconds, 7.1, 2.4), null, lower);
        }

        private static IImmutableBrush AtPhase(IImmutableBrush[] brushes, double t, double period, double offset)
        {
            double strength = (0.20 + 0.80 * (0.5 - 0.5 * Math.Cos(t * 2 * Math.PI / period + offset))) * Math.Clamp(t / 0.33, 0, 1);
            return brushes[(int)Math.Round(strength * (brushes.Length - 1))];
        }
    }
}
