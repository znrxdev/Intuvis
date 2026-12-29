using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace Intuvis.Desktop.Visual;

/// <summary>
/// Obsidian Violet's host-owned visual vocabulary. Presentation data cannot override these tokens.
/// The same shared brushes are available as named Avalonia resources and typed C# properties.
/// </summary>
public enum ThemePreference { System, Light, Dark }

public static class PlayerTheme
{
    public static IBrush Canvas { get; } = Brush("#0C0E14");
    public static IBrush Surface { get; } = Brush("#141720");
    public static IBrush SurfaceElevated { get; } = Brush("#1A1E29");
    public static IBrush SurfaceInteractive { get; } = Brush("#202431");
    public static IBrush BorderSubtle { get; } = Brush("#292D3A");
    public static IBrush BorderStrong { get; } = Brush("#373D4B");
    public static IBrush Accent { get; } = Brush("#B3A3FF");
    public static IBrush AccentSecondary { get; } = Brush("#A99AF9");
    public static IBrush AccentSurface { get; } = Brush("#25223C");
    public static IBrush TextPrimary { get; } = Brush("#E8EAF2");
    public static IBrush TextSecondary { get; } = Brush("#959BAC");
    public static IBrush TextMuted { get; } = Brush("#858DA1");
    public static IBrush Success { get; } = Brush("#83D5BF");
    public static IBrush Warning { get; } = Brush("#EBCB8B");
    public static IBrush Error { get; } = Brush("#F38BA8");
    public static IBrush Information { get; } = Brush("#A9D5FF");
    public static IBrush CodeSurface { get; } = Brush("#10131B");
    public static IBrush AccentHover { get; } = Brush("#C4B5FD");
    public static IBrush ErrorSurface { get; } = Brush("#39242D");
    public static IBrush ErrorPressed { get; } = Brush("#442736");
    public static IBrush OverlayScrim { get; } = Brush("#AA0C0E14");
    public static IBrush DiagramCanvas { get; } = Brush("#121421");
    public static IBrush DiagramGrid { get; } = Brush("#4A4761");
    public static IBrush DiagramHalo { get; } = Brush("#2DB3A3FF");
    public static IBrush NoteSurface { get; } = Brush("#192631");
    public static IBrush WarningNoteSurface { get; } = Brush("#2A261F");

    // Compatibility names for renderers and existing views.
    public static IBrush Background => Canvas;
    public static IBrush RaisedSurface => SurfaceElevated;
    public static IBrush Border => BorderSubtle;
    public static IBrush Text => TextPrimary;
    public static IBrush Muted => TextSecondary;
    public static IBrush AccentForeground { get; } = Brush("#0C0E14");
    public static IBrush Focus => Accent;

    // These are bundled assets, not Windows-installed fonts or network URLs.
    public static FontFamily ReadingFont { get; } = new("avares://Intuvis/Assets/Fonts/Inter#Inter");
    public static FontFamily CodeFont { get; } = new("avares://Intuvis/Assets/Fonts/JetBrainsMono#JetBrains Mono");

    public const double SpacingXs = 4;
    public const double SpacingSm = 8;
    public const double SpacingMd = 12;
    public const double SpacingLg = 20;
    public const double SpacingXl = 28;
    public const double ContentPadding = 28;
    public const double CornerRadius = 10;
    public const double ControlCornerRadius = 8;
    public const double ControlMinHeight = 36;
    public const double IconButtonSize = 36;
    public const double IconSize = 18;
    public const double BrandSize = 16;
    public const double MetadataSize = 12;
    public const double CaptionSize = 13;
    public const double ControlSize = 14;
    public const double BodySize = 17;
    public const double LineHeightBody = 27;
    public const double CodeSize = 15;
    public const double SectionSize = 18;
    public const double HeadingSize = 22;
    public const double TitleSize = 32;
    public const double WelcomeTitleSize = 42;
    public const double FocusThickness = 2;
    public const double SplitMinRegionWidth = 320;

