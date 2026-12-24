using Avalonia;
using Avalonia.Headless;

[assembly: Avalonia.Headless.AvaloniaTestApplication(typeof(Dungeon.Studio.Tests.TestAppBuilder))]

namespace Dungeon.Studio.Tests;

public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<TestApp>()
        .UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}

internal sealed class TestApp : Application
{
    public override void Initialize() => Dungeon.Studio.UiTheme.Apply(this);
}
