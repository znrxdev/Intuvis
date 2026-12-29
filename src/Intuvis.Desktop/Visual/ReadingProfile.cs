using Avalonia.Media;

namespace Intuvis.Desktop.Visual;

internal enum ReadingFontChoice
{
    Inter,
    AtkinsonHyperlegible,
    IBMPlexSans,
    SourceSans3
}

internal enum PresentationDensity
{
    Compact,
    Comfortable,
    Immersive
}

/// <summary>
/// Learner-owned reading preferences and metrics. Immersive density controls content
/// sizing independently of the window's immersive mode. Code always uses JetBrains Mono.
/// </summary>
internal sealed record ReadingProfile(ReadingFontChoice Font, PresentationDensity Density)
{
    private static readonly FontFamily Atkinson = new("avares://Intuvis/Assets/Fonts/AtkinsonHyperlegible#Atkinson Hyperlegible");
    private static readonly FontFamily Plex = new("avares://Intuvis/Assets/Fonts/IBMPlexSans#IBM Plex Sans");
    private static readonly FontFamily Source = new("avares://Intuvis/Assets/Fonts/SourceSans3#Source Sans 3");

    public static ReadingProfile Default { get; } = new(ReadingFontChoice.Inter, PresentationDensity.Comfortable);

    public FontFamily FontFamily => Font switch
    {
        ReadingFontChoice.AtkinsonHyperlegible => Atkinson,
        ReadingFontChoice.IBMPlexSans => Plex,
        ReadingFontChoice.SourceSans3 => Source,
        _ => PlayerTheme.ReadingFont
    };

    public double BodySize => Choose(16, PlayerTheme.BodySize, 20);
    public double BodyLineHeight => Choose(23, PlayerTheme.LineHeightBody, 31);
    public double HeadingSize => Choose(20, PlayerTheme.HeadingSize, 26);
    public double CaptionSize => Choose(12, PlayerTheme.CaptionSize, 15);
    public double TitleSize => Choose(28, PlayerTheme.TitleSize, 36);
    public double AnnotationSize => Choose(13, PlayerTheme.ControlSize, 16);
    public double AnnotationLineHeight => Choose(19, 21, 25);
    public double CodeSize => Choose(14, PlayerTheme.CodeSize, 17);
    public double CodeLineHeightFactor => Choose(1.16, 1.24, 1.32);
    public double ContentPadding => Choose(20, PlayerTheme.ContentPadding, 32);
    public double GroupSpacing => Choose(16, PlayerTheme.SpacingLg, 28);
    public double RelatedSpacing => Choose(8, PlayerTheme.SpacingMd, 16);
    public double ReadingMeasure => Choose(640, 700, 810);
    public double SingleColumnMeasure => Choose(880, 960, 1120);

    private double Choose(double compact, double comfortable, double immersive) => Density switch
    {
        PresentationDensity.Compact => compact,
        PresentationDensity.Immersive => immersive,
        _ => comfortable
    };
}
