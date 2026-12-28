using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml.Styling;
using Intuvis.Desktop.Views;
using Intuvis.Desktop.Visual;

namespace Intuvis.Desktop;

internal sealed class App(StartupRequest startup) : Application
{
    public override void Initialize()
    {
        PlayerTheme.Apply(this);
        Styles.Add(new StyleInclude(new Uri("avares://Intuvis/"))
        {
            Source = new Uri("avares://AvaloniaEdit/Themes/Fluent/AvaloniaEdit.xaml")
        });
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new PlayerWindow(startup);
        base.OnFrameworkInitializationCompleted();
    }
}