    // Host-owned durations: never supplied by a presentation document.
    public static TimeSpan SlideFadeDuration { get; } = TimeSpan.FromMilliseconds(260);
    public static TimeSpan AppearanceDuration { get; } = TimeSpan.FromMilliseconds(300);
    public static TimeSpan EmphasisDuration { get; } = TimeSpan.FromMilliseconds(320);
    public static TimeSpan DiagramMotionDuration { get; } = TimeSpan.FromMilliseconds(430);
    public static TimeSpan InteractionDuration { get; } = TimeSpan.FromMilliseconds(120);

    /// <summary>
    /// Apply before creating controls. Native Fluent control templates retain platform input and semantics;
    /// a small set of explicit player-owned classes refines typography, shapes and interaction feedback.
    /// </summary>
    public static void Apply(Application app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.RequestedThemeVariant = ThemeVariant.Dark;

        if (!app.Styles.OfType<FluentTheme>().Any())
        {
            var fluent = new FluentTheme
            {
                DensityStyle = DensityStyle.Compact
            };
            fluent.Palettes[ThemeVariant.Dark] = BuildFluentPalette(false);
            fluent.Palettes[ThemeVariant.Light] = BuildFluentPalette(true);
            app.Styles.Add(fluent);
        }

        if (app.Resources.ContainsKey("Player.Canvas"))
            return;

        RegisterTokens(app);
        RegisterControlStyles(app);
    }

    public static bool IsLight { get; private set; }
    public static event Action? Changed;

    private static readonly (IBrush Brush, string Dark, string Light)[] Palette = [
        (Canvas, "#0C0E14", "#F6F5FB"),
        (Surface, "#141720", "#FFFFFF"),
        (SurfaceElevated, "#1A1E29", "#EEECF5"),
        (SurfaceInteractive, "#202431", "#E7E3F0"),
        (BorderSubtle, "#292D3A", "#DDD9E8"),
        (BorderStrong, "#373D4B", "#B8B1CA"),
        (Accent, "#B3A3FF", "#6C4BC1"),
        (AccentSecondary, "#A99AF9", "#6545B7"),
        (AccentSurface, "#25223C", "#E9E0FA"),
        (TextPrimary, "#E8EAF2", "#252334"),
        (TextSecondary, "#959BAC", "#545166"),
        (TextMuted, "#858DA1", "#676477"),
        (Success, "#83D5BF", "#166B56"),
        (Warning, "#EBCB8B", "#79500C"),
        (Error, "#F38BA8", "#A32649"),
        (Information, "#A9D5FF", "#235E8D"),
        (CodeSurface, "#10131B", "#FBFAFE"),
        (AccentHover, "#C4B5FD", "#6545B7"),
        (ErrorSurface, "#39242D", "#FCE6EB"),
        (ErrorPressed, "#442736", "#F5CFD9"),
        (OverlayScrim, "#AA0C0E14", "#88605D72"),
        (DiagramCanvas, "#121421", "#F2F0F8"),
        (DiagramGrid, "#4A4761", "#9E92BC"),
        (DiagramHalo, "#2DB3A3FF", "#306C4BC1"),
        (NoteSurface, "#192631", "#E1EDF8"),
        (WarningNoteSurface, "#2A261F", "#F6EDDB"),
        (AccentForeground, "#0C0E14", "#FFFFFF"),
    ];

    public static void SetLight(bool light)
    {
        if (IsLight == light) return;
        IsLight = light;
        foreach (var (brush, dark, ivory) in Palette)
            ((SolidColorBrush)brush).Color = Color.Parse(light ? ivory : dark);
        Changed?.Invoke();
    }

    private static ColorPaletteResources BuildFluentPalette(bool light)
    {
        Color Pick(IBrush brush)
        {
            var token = Palette.First(t => ReferenceEquals(t.Brush, brush));
            return Color.Parse(light ? token.Light : token.Dark);
        }
        return new ColorPaletteResources
        {
            Accent = Pick(Accent), RegionColor = Pick(Canvas), ErrorText = Pick(Error),
            BaseHigh = Pick(TextPrimary), BaseMediumHigh = Pick(TextSecondary),
            BaseMedium = Pick(TextMuted), BaseMediumLow = Pick(BorderStrong), BaseLow = Pick(BorderSubtle),
            AltHigh = Pick(Canvas), AltMediumHigh = Pick(Surface), AltMedium = Pick(SurfaceElevated),
            AltMediumLow = Pick(SurfaceInteractive), AltLow = Pick(BorderSubtle)
        };
    }

