using System.Reflection;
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

        var source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "enumerators.json"));
        var clipboard = window.Clipboard!;
        clipboard.SetTextAsync(source).GetAwaiter().GetResult();
        Click(FindButton("Paste JSON"));
        WaitFor(() => Field<PresentationSession?>(window, "_session") is not null && !Importing());
        Check(Position() == (0, 0), "Paste JSON selects the initial slide and step");
        Click(Next());
        Pump();
        var editor = Lesson().GetVisualDescendants().OfType<TextEditor>().Single();
        editor.TextArea.Focus();
        editor.Select(0, 3);
        window.KeyPress(Key.C, RawInputModifiers.Control, PhysicalKey.C, "c");
        Pump();
        Check(clipboard.TryGetTextAsync().GetAwaiter().GetResult() == "var", "Ctrl+C copies selected read-only code");
        while (Session().Current.Slide.Id != "trace" && Next().IsEnabled) Click(Next());
        Pump();
        Check(Session().Current.Slide.Id == "trace" && Field<bool?>(Split(), "_stacked") is false, "trace uses a wide split");

        var beforeMotion = Diagram();
        Click(Next());
        var moving = Diagram();
        var rectangles = Field<Dictionary<string, Rect>>(moving, "_rectangles");
        var target = Session().Current.GetNodeBounds("collection", "cursor");
        Check(!ReferenceEquals(beforeMotion, moving) && rectangles["cursor"].X != target.X, "logical state advances ahead of rendered motion");
        Click(Next());
        FindButton("Previous").Focus();
        window.KeyPress(Key.Left, RawInputModifiers.None, PhysicalKey.ArrowLeft, null);
        Pump();
        Check(Field<bool>(moving, "_disposed") && Session().Current.GetNodeBounds("collection", "cursor") == target,
            "rapid navigation disposes obsolete motion and reverses to the requested state");

        var session = Session();
        var lesson = Lesson();
        var position = Position();
        Click(FindButton("Enter immersive mode"));
        WaitFor(() => FindButton("Exit immersive mode").IsEffectivelyVisible);
        window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Pump();
        Check(ReferenceEquals(session, Session()) && ReferenceEquals(lesson, Lesson()) && Position() == position &&
            FindButton("Enter immersive mode").IsEffectivelyVisible, "immersive entry and Escape preserve the view and selection");

        var settingsButton = FindButton("Settings");
        var flyout = (Flyout)settingsButton.Flyout!;
        flyout.ShowAt(settingsButton);
        var toggle = ((Panel)flyout.Content!).Children.OfType<ToggleSwitch>().Single();
        toggle.IsChecked = false;
        Click(toggle);
        flyout.Hide();
        var saved = readPreferences();
        Check(saved.GetType().GetProperty("Enabled")!.GetValue(saved) is false &&
            ReferenceEquals(lesson, Lesson()) && Position() == position, "settings persists motion off and preserves the view");
        Click(Next());
        var snapped = Field<Dictionary<string, Rect>>(Diagram(), "_rectangles")["cursor"];
        Check(snapped.X == Session().Current.GetNodeBounds("collection", "cursor").X, "motion off immediately renders the target");

        window.Width = 780;
        WaitFor(() => Field<bool?>(Split(), "_stacked") is true);
        Check(Field<bool?>(Split(), "_stacked") is true, "narrow resize stacks code and diagram");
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
        Check(Position() == (0, 0), "restart returns to the first state");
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
