using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Automation;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AvaloniaEdit;
using Intuvis.Core;

internal static class AdaptiveLayoutChecks
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    public static void Run(Assembly desktop)
    {
        var visual = desktop.GetType("Intuvis.Desktop.Visual.ReadingProfile", true)!;
        var profile = visual.GetProperty("Default", Static)!.GetValue(null)!;
        var policy = desktop.GetType("Intuvis.Desktop.Rendering.AdaptiveLearningLayout", true)!;
        var forSlide = policy.GetMethod("ForSlide", Static)!;
        var prose = new TextElement("heading", TextRole.Body, "A declarative reading example.");
        var code = new CodeElement("source", CodeLanguage.Text,
            string.Join("\n", Enumerable.Range(1, 80).Select(line => $"Example line {line}")),
            [new(new LineRange(1, 1), AnnotationCategory.Note, "An earlier observation.", null),
             new(new LineRange(80, 80), AnnotationCategory.Note, "A later observation.", null)]);
        var before = new CodeEmphasis(code.Id, new LineRange(1, 1));
        var after = new CodeEmphasis(code.Id, new LineRange(80, 80));
        var diagram = new DiagramElement("diagram", new Viewport(400, 200),
            [new("a", "First", new Bounds(10, 20, 100, 60)), new("b", "Second", new Bounds(210, 20, 100, 60))],
            [new("arrow", "a", "b", null)]);
        var readingSlide = new Slide("reading", "Read", [prose], new ElementLayout(prose.Id), []);
        var codeSlide = new Slide("code", "Source", [code], new ElementLayout(code.Id), []);
        var comparisonSlide = new Slide("compare", "Compare", [prose, new TextElement("other", TextRole.Body, "Contrast")],
            new SplitLayout(new ElementLayout(prose.Id), new ElementLayout("other"), SplitRatio.Equal), []);
        var mixedSlide = new Slide("mixed", "Explore", [code, diagram],
            new SplitLayout(new ElementLayout(code.Id), new ElementLayout(diagram.Id), SplitRatio.Equal), []);

        object Metrics(Slide slide, bool immersive) => forSlide.Invoke(null, [slide, profile, immersive])!;
        string Focus(object metrics) => metrics.GetType().GetProperty("ContentFocus")!.GetValue(metrics)!.ToString()!;
        double MaxWidth(object metrics) => (double)metrics.GetType().GetProperty("MaxWidth")!.GetValue(metrics)!;
        var reading = Metrics(readingSlide, false);
        var mixed = Metrics(mixedSlide, false);
        Check(Focus(reading) == "Reading" && Focus(Metrics(codeSlide, false)) == "Code" &&
              Focus(Metrics(comparisonSlide, false)) == "Comparison" && Focus(mixed) == "Mixed",
            "adaptive page metrics distinguish prose, code, comparison and mixed layouts");
        Check(MaxWidth(reading) == MaxWidth(Metrics(readingSlide, true)) &&
              MaxWidth(Metrics(mixedSlide, true)) > MaxWidth(mixed),
            "immersive workspace grows media capacity while retaining reading measure");

        var codeType = desktop.GetType("Intuvis.Desktop.Rendering.CodeView", true)!;
        using var sourceView = (IDisposable)Activator.CreateInstance(codeType, Instance, null,
            [code, new[] { after }, new[] { before }, profile, true], null)!;
        var source = (Control)sourceView;
        var editor = Field<TextEditor>(source, "_editor");
        var notes = Field<Border>(source, "_notes");
        source.Measure(new Size(1120, double.PositiveInfinity));
        Check(Field<bool>(source, "_lateralAnnotations") && Grid.GetColumn(notes) == 1 && Grid.GetRow(notes) == 0,
            "wide code keeps annotations beside their own editor");
        source.Measure(new Size(450, double.PositiveInfinity));
        Check(!Field<bool>(source, "_lateralAnnotations") && Grid.GetColumn(notes) == 0 && Grid.GetRow(notes) == 1,
            "narrow code restores authored reading order below the editor");

        var cues = (System.Collections.IList)codeType.GetField("_annotationCues", Instance)!.GetValue(source)!;
        codeType.GetMethod("SetProgress", Instance)!.Invoke(source, [0d]);
        Color NoteSurface(int index) => ((SolidColorBrush)cues[index]!.GetType().GetProperty("Surface")!.GetValue(cues[index])!).Color;
        var previousFirst = NoteSurface(0);
        var previousLast = NoteSurface(1);
        codeType.GetMethod("SetProgress", Instance)!.Invoke(source, [1d]);
        Check(cues.Count == 2 && NoteSurface(0) == previousLast && NoteSurface(1) == previousFirst,
            "annotation emphasis settles at the same authored target as the source highlight");

        var window = new Window
        {
            Width = 1200, Height = 860,
            Content = new ScrollViewer { Content = source }
        };
        try
        {
            window.Show();
            var update = codeType.GetMethod("UpdateViewport", Instance)!;
            update.Invoke(source, [760d, true]);
            Pump();
            var largeHeight = editor.Height;
            Check(Field<double>(source, "_heightBudget") > 420 && editor.Height > 420,
                "tall immersive viewport shows more of a long code element");
            Check(editor.TextArea.TextView.ScrollOffset.Y > 0,
                "guided focus reveals an authored line beyond the initial code viewport");
            var jump = source.GetVisualDescendants().OfType<Button>().Single(button =>
                AutomationProperties.GetName(button) == "Go to annotation 1, Line 1");
            jump.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Pump();
            Check(editor.TextArea.TextView.ScrollOffset.Y < 1 && editor.Text == code.Source,
                "annotation heading reveals its authored source line without changing code");
            update.Invoke(source, [260d, false]);
            Pump();
            Check(editor.Height < largeHeight, "reducing available height reduces the code scroll budget");
        }
        finally
        {
            window.Close();
        }

        var viewportType = desktop.GetType("Intuvis.Desktop.Rendering.DiagramViewport", true)!;
        var viewport = (Control)Activator.CreateInstance(viewportType, Instance, null,
            [new Border { Width = 400, Height = 200 }, 400d, 200d, profile], null)!;
        viewportType.GetMethod("UpdateViewport", Instance)!.Invoke(viewport, [900d, true]);
        var viewbox = Field<Viewbox>(viewport, "_viewbox");
        viewport.Measure(new Size(800, double.PositiveInfinity));
        Check(viewbox.Width > 400 && viewbox.Height == viewbox.Width / 2,
            "wide immersive diagram scales the authored coordinates uniformly with a bounded enlargement");
        viewport.Measure(new Size(200, double.PositiveInfinity));
        Check(viewbox.Width >= 400 * 0.72 && viewbox.Height == viewbox.Width / 2,
            "narrow diagram retains its readable scale and coordinate ratio");

        var tallViewport = (Control)Activator.CreateInstance(viewportType, Instance, null,
            [new Border { Width = 600, Height = 500 }, 600d, 500d, profile], null)!;
        var updateTall = viewportType.GetMethod("UpdateViewport", Instance)!;
        var maximum = viewportType.GetProperty("MaximumWidth")!;
        updateTall.Invoke(tallViewport, [1000d, true]);
        double alone = (double)maximum.GetValue(tallViewport)!;
        viewportType.GetProperty("ExplanationReserve")!.SetValue(tallViewport, 400d);
        updateTall.Invoke(tallViewport, [1000d, true]);
        Check((double)maximum.GetValue(tallViewport)! < alone,
            "a tall diagram reserves available height for authored explanation in its stack");
    }

    private static T Field<T>(object owner, string field) =>
        (T)owner.GetType().GetField(field, Instance)!.GetValue(owner)!;

    private static void Pump()
    {
        for (int i = 0; i < 5; i++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
        }
    }

    private static void Check(bool passed, string description)
    {
        if (!passed) throw new InvalidOperationException(description);
        Console.WriteLine($"PASS {description}");
    }
}