    private static void RegisterTokens(Application app)
    {
        // One source of truth for resource bindings and code-created controls.
        foreach (var (name, value) in new (string, object)[]
        {
            (nameof(Canvas), Canvas), (nameof(Surface), Surface), (nameof(SurfaceElevated), SurfaceElevated),
            (nameof(SurfaceInteractive), SurfaceInteractive), (nameof(BorderSubtle), BorderSubtle), (nameof(BorderStrong), BorderStrong),
            (nameof(Accent), Accent), (nameof(AccentSecondary), AccentSecondary), (nameof(AccentSurface), AccentSurface),
            (nameof(TextPrimary), TextPrimary), (nameof(TextSecondary), TextSecondary), (nameof(TextMuted), TextMuted),
            (nameof(Success), Success), (nameof(Warning), Warning), (nameof(Error), Error), (nameof(Information), Information),
            (nameof(CodeSurface), CodeSurface), (nameof(Focus), Focus), (nameof(AccentForeground), AccentForeground),
            (nameof(AccentHover), AccentHover), (nameof(ErrorSurface), ErrorSurface), (nameof(ErrorPressed), ErrorPressed),
            (nameof(OverlayScrim), OverlayScrim), (nameof(DiagramCanvas), DiagramCanvas),
            (nameof(DiagramGrid), DiagramGrid), (nameof(DiagramHalo), DiagramHalo),
            (nameof(NoteSurface), NoteSurface), (nameof(WarningNoteSurface), WarningNoteSurface),
            (nameof(ReadingFont), ReadingFont), (nameof(CodeFont), CodeFont),
            (nameof(SpacingXs), SpacingXs), (nameof(SpacingSm), SpacingSm), (nameof(SpacingMd), SpacingMd),
            (nameof(SpacingLg), SpacingLg), (nameof(SpacingXl), SpacingXl),
            (nameof(CornerRadius), new CornerRadius(CornerRadius)), (nameof(ControlCornerRadius), new CornerRadius(ControlCornerRadius)),
            (nameof(ContentPadding), ContentPadding), (nameof(ControlMinHeight), ControlMinHeight), (nameof(IconButtonSize), IconButtonSize),
            (nameof(BrandSize), BrandSize), (nameof(TitleSize), TitleSize), (nameof(WelcomeTitleSize), WelcomeTitleSize), (nameof(HeadingSize), HeadingSize),
            (nameof(SectionSize), SectionSize), (nameof(BodySize), BodySize), (nameof(LineHeightBody), LineHeightBody),
            (nameof(CodeSize), CodeSize), (nameof(CaptionSize), CaptionSize), (nameof(MetadataSize), MetadataSize),
            (nameof(ControlSize), ControlSize), (nameof(IconSize), IconSize), (nameof(FocusThickness), FocusThickness)
        })
            app.Resources["Player." + name] = value;
    }

