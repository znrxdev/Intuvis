using Intuvis.Core;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop.Rendering;

// The policy uses the authored slide composition. Keeping it stable between
// steps avoids shifting the entire reading column when an element is revealed.
internal static class AdaptiveLearningLayout
{
    internal enum Focus { Reading, Code, Visual, Comparison, Mixed }

    internal sealed record PageMetrics(Focus ContentFocus, double MaxWidth, double Padding, double Spacing, bool Center);

    public static PageMetrics ForSlide(Slide slide, ReadingProfile reading, bool immersive)
    {
        int code = slide.Elements.Count(element => element is CodeElement);
        int diagrams = slide.Elements.Count(element => element is DiagramElement);
        bool split = ContainsSplit(slide.Layout);
        var focus = (code, diagrams, split) switch
        {
            (0, 0, false) => Focus.Reading,
            (0, 0, true) => Focus.Comparison,
            (> 0, > 0, _) => Focus.Mixed,
            (> 1, 0, true) or (0, > 1, true) => Focus.Comparison,
            (> 0, 0, _) => Focus.Code,
            _ => Focus.Visual
        };

        // Prose retains its own reading measure even on large displays.
        // Media regions receive more width when it can actually benefit them.
        double width = focus switch
        {
            Focus.Reading => reading.ReadingMeasure,
            Focus.Code when split => Math.Max(1440, reading.SingleColumnMeasure * 1.5),
            Focus.Code => reading.SingleColumnMeasure * 1.4,
            Focus.Visual when split => Math.Max(1440, reading.SingleColumnMeasure * 1.5),
            Focus.Visual => reading.SingleColumnMeasure * 1.25,
            Focus.Comparison when code > 1 || diagrams > 1 => Math.Max(1440, reading.SingleColumnMeasure * 1.7),
            Focus.Comparison => Math.Max(1440, 2 * reading.ReadingMeasure + reading.GroupSpacing),
            _ => Math.Max(1560, reading.SingleColumnMeasure * 1.65)
        };
        if (immersive && focus != Focus.Reading)
            width *= 1.12;

        return new PageMetrics(focus, Math.Min(width, 1920), reading.ContentPadding,
            reading.RelatedSpacing + (immersive ? 4 : 0), Center: true);
    }

    private static bool ContainsSplit(LayoutNode layout) =>
        layout is SplitLayout || layout is StackLayout group && group.Children.Any(ContainsSplit);
}
