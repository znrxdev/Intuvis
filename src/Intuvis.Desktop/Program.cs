using Avalonia;

namespace Intuvis.Desktop;

internal static class Program
{
    // Capture the invocation directory before the desktop lifetime starts.
    [STAThread]
    public static int Main(string[] args)
    {
        var workingDirectory = Environment.CurrentDirectory;
        return BuildAvaloniaApp(StartupRequest.Parse(args, workingDirectory))
            .StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp(StartupRequest startup) =>
        AppBuilder.Configure(() => new App(startup)).UsePlatformDetect().LogToTrace();
}

