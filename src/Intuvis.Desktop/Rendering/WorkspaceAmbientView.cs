using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop.Rendering;

// Two broad, fixed washes in the reading viewport, separate from the lesson
// and from diagram dots. Only their compositor opacity changes over time.
internal sealed class WorkspaceAmbientView : Grid, IDisposable
{
    private readonly Border _upper;
    private readonly Border _lower;

    public WorkspaceAmbientView()
    {
        IsHitTestVisible = false;
        ClipToBounds = true;
        _upper = CreateWash(0.14, 0.18, 0.76, 0.75);
        _lower = CreateWash(0.91, 0.87, 0.83, 0.76);
        Children.Add(_upper);
        Children.Add(_lower);
        RefreshTheme();
        PlayerTheme.Changed += RefreshTheme;
    }

    private static Border CreateWash(double x, double y, double rx, double ry)
    {
        var center = new RelativePoint(x, y, RelativeUnit.Relative);
        return new Border
        {
            Opacity = 0,
            Background = new RadialGradientBrush
            {
                Center = center,
                GradientOrigin = center,
                RadiusX = new RelativeScalar(rx, RelativeUnit.Relative),
                RadiusY = new RelativeScalar(ry, RelativeUnit.Relative),
                GradientStops = [new GradientStop(), new GradientStop { Offset = 0.55 }, new GradientStop { Offset = 1 }]
            }
        };
    }

    private void RefreshTheme()
    {
        var upper = FocusCue.ColorOf(PlayerTheme.Accent);
        var lower = FocusCue.ColorOf(PlayerTheme.Information);
        SetStops((RadialGradientBrush)_upper.Background!, upper);
        SetStops((RadialGradientBrush)_lower.Background!, lower);
    }

    private static void SetStops(RadialGradientBrush brush, Color color)
    {
        brush.GradientStops[0].Color = color;
        brush.GradientStops[1].Color = Color.FromArgb(82, color.R, color.G, color.B);
        brush.GradientStops[2].Color = Color.FromArgb(0, color.R, color.G, color.B);
    }

    public void SetPhase(double seconds, bool moving)
    {
        // The gradient positions and radius stay fixed. Very slow, complementary
        // opacity intervals give depth without motion behind text or panels.
        double maximum = PlayerTheme.IsLight ? 0.068 : 0.10;
        _upper.Opacity = moving ? maximum * (0.42 + 0.58 * (0.5 + 0.5 * Math.Sin(seconds * 2 * Math.PI / 19))) : 0;
        _lower.Opacity = moving ? maximum * (0.28 + 0.48 * (0.5 + 0.5 * Math.Sin(seconds * 2 * Math.PI / 23 + 1.7))) : 0;
    }

    public void Dispose() => PlayerTheme.Changed -= RefreshTheme;
}
