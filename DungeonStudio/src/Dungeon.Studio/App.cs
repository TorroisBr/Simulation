using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace Dungeon.Studio;

internal sealed class App : Application
{
    public static string[] LaunchArguments { get; set; } = Array.Empty<string>();

    public override void Initialize()
    {
        UiTheme.Apply(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow(LaunchArguments);
        base.OnFrameworkInitializationCompleted();
    }
}
