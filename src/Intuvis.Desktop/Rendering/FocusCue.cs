using Avalonia.Media;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop.Rendering;

// The same accent connects authored highlights in different content types.
// A panel cue is intentionally quieter than the emphasis on its contents.
internal static class FocusCue
{
    public static Color PanelColor(bool emphasized) =>
        emphasized ? Mix(PlayerTheme.BorderStrong, PlayerTheme.Accent, 0.55) : ColorOf(PlayerTheme.BorderSubtle);

    public static Color Mix(IBrush from, IBrush to, double progress) =>
        Mix(ColorOf(from), ColorOf(to), progress);

    public static Color Mix(Color from, Color to, double progress)
    {
        static byte Interpolate(byte a, byte b, double p) => (byte)Math.Round(a + (b - a) * p);
        double amount = Math.Clamp(progress, 0, 1);
        return Color.FromArgb(Interpolate(from.A, to.A, amount), Interpolate(from.R, to.R, amount),
            Interpolate(from.G, to.G, amount), Interpolate(from.B, to.B, amount));
    }

    public static Color ColorOf(IBrush brush) => ((ISolidColorBrush)brush).Color;
}
