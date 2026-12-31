using System.Reflection;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AvaloniaEdit;
using Intuvis.Core;

internal static class ReadingPreferenceChecks
{
    public static void Run(Assembly desktop)
    {
        var preferences = desktop.GetType("Intuvis.Desktop.Motion.AnimationPreferences", throwOnError: true)!;
        var profile = desktop.GetType("Intuvis.Desktop.Visual.ReadingProfile", throwOnError: true)!;
        var font = desktop.GetType("Intuvis.Desktop.Visual.ReadingFontChoice", throwOnError: true)!;
        var density = desktop.GetType("Intuvis.Desktop.Visual.PresentationDensity", throwOnError: true)!;
        object NewProfile(string family, string sizing) =>
            Activator.CreateInstance(profile, Enum.Parse(font, family), Enum.Parse(density, sizing))!;
        object Read(object settings, string property) => preferences.GetProperty(property)!.GetValue(settings)!;
        object Metric(object reading, string property) => profile.GetProperty(property)!.GetValue(reading)!;
        bool Set(object settings, string method, object value) =>
            (bool)preferences.GetMethod(method)!.Invoke(settings, [value, null])!;

        var path = Path.Combine(Path.GetTempPath(), $"intuvis-reading-check-{Guid.NewGuid():N}.json");
        object Load() => preferences.GetMethod("Load")!.Invoke(null, [path])!;
        try
        {
            var defaultReading = NewProfile("Inter", "Comfortable");
            var fresh = Load();
            Check(Equals(Read(fresh, "Reading"), defaultReading) && !(bool)Read(fresh, "GuidedFocus"),
                "fresh reading preferences keep comfortable Inter and unobtrusive default focus");

            File.WriteAllText(path, """{"animationsEnabled":false}""");
            var legacy = Load();
            Check(!(bool)Read(legacy, "Enabled") && Equals(Read(legacy, "Reading"), defaultReading) &&
                !(bool)Read(legacy, "GuidedFocus"), "legacy settings preserve the animation choice");
            Check(!(bool)Read(legacy, "AmbientEnabled") && !(bool)Read(legacy, "WorkspaceAmbientEnabled") && Read(legacy, "Theme").ToString() == "Dark",
                "legacy reduced animation preference also initializes ambient off and preserves Obsidian");

            var alternate = NewProfile("AtkinsonHyperlegible", "Immersive");
            Check(Set(legacy, "TrySetReadingProfile", alternate) &&
                Set(legacy, "TrySetGuidedFocus", true) && Set(legacy, "TrySetEnabled", true),
                "reading, focus and motion preference updates persist");
            var reloaded = Load();
            Check(Equals(Read(reloaded, "Reading"), alternate) && (bool)Read(reloaded, "GuidedFocus") &&
                (bool)Read(reloaded, "Enabled"), "successive preference writes retain every setting");

            File.WriteAllText(path, """{"animationsEnabled":false,"readingFont":"10","density":"unknown","guidedFocus":true}""");
            var invalid = Load();
            Check(Equals(Read(invalid, "Reading"), defaultReading) && !(bool)Read(invalid, "Enabled") &&
                (bool)Read(invalid, "GuidedFocus"), "unknown choices fall back independently without losing valid preferences");
        }
        finally
        {
            File.Delete(path);
        }

        var workspace = Directory.CreateTempSubdirectory("intuvis-settings-promotion-");
        var currentPath = Path.Combine(workspace.FullName, "Intuvis", "settings.json");
        var previewPath = Path.Combine(workspace.FullName, "Intuvis.Cognitive", "settings.json");
        object LoadProfile() => preferences.GetMethod("LoadProfile", BindingFlags.Static | BindingFlags.NonPublic)!
            .Invoke(null, [workspace.FullName])!;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(currentPath)!);
            Directory.CreateDirectory(Path.GetDirectoryName(previewPath)!);
            const string legacyJson = """{"animationsEnabled":false}""";
            const string previewJson = """
                {"animationsEnabled":true,"ambientEnabled":false,"workspaceAmbientEnabled":true,
                "theme":"Light","readingFont":"AtkinsonHyperlegible","density":"Immersive","guidedFocus":true}
                """;
            File.WriteAllText(currentPath, legacyJson);
            Check(!(bool)Read(LoadProfile(), "Enabled"), "upgrading without an experimental profile respects legacy motion off");

