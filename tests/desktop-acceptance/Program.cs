using System.Reflection;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Input.Raw;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AvaloniaEdit;
using Intuvis.Core;

internal static class Program
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    [STAThread]
    private static void Main()
    {
        // Create the same app and window with headless input, isolated clipboard and settings.
        var desktop = Assembly.Load("Intuvis");
        var startupType = desktop.GetType("Intuvis.Desktop.StartupRequest", throwOnError: true)!;
        var startup = startupType.GetMethod("Parse", Static)!.Invoke(null, [Array.Empty<string>(), AppContext.BaseDirectory]);
        var app = (Application)Activator.CreateInstance(desktop.GetType("Intuvis.Desktop.App")!, Instance, null, [startup], null)!;
        AppBuilder.Configure(() => app).UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions
        {
            UseHeadlessDrawing = false
        }).SetupWithoutStarting();
        ReadingPreferenceChecks.Run(desktop);
        var preferences = desktop.GetType("Intuvis.Desktop.Motion.AnimationPreferences")!;
        var settingsPath = Path.Combine(Path.GetTempPath(), $"intuvis-check-{Guid.NewGuid():N}.json");
        object ReadPreferences() => preferences.GetMethod("Load", Static)!.Invoke(null, [settingsPath])!;
        var window = (Window)Activator.CreateInstance(desktop.GetType("Intuvis.Desktop.Views.PlayerWindow")!,
            Instance, null, [startup, ReadPreferences()], null)!;
        try
        {
            window.Show();
            CheckPlayer(window, ReadPreferences);
        }
        finally
        {
            window.Close();
            File.Delete(settingsPath);
        }
        AdaptiveLayoutChecks.Run(desktop);
    }

    private static void CheckPlayer(Window window, Func<object> readPreferences)
    {
        PresentationSession Session() => Field<PresentationSession>(window, "_session");
        Control Lesson() => (Control)Field<ContentControl>(window, "_lesson").Content!;
        Button FindButton(string label) => window.GetVisualDescendants().OfType<Button>()
            .First(button => button.IsEffectivelyVisible && AutomationProperties.GetName(button) == label);
        Button Next() => Field<Button>(window, "_next");
        (int Slide, int Step) Position() => (Session().SlideIndex, Session().StepIndex);
        bool HasError() => Field<Border>(window, "_importError").IsVisible;
        bool Importing() => Field<TextBlock>(window, "_busy").IsVisible;
        Control Split() => Lesson().GetVisualDescendants().OfType<Grid>()
            .Prepend(Lesson()).Single(control => control.GetType().Name == "ResponsiveSplitGrid");
        Control Diagram() => Field<List<IDisposable>>(Field<object>(window, "_view"), "_resources")
            .OfType<Control>().Single(control => control.GetType().Name == "DiagramView");
        var slides = Field<ListBox>(window, "_slides");
        var steps = Field<ListBox>(window, "_steps");
        var explorer = Field<Border>(window, "_explorerPane");

        var source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "enumerators.json"));
        var clipboard = window.Clipboard!;
        clipboard.SetTextAsync(source).GetAwaiter().GetResult();
        Click(FindButton("Paste JSON"));
        WaitFor(() => Field<PresentationSession?>(window, "_session") is not null && !Importing());
        Check(Position() == (0, 0), "Paste JSON selects the initial slide and step");
        Check(slides.ItemCount == 8 && slides.SelectedIndex == 0 && explorer.IsVisible &&
            AutomationProperties.GetName((Control)slides.Items[0]!) == "Slide 1. What does an enumerator do?",
            "import populates the explorer with numbered authored titles");
        Click(Next());
        Pump();
        var editor = Lesson().GetVisualDescendants().OfType<TextEditor>().Single();
        editor.TextArea.Focus();
        editor.Select(0, 3);
        window.KeyPress(Key.C, RawInputModifiers.Control, PhysicalKey.C, "c");
        Pump();
        Check(clipboard.TryGetTextAsync().GetAwaiter().GetResult() == "var", "Ctrl+C copies selected read-only code");
        Click(FindButton("Copy code"));
        Check(clipboard.TryGetTextAsync().GetAwaiter().GetResult() == editor.Text, "the panel copy action copies the complete source");
        slides.SelectedIndex = 3;
        Pump();
        Check(Position() == (3, 0) && steps.SelectedIndex == 0 && steps.ItemCount == 5,
            "direct slide selection starts at its first step");
        Check(Field<bool?>(Split(), "_stacked") is false, "trace uses a wide split");

        var ambience = Field<object>(window, "_ambientMotion");
        var workspace = Field<Control>(window, "_workspaceAmbient");
        var initialGrid = Lesson().GetVisualDescendants().Single(control => control.GetType().Name == "DiagramGridView");
        Check(Field<bool>(workspace, "_active") && Field<bool>(initialGrid, "_active"),
            "both compositor backgrounds start for an in-view diagram");
        window.WindowState = WindowState.Minimized;
        Pump();
        Check(!Field<bool>(ambience, "_workspaceVisible") && !Field<bool>(initialGrid, "_active"),
            "minimizing suspends both compositor backgrounds");
        window.WindowState = WindowState.Normal;
        Pump();
        Check(Field<bool>(workspace, "_active") && Field<bool>(initialGrid, "_active"),
            "restoring the window resumes the visible compositor backgrounds");

        var beforeMotion = Diagram();
        Click(Next());
        var moving = Diagram();
        var rectangles = Field<Dictionary<string, Rect>>(moving, "_rectangles");
        var target = Session().Current.GetNodeBounds("collection", "cursor");
        Check(!ReferenceEquals(beforeMotion, moving) && rectangles["cursor"].X != target.X, "logical state advances ahead of rendered motion");
        Check(!Field<bool>(initialGrid, "_active"), "navigation stops the replaced diagram's compositor background");
        CheckMovingConnector(moving, (DiagramElement)Session().Current.Slide.Elements.Single(e => e.Id == "collection"), rectangles);
        CheckRoutingFallbacks(moving.GetType().Assembly);
        Click(Next());
        FindButton("Previous").Focus();
        window.KeyPress(Key.Left, RawInputModifiers.None, PhysicalKey.ArrowLeft, null);
        Pump();
        Check(Field<bool>(moving, "_disposed") && Session().Current.GetNodeBounds("collection", "cursor") == target,
            "rapid navigation disposes obsolete motion and reverses to the requested state");
        Check(slides.SelectedIndex == 3 && steps.SelectedIndex == 1, "previous and continue synchronize the explorer and timeline");

        var obsolete = Field<object?>(Field<object>(window, "_view"), "_transition");
        steps.SelectedIndex = 4;
        var soughtView = Field<object>(window, "_view");
        Check(Position() == (3, 4) && Field<object?>(soughtView, "_transition") is null &&
            obsolete is not null && Field<bool>(obsolete, "_disposed"),
            "a non-adjacent timeline selection snaps and disposes the obsolete transition");
        Pump();
        ((ListBoxItem)slides.Items[3]!).Focus();
        window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
        Pump();
        Check(Position() == (3, 4) && ReferenceEquals(soughtView, Field<object>(window, "_view")),
            "activating the current slide keeps its selected step");
        ((ListBoxItem)steps.Items[4]!).Focus();
        window.KeyPress(Key.Left, RawInputModifiers.None, PhysicalKey.ArrowLeft, null);
        Pump();
        Check(Position() == (3, 3) && steps.SelectedIndex == 3,
            "the timeline supports native arrow-key selection");
        steps.SelectedIndex = 1;
        Pump();

        // Refocus is local to the selected session and must not move its step.
        steps.SelectedIndex = 2;
        Pump();
        var refocusSession = Session();
        var contextPosition = Position();
        var refocusButton = FindButton("Refocus");
        var refocus = (Flyout)refocusButton.Flyout!;
        refocus.ShowAt(refocusButton);
        Pump();
        var cues = ((Control)refocus.Content!).GetVisualDescendants().OfType<TextBlock>()
            .Select(block => block.Text).ToArray();
        Check(cues.Any(text => text?.Contains("Walk the collection") == true) &&
            cues.Any(text => text?.Contains("Step 3 of 5") == true) &&
            ReferenceEquals(refocusSession, Session()) && Position() == contextPosition,
            "Refocus shows authored context and preserves navigation");
        var replay = ((Control)refocus.Content!).GetVisualDescendants().OfType<Button>()
            .Single(button => AutomationProperties.GetName(button) == "Replay last transition");
        Check(replay.IsEnabled, "adjacent navigation makes transition replay available");
        var replayPriorView = Field<object>(window, "_view");
        Click(replay);
        Pump();
        Check(ReferenceEquals(refocusSession, Session()) && Position() == contextPosition &&
            !ReferenceEquals(replayPriorView, Field<object>(window, "_view")),
            "replaying the transition rebuilds the current view without changing the session");
        steps.SelectedIndex = 0;
        refocus.ShowAt(refocusButton);
        Pump();
        Check(!((Control)refocus.Content!).GetVisualDescendants().OfType<Button>()
            .Single(button => AutomationProperties.GetName(button) == "Replay last transition").IsEnabled,
            "non-adjacent selection has no transition to replay");
        refocus.Hide();
        steps.SelectedIndex = 1;
        Pump();

        var session = Session();
        var lesson = Lesson();
        var position = Position();
        Click(FindButton("Enter immersive mode"));
        WaitFor(() => FindButton("Exit immersive mode").IsEffectivelyVisible);
        Check(!explorer.IsVisible, "immersive mode hides the explorer");
        window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Pump();
        Check(ReferenceEquals(session, Session()) && ReferenceEquals(lesson, Lesson()) && Position() == position &&
            FindButton("Enter immersive mode").IsEffectivelyVisible, "immersive entry and Escape preserve the view and selection");
        Check(explorer.IsVisible && slides.SelectedIndex == 3, "leaving immersive restores the expanded explorer");
        Click(FindButton("Hide slide explorer"));
        Click(FindButton("Enter immersive mode"));
        Click(FindButton("Exit immersive mode"));
        Check(!explorer.IsVisible, "leaving immersive respects a collapsed explorer");
        Click(FindButton("Show slide explorer"));

        var settingsButton = FindButton("Settings");
        var flyout = (Flyout)settingsButton.Flyout!;
        flyout.ShowAt(settingsButton);
        var toggle = ((Control)flyout.Content!).GetVisualDescendants().OfType<ToggleSwitch>()
            .Single(button => AutomationProperties.GetName(button) == "Presentation animations");
        toggle.IsChecked = false;
        Click(toggle);
        flyout.Hide();
        var saved = readPreferences();
        Check(saved.GetType().GetProperty("Enabled")!.GetValue(saved) is false &&
            ReferenceEquals(lesson, Lesson()) && Position() == position, "settings persists motion off and preserves the view");
        refocus.ShowAt(refocusButton);
        Pump();
        Check(!((Control)refocus.Content!).GetVisualDescendants().OfType<Button>()
            .Single(button => AutomationProperties.GetName(button) == "Replay last transition").IsEnabled,
            "Refocus honors disabled animation");
        refocus.Hide();
        Click(Next());
        var snapped = Field<Dictionary<string, Rect>>(Diagram(), "_rectangles")["cursor"];
        Check(snapped.X == Session().Current.GetNodeBounds("collection", "cursor").X, "motion off immediately renders the target");
        ReadingPreferenceChecks.RunSettings(window, readPreferences);

        window.Width = 780;
        WaitFor(() => Field<bool?>(Split(), "_stacked") is true);
        Check(Field<bool?>(Split(), "_stacked") is true, "narrow resize stacks code and diagram");
        Check(!explorer.IsVisible, "narrow layout keeps the explorer out of the reading column");
        Click(FindButton("Show slide explorer"));
        Pump();
        Check(explorer.IsVisible && Field<Border>(window, "_explorerScrim").IsVisible, "narrow explorer opens as an overlay");
        window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Pump();
        Check(!explorer.IsVisible, "Escape dismisses the narrow explorer");
        position = Position();
        lesson = Lesson();
        clipboard.SetTextAsync("invalid JSON").GetAwaiter().GetResult();
        Click(FindButton("Paste JSON"));
        WaitFor(() => HasError() && !Importing());
        Check(ReferenceEquals(session, Session()) && ReferenceEquals(lesson, Lesson()) && Position() == position,
            "invalid clipboard input preserves the exact selected presentation view");
        while (Next().IsEnabled) Click(Next());
        Check(AutomationProperties.GetName(Next()) == "Complete", "the final step stops forward navigation");
        Click(FindButton("Restart presentation"));
        Check(Position() == (0, 0) && slides.SelectedIndex == 0 && steps.SelectedIndex == 0,
            "restart returns the player, explorer and timeline to the first state");

        window.Width = 1200;
        window.Height = 560;
        clipboard.SetTextAsync(LongPresentation(source)).GetAwaiter().GetResult();
        Click(FindButton("Paste JSON"));
        WaitFor(() => !Importing() && slides.ItemCount == 100);
        Check(Position() == (0, 0) && slides.SelectedIndex == 0 && steps.ItemCount == 1,
            "import replaces the explorer and resets both selections");
        slides.SelectedIndex = 99;
        Pump();
        WaitFor(() => slides.GetVisualDescendants().OfType<ScrollViewer>().Any(scroll => scroll.Offset.Y > 0));
        steps.SelectedIndex = 99;
        Pump();
        WaitFor(() => steps.GetVisualDescendants().OfType<ScrollViewer>().Any(scroll => scroll.Offset.X > 0));
        Check(Position() == (99, 99), "long decks bring the selected slide and timeline step into view");
        Click(FindButton("Close presentation"));
        Check(slides.ItemCount == 0 && steps.ItemCount == 0 && !explorer.IsVisible, "closing clears both navigation surfaces");
    }

    private static void CheckMovingConnector(Control view, DiagramElement diagram, Dictionary<string, Rect> rectangles)
    {
        var getRoute = view.GetType().GetMethod("GetRoute", Instance)!;
        var setProgress = view.GetType().GetMethod("SetProgress", Instance)!;
        var authored = diagram.Edges.Single(edge => edge.Id == "tracks");
        var edgeRoutes = (System.Collections.IDictionary)view.GetType().GetField("_edgeRoutes", Instance)!.GetValue(view)!;
        Check(edgeRoutes.Count == diagram.Edges.Length, "the renderer routes only the authored edges");

        var attached = true;
        foreach (double progress in new[] { 0d, 0.5, 1d })
        {
            setProgress.Invoke(view, [progress]);
            var ports = (Point[])getRoute.Invoke(view, [authored])!;
            var from = rectangles[authored.From];
            var to = rectangles[authored.To];
            attached &= ports.Length == 4 && ports[0] == new Point(from.Center.X, from.Bottom) &&
                ports[^1] == new Point(to.Center.X, to.Top) &&
                ports.Zip(ports.Skip(1)).All(leg => leg.First.X == leg.Second.X || leg.First.Y == leg.Second.Y);
        }
        Check(attached, "orthogonal connector stays attached at the start, during interpolation and at the target");
    }

    private static void CheckRoutingFallbacks(Assembly desktop)
    {
        var routing = desktop.GetType("Intuvis.Desktop.Rendering.DiagramRouting")!;
        var chooseAxis = routing.GetMethod("PreferredAxis", Static)!;
        var route = routing.GetMethod("Route", Static)!;
        var viewport = new Size(400, 300);
        Point[] GetRoute(Rect from, Rect to, double lane) =>
            (Point[])route.Invoke(null, [from, to, viewport, chooseAxis.Invoke(null, [from, to]), lane])!;

        var a = new Rect(30, 40, 80, 60);
        var b = new Rect(250, 40, 80, 60);
        var straight = GetRoute(a, b, 0);
        var forward = GetRoute(a, b, -10);
        var reverse = GetRoute(b, a, 10);
        Check(straight.SequenceEqual(new[] { new Point(a.Right, a.Center.Y), new Point(b.Left, b.Center.Y) }) &&
            forward[0].Y != reverse[^1].Y, "aligned edges stay straight and reciprocal edges use separate ports");

        var coincident = GetRoute(a, a, 0);
        Check(coincident.All(point => double.IsFinite(point.X) && double.IsFinite(point.Y)) &&
            coincident[0].X == a.Right && coincident[^1].X == a.Right && coincident[0] != coincident[^1],
            "coincident nodes still have a finite directed route with distinct ports");
    }

    private static string LongPresentation(string source)
    {
        var root = JsonNode.Parse(source)!;
        var slides = root["slides"]!.AsArray();
        var intro = slides[0]!.DeepClone();
        slides.Clear();
        for (int i = 0; i < 100; i++)
        {
            var slide = intro.DeepClone();
            slide["id"] = $"slide-{i}";
            slide["title"] = $"Lesson slide {i + 1}";
            slides.Add(slide);
        }

        var ids = intro["elements"]!.AsArray().Select(element => element!["id"]!.GetValue<string>()).ToArray();
        slides[99]!["steps"] = new JsonArray(Enumerable.Range(0, 100).Select(index => new JsonObject
        {
            ["id"] = $"step-{index}",
            ["visibleElementIds"] = new JsonArray(ids.Select(id => JsonValue.Create(id)).ToArray()),
            ["emphasis"] = new JsonArray()
        }).ToArray());
        return root.ToJsonString();
    }

    private static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, Instance)!.GetValue(owner)!;
    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static void Pump()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    private static void WaitFor(Func<bool> ready)
    {
        var deadline = Environment.TickCount64 + 5000;
        while (!ready())
        {
            if (Environment.TickCount64 >= deadline) throw new TimeoutException("The player did not reach the requested state.");
            Pump();
            Thread.Sleep(5);
        }
    }

    private static void Check(bool passed, string description)
    {
        if (!passed) throw new InvalidOperationException(description);
        Console.WriteLine($"PASS {description}");
    }
}