    private static void RegisterControlStyles(Application app)
    {
        app.Styles.Add(new Style(s => s.OfType<TextBlock>())
        {
            Setters = { new Setter(TextBlock.FontFamilyProperty, ReadingFont) }
        });
        app.Styles.Add(new Style(s => s.OfType<TextBox>())
        {
            Setters =
            {
                new Setter(TextBox.FontFamilyProperty, ReadingFont),
                new Setter(TextBox.ForegroundProperty, TextPrimary),
                new Setter(TextBox.BackgroundProperty, Surface),
                new Setter(TextBox.BorderBrushProperty, BorderStrong),
                new Setter(TextBox.CornerRadiusProperty, new CornerRadius(ControlCornerRadius)),
                new Setter(TextBox.FontSizeProperty, ControlSize)
            }
        });
        app.Styles.Add(new Style(s => s.OfType<CheckBox>())
        {
            Setters = { new Setter(CheckBox.FontFamilyProperty, ReadingFont), new Setter(CheckBox.ForegroundProperty, TextPrimary) }
        });
        app.Styles.Add(new Style(s => s.OfType<ToggleSwitch>())
        {
            Setters = { new Setter(ToggleSwitch.FontFamilyProperty, ReadingFont), new Setter(ToggleSwitch.ForegroundProperty, TextPrimary) }
        });
        app.Styles.Add(new Style(s => s.OfType<Expander>().Class("diagram-description")
            .Template().OfType<ToggleButton>().Name("ExpanderHeader"))
        {
            Setters =
            {
                new Setter(ToggleButton.BackgroundProperty, Brushes.Transparent),
                new Setter(ToggleButton.BorderBrushProperty, Brushes.Transparent),
                new Setter(ToggleButton.ForegroundProperty, TextSecondary),
                new Setter(ToggleButton.PaddingProperty, new Thickness(SpacingSm, SpacingXs)),
                new Setter(ToggleButton.FontSizeProperty, CaptionSize)
            }
        });
        app.Styles.Add(new Style(s => s.OfType<FlyoutPresenter>().Class("player-settings"))
        {
            Setters =
            {
                new Setter(FlyoutPresenter.BackgroundProperty, SurfaceElevated),
                new Setter(FlyoutPresenter.BorderBrushProperty, BorderStrong),
                new Setter(FlyoutPresenter.CornerRadiusProperty, new CornerRadius(CornerRadius)),
                new Setter(FlyoutPresenter.PaddingProperty, new Thickness(SpacingLg))
            }
        });
        app.Styles.Add(new Style(s => s.OfType<Button>())
        {
            Setters =
            {
                new Setter(Button.FontFamilyProperty, ReadingFont),
                new Setter(Button.FontSizeProperty, ControlSize),
                new Setter(Button.FontWeightProperty, FontWeight.Medium),
                new Setter(Button.BackgroundProperty, SurfaceInteractive),
                new Setter(Button.ForegroundProperty, TextPrimary),
                new Setter(Button.BorderBrushProperty, BorderStrong),
                new Setter(Button.BorderThicknessProperty, new Thickness(1)),
                new Setter(Button.CornerRadiusProperty, new CornerRadius(ControlCornerRadius)),
                new Setter(Button.MinHeightProperty, ControlMinHeight),
                new Setter(Button.PaddingProperty, new Thickness(SpacingMd, SpacingXs)),
                new Setter(Button.HorizontalContentAlignmentProperty, HorizontalAlignment.Center),
                new Setter(Button.VerticalContentAlignmentProperty, VerticalAlignment.Center),
                // Focus indicator is defined below, so suppress only the redundant button adorner.
                new Setter(Control.FocusAdornerProperty, null)
            }
        });

        // Fluent paints its hover/pressed appearance on the ContentPresenter, not the Button.
        // Target that native template part explicitly so class-based states remain consistent.
        AddVariant("quiet", Brushes.Transparent, TextSecondary, Brushes.Transparent, SurfaceInteractive, AccentSurface, TextPrimary);
        AddVariant("primary", Accent, AccentForeground, Accent, AccentHover, AccentSecondary, AccentForeground);
        AddVariant("chrome", Brushes.Transparent, TextSecondary, Brushes.Transparent, SurfaceInteractive, SurfaceElevated, TextPrimary);
        AddVariant("caption-close", Brushes.Transparent, TextSecondary, Brushes.Transparent, ErrorSurface, ErrorPressed, Error);
        AddVariant("danger", Brushes.Transparent, Error, Brushes.Transparent, ErrorSurface, ErrorPressed, Error);
        AddVariant("explorer-open", AccentSurface, Accent, BorderSubtle, SurfaceInteractive, AccentSurface, Accent);
        RegisterNavigationStyles(app);
        app.Styles.Add(new Style(s => s.OfType<Button>().Class("icon"))
        {
            Setters =
            {
                new Setter(Button.MinHeightProperty, IconButtonSize),
                new Setter(Button.MinWidthProperty, IconButtonSize),
                new Setter(Button.PaddingProperty, new Thickness(SpacingSm))
            }
        });

        // Covers unclassified native buttons too (dialogs, legacy call sites).
        app.Styles.Add(new Style(s => s.OfType<Button>().Class(":disabled")
            .Template().OfType<ContentPresenter>().Name("PART_ContentPresenter"))
        {
            Setters =
            {
                new Setter(ContentPresenter.BackgroundProperty, SurfaceElevated),
                new Setter(ContentPresenter.ForegroundProperty, TextMuted),
                new Setter(ContentPresenter.BorderBrushProperty, BorderSubtle)
            }
        });
        app.Styles.Add(new Style(s => s.OfType<Button>().Class(":focus-visible")
            .Template().OfType<ContentPresenter>().Name("PART_ContentPresenter"))
        {
            Setters =
            {
                new Setter(ContentPresenter.BorderBrushProperty, Focus),
                new Setter(ContentPresenter.BorderThicknessProperty, new Thickness(FocusThickness))
            }
        });
        // Filled primary buttons need a dark focus ring to remain visible against violet.
        app.Styles.Add(new Style(s => s.OfType<Button>().Class("primary").Class(":focus-visible")
            .Template().OfType<ContentPresenter>().Name("PART_ContentPresenter"))
        {
            Setters =
            {
                new Setter(ContentPresenter.BorderBrushProperty, AccentForeground),
                new Setter(ContentPresenter.BorderThicknessProperty, new Thickness(FocusThickness))
            }
        });

        void AddVariant(string name, IBrush background, IBrush foreground, IBrush border,
            IBrush hover, IBrush pressed, IBrush activeForeground)
        {
            app.Styles.Add(new Style(s => s.OfType<Button>().Class(name))
            {
                Setters =
                {
                    new Setter(Button.BackgroundProperty, background),
                    new Setter(Button.ForegroundProperty, foreground),
                    new Setter(Button.BorderBrushProperty, border)
                }
            });
            AddState(":pointerover", hover);
            AddState(":pressed", pressed);
            void AddState(string state, IBrush stateBackground)
            {
                app.Styles.Add(new Style(s => s.OfType<Button>().Class(name).Class(state)
                    .Template().OfType<ContentPresenter>().Name("PART_ContentPresenter"))
                {
                    Setters =
                    {
                        new Setter(ContentPresenter.BackgroundProperty, stateBackground),
                        new Setter(ContentPresenter.ForegroundProperty, activeForeground),
                        new Setter(ContentPresenter.BorderBrushProperty, border)
                    }
                });
            }
        }
    }

