using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace Intuvis.Desktop.Visual;

/// <summary>
/// The player-owned visual vocabulary. Presentation data cannot override these tokens.
/// Native Fluent control templates retain keyboard behavior and focus adorners.
/// </summary>
public static class PlayerTheme
{
    private static Color BackgroundColor { get; } = Color.Parse("#111B28");
    private static Color AccentColor { get; } = Color.Parse("#6EDCCB");
    private static Color ErrorColor { get; } = Color.Parse("#FFACB4");

    public static IBrush Background { get; } = new ImmutableSolidColorBrush(BackgroundColor);
    public static IBrush Surface { get; } = Brush("#1B2938");
    public static IBrush RaisedSurface { get; } = Brush("#25384A");
    public static IBrush Border { get; } = Brush("#788B9E");
    public static IBrush Text { get; } = Brush("#F1F5F9");
    public static IBrush Muted { get; } = Brush("#B9C6D5");
    public static IBrush Accent { get; } = new ImmutableSolidColorBrush(AccentColor);
    public static IBrush AccentForeground { get; } = Background;
    public static IBrush Warning { get; } = Brush("#FFD08B");
    public static IBrush Error { get; } = new ImmutableSolidColorBrush(ErrorColor);
    public static IBrush CodeSurface { get; } = Brush("#0D1622");
    public static IBrush Focus { get; } = Accent;

    public static FontFamily ReadingFont { get; } = new("Segoe UI");
    public static FontFamily CodeFont { get; } = new("Consolas");

    public const double SpacingXs = 4;
    public const double SpacingSm = 8;
    public const double SpacingMd = 12;
    public const double SpacingLg = 20;
    public const double SpacingXl = 28;
    public const double ContentPadding = 28;
    public const double CornerRadius = 8;
    public const double ControlMinHeight = 40;
    public const double CaptionSize = 13;
    public const double ControlSize = 14;
    public const double BodySize = 17;
    public const double CodeSize = 15;
    public const double HeadingSize = 22;
    public const double TitleSize = 30;
    public const double FocusThickness = 2;
    public const double SplitMinRegionWidth = 320;

    // These host-owned durations are never provided by a presentation document.
    public static TimeSpan SlideFadeDuration { get; } = TimeSpan.FromMilliseconds(200);
    public static TimeSpan AppearanceDuration { get; } = TimeSpan.FromMilliseconds(160);
    public static TimeSpan EmphasisDuration { get; } = TimeSpan.FromMilliseconds(160);
    public static TimeSpan DiagramMotionDuration { get; } = TimeSpan.FromMilliseconds(220);

    /// <summary>
    /// Apply before creating controls. Intuvis deliberately uses a single dark learning surface
    /// in the MVP. The app-level motion toggle is separate from theme and document state.
    /// If the host already supplies FluentTheme, preserve it instead of adding another.
    /// </summary>
    public static void Apply(Application app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.RequestedThemeVariant = ThemeVariant.Dark;

        if (app.Styles.OfType<FluentTheme>().Any())
            return;

        var fluent = new FluentTheme();
        fluent.Palettes[ThemeVariant.Dark] = new ColorPaletteResources
        {
            Accent = AccentColor,
            RegionColor = BackgroundColor,
            ErrorText = ErrorColor
        };
        app.Styles.Add(fluent);
    }

    private static IBrush Brush(string value) => new ImmutableSolidColorBrush(Color.Parse(value));
}