            File.WriteAllText(previewPath, previewJson);
            var migrated = LoadProfile();
            Check((bool)Read(migrated, "Enabled") && !(bool)Read(migrated, "AmbientEnabled") &&
                (bool)Read(migrated, "WorkspaceAmbientEnabled") && (bool)Read(migrated, "GuidedFocus") &&
                Equals(Read(migrated, "Reading"), NewProfile("AtkinsonHyperlegible", "Immersive")) &&
                Read(migrated, "Theme").ToString() == "Light" && File.ReadAllText(currentPath) == legacyJson,
                "the permanent build adopts the experimental preferences with the legacy file intact until save");
            Check(Set(migrated, "TrySetEnabled", false) && !(bool)Read(LoadProfile(), "Enabled") &&
                File.ReadAllText(previewPath) == previewJson, "a permanent preference save takes precedence on future launches");

            File.Delete(currentPath);
            Check((bool)Read(LoadProfile(), "Enabled") && File.Exists(currentPath) && File.ReadAllText(previewPath) == previewJson,
                "the first launch with no permanent profile creates it from the experimental settings");
        }
        finally
        {
            File.Delete(currentPath);
            File.Delete(previewPath);
            Directory.Delete(Path.GetDirectoryName(currentPath)!);
            Directory.Delete(Path.GetDirectoryName(previewPath)!);
            workspace.Delete();
        }

        var compact = NewProfile("Inter", "Compact");
        var comfortable = NewProfile("Inter", "Comfortable");
        var immersive = NewProfile("Inter", "Immersive");
        Check((double)Metric(compact, "BodySize") < (double)Metric(comfortable, "BodySize") &&
            (double)Metric(comfortable, "BodySize") < (double)Metric(immersive, "BodySize") &&
            (double)Metric(compact, "CodeSize") < (double)Metric(immersive, "CodeSize") &&
            (double)Metric(immersive, "BodyLineHeight") > (double)Metric(immersive, "BodySize"),
            "density profiles use distinct reading and code metrics with comfortable line height");

        foreach (var (choice, expected) in new[]
        {
            ("Inter", "Inter"),
            ("AtkinsonHyperlegible", "Atkinson Hyperlegible"),
            ("IBMPlexSans", "IBM Plex Sans"),
            ("SourceSans3", "Source Sans 3")
        })
        {
            var family = (FontFamily)Metric(NewProfile(choice, "Comfortable"), "FontFamily");
            Check(FontManager.Current.TryGetGlyphTypeface(new Typeface(family), out var face) &&
                face.FamilyName == expected, $"bundled {expected} resolves in the actual player font manager");
        }
    }

    public static void RunSettings(Window window, Func<object> readPreferences)
    {
        var fields = BindingFlags.Instance | BindingFlags.NonPublic;
        var session = (PresentationSession)window.GetType().GetField("_session", fields)!.GetValue(window)!;
        var position = (session.SlideIndex, session.StepIndex);
        var slideTitle = (TextBlock)window.GetType().GetField("_slideTitle", fields)!.GetValue(window)!;
        var lesson = (ContentControl)window.GetType().GetField("_lesson", fields)!.GetValue(window)!;
        var button = window.GetVisualDescendants().OfType<Button>()
            .Single(control => AutomationProperties.GetName(control) == "Settings");
        var flyout = (Flyout)button.Flyout!;
        flyout.ShowAt(button);
        Pump();

        var content = (Control)flyout.Content!;
        var theme = content.GetVisualDescendants().OfType<ComboBox>()
            .Single(control => AutomationProperties.GetName(control) == "Theme");
        var ambient = content.GetVisualDescendants().OfType<ToggleSwitch>()
            .Single(control => AutomationProperties.GetName(control) == "Ambient motion");
        var workspaceAmbient = content.GetVisualDescendants().OfType<ToggleSwitch>()
            .Single(control => AutomationProperties.GetName(control) == "Workspace ambience");
        var font = content.GetVisualDescendants().OfType<ComboBox>()
            .Single(control => AutomationProperties.GetName(control) == "Reading font");
        var density = content.GetVisualDescendants().OfType<ComboBox>()
            .Single(control => AutomationProperties.GetName(control) == "Content density");
        var guided = content.GetVisualDescendants().OfType<ToggleSwitch>()
            .Single(control => AutomationProperties.GetName(control) == "Guided Focus");
        var preview = content.GetVisualDescendants().OfType<Border>()
            .Single(control => AutomationProperties.GetName(control) == "Reading preview");
        var previewText = (TextBlock)preview.Child!;
        int originalFont = font.SelectedIndex;
        int originalDensity = density.SelectedIndex;
        int originalTheme = theme.SelectedIndex;
        bool? originalAmbient = ambient.IsChecked;
        bool? originalWorkspaceAmbient = workspaceAmbient.IsChecked;
        bool? originalGuided = guided.IsChecked;
        try
        {
            var priorView = lesson.Content;
            var priorEditor = lesson.GetVisualDescendants().OfType<TextEditor>().Single();
            theme.SelectedIndex = 1;
            Pump();
            Check(ReferenceEquals(priorView, lesson.Content) && ReferenceEquals(priorEditor,
                lesson.GetVisualDescendants().OfType<TextEditor>().Single()) &&
                window.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Light &&
                (session.SlideIndex, session.StepIndex) == position,
                "Ivory switches live without replacing source, lesson or position");
            var savedTheme = readPreferences();
            Check(savedTheme.GetType().GetProperty("Theme")!.GetValue(savedTheme)!.ToString() == "Light",
                "theme selection survives a fresh preference load");
            ambient.IsChecked = true;
            ambient.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var savedMotion = readPreferences();
            Check((bool)savedMotion.GetType().GetProperty("AmbientEnabled")!.GetValue(savedMotion)! &&
                !(bool)savedMotion.GetType().GetProperty("Enabled")!.GetValue(savedMotion)!,
                "ambient can be enabled independently of semantic motion");
            ambient.IsChecked = false;
            ambient.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            workspaceAmbient.IsChecked = true;
            workspaceAmbient.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var savedWorkspace = readPreferences();
            Check((bool)savedWorkspace.GetType().GetProperty("WorkspaceAmbientEnabled")!.GetValue(savedWorkspace)! &&
                !(bool)savedWorkspace.GetType().GetProperty("AmbientEnabled")!.GetValue(savedWorkspace)!,
                "workspace motion persists independently of diagram ambience");
            font.SelectedIndex = 1; // Atkinson Hyperlegible
            density.SelectedIndex = 2; // Immersive
            Pump();
            var editor = lesson.GetVisualDescendants().OfType<TextEditor>().Single();
            Check(previewText.FontFamily.Name == "Atkinson Hyperlegible" && previewText.FontSize == 20 &&
                slideTitle.FontFamily.Name == previewText.FontFamily.Name &&
                editor.FontFamily.Name == "JetBrains Mono" && editor.FontSize == 17,
                "live reading choices update the preview and lesson without replacing its code face");

            guided.IsChecked = true;
            guided.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Pump();
            var persisted = readPreferences();
            var reading = persisted.GetType().GetProperty("Reading")!.GetValue(persisted)!;
            Check(reading.GetType().GetProperty("Font")!.GetValue(reading)!.ToString() == "AtkinsonHyperlegible" &&
                reading.GetType().GetProperty("Density")!.GetValue(reading)!.ToString() == "Immersive" &&
                (bool)persisted.GetType().GetProperty("GuidedFocus")!.GetValue(persisted)! &&
                ReferenceEquals(session, window.GetType().GetField("_session", fields)!.GetValue(window)) &&
                (session.SlideIndex, session.StepIndex) == position,
                "live settings preserve the navigation state and persist the selected presentation preferences");
        }
        finally
        {
            theme.SelectedIndex = originalTheme;
            ambient.IsChecked = originalAmbient;
            ambient.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            workspaceAmbient.IsChecked = originalWorkspaceAmbient;
            workspaceAmbient.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            font.SelectedIndex = originalFont;
            density.SelectedIndex = originalDensity;
            guided.IsChecked = originalGuided;
            guided.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            flyout.Hide();
            Pump();
        }

        static void Pump()
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
        }
    }

    private static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
        Console.WriteLine($"PASS {description}");
    }
}