    private static void RegisterNavigationStyles(Application app)
    {
        var theme = new ControlTheme(typeof(ListBoxItem))
        {
            Setters =
            {
                new Setter(ListBoxItem.TemplateProperty, new FuncControlTemplate<ListBoxItem>((_, _) => new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("*,Auto"),
                    Children =
                    {
                        new Border
                        {
                            Name = "TimelineConnector", IsHitTestVisible = false, Height = 1,
                            VerticalAlignment = VerticalAlignment.Center,
                            [Grid.ColumnProperty] = 1
                        },
                        new ContentPresenter
                        {
                            Name = "PART_ContentPresenter",
                            [!ContentPresenter.ContentProperty] = new TemplateBinding(ListBoxItem.ContentProperty),
                            [!ContentPresenter.BackgroundProperty] = new TemplateBinding(ListBoxItem.BackgroundProperty),
                            [!ContentPresenter.BorderBrushProperty] = new TemplateBinding(ListBoxItem.BorderBrushProperty),
                            [!ContentPresenter.BorderThicknessProperty] = new TemplateBinding(ListBoxItem.BorderThicknessProperty),
                            [!ContentPresenter.CornerRadiusProperty] = new TemplateBinding(ListBoxItem.CornerRadiusProperty),
                            [!ContentPresenter.PaddingProperty] = new TemplateBinding(ListBoxItem.PaddingProperty),
                            [!ContentPresenter.ForegroundProperty] = new TemplateBinding(ListBoxItem.ForegroundProperty),
                            [!ContentPresenter.HorizontalContentAlignmentProperty] = new TemplateBinding(ListBoxItem.HorizontalContentAlignmentProperty),
                            VerticalContentAlignment = VerticalAlignment.Center
                        }
                    }
                })),
                new Setter(ListBoxItem.FocusAdornerProperty, null)
            }
        };
        app.Styles.Add(new Style(s => s.OfType<ListBoxItem>().Class("lesson-choice"))
        {
            Setters =
            {
                new Setter(ListBoxItem.ThemeProperty, theme),
                new Setter(ListBoxItem.BackgroundProperty, Brushes.Transparent),
                new Setter(ListBoxItem.ForegroundProperty, TextSecondary),
                new Setter(ListBoxItem.BorderBrushProperty, Brushes.Transparent),
                new Setter(ListBoxItem.BorderThicknessProperty, new Thickness(1)),
                new Setter(ListBoxItem.CornerRadiusProperty, new CornerRadius(ControlCornerRadius))
            }
        });
        app.Styles.Add(new Style(s => s.OfType<ListBoxItem>().Class("slide-choice"))
        {
            Setters =
            {
                new Setter(ListBoxItem.MinHeightProperty, 40d),
                new Setter(ListBoxItem.PaddingProperty, new Thickness(SpacingSm, SpacingXs)),
                new Setter(ListBoxItem.MarginProperty, new Thickness(0, 0, 2, SpacingXs)),
                new Setter(ListBoxItem.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch)
            }
        });
        app.Styles.Add(new Style(s => s.OfType<ListBoxItem>().Class("step-choice"))
        {
            Setters =
            {
                new Setter(ListBoxItem.WidthProperty, 34d),
                new Setter(ListBoxItem.HeightProperty, 28d),
                new Setter(ListBoxItem.PaddingProperty, default(Thickness)),
                new Setter(ListBoxItem.FontSizeProperty, MetadataSize),
                new Setter(ListBoxItem.FontWeightProperty, FontWeight.SemiBold),
                new Setter(ListBoxItem.HorizontalContentAlignmentProperty, HorizontalAlignment.Center),
                new Setter(ListBoxItem.BorderBrushProperty, BorderSubtle)
            }
        });
        AddState("visited", AccentSurface, BorderStrong, AccentSecondary);
        AddState(":pointerover", SurfaceInteractive, BorderStrong, TextPrimary);
        AddState(":pressed", SurfaceElevated, AccentSecondary, Accent);
        AddState(":selected", AccentSurface, AccentSecondary, Accent);
        app.Styles.Add(new Style(s => s.OfType<ListBoxItem>().Class("slide-choice").Class(":selected"))
        {
            Setters = { new Setter(ListBoxItem.BorderThicknessProperty, new Thickness(2, 1, 1, 1)) }
        });
        app.Styles.Add(new Style(s => s.OfType<ListBoxItem>().Class("timeline-linked"))
        {
            Setters = { new Setter(ListBoxItem.WidthProperty, 40d) }
        });
        app.Styles.Add(new Style(s => s.OfType<ListBoxItem>().Class("timeline-linked")
            .Template().OfType<Border>().Name("TimelineConnector"))
        {
            Setters =
            {
                new Setter(Avalonia.Controls.Border.WidthProperty, 6d),
                new Setter(Avalonia.Controls.Border.BackgroundProperty, BorderStrong)
            }
        });
        app.Styles.Add(new Style(s => s.OfType<ListBoxItem>().Class("timeline-linked").Class("visited")
            .Template().OfType<Border>().Name("TimelineConnector"))
        {
            Setters = { new Setter(Avalonia.Controls.Border.BackgroundProperty, AccentSecondary) }
        });
        app.Styles.Add(new Style(s => s.OfType<ListBoxItem>().Class("lesson-choice").Class(":focus-visible"))
        {
            Setters =
            {
                new Setter(ListBoxItem.BorderBrushProperty, Focus),
                new Setter(ListBoxItem.BorderThicknessProperty, new Thickness(FocusThickness))
            }
        });

        void AddState(string state, IBrush background, IBrush border, IBrush foreground) =>
            app.Styles.Add(new Style(s => s.OfType<ListBoxItem>().Class("lesson-choice").Class(state))
            {
                Setters =
                {
                    new Setter(ListBoxItem.BackgroundProperty, background),
                    new Setter(ListBoxItem.BorderBrushProperty, border),
                    new Setter(ListBoxItem.ForegroundProperty, foreground)
                }
            });
    }

    private static Color ColorOf(IBrush brush) => ((ISolidColorBrush)brush).Color;
    private static IBrush Brush(string value) => new SolidColorBrush(Color.Parse(value));
}

