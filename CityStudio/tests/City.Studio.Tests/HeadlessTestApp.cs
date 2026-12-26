using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using City.Studio;

[assembly: AvaloniaTestApplication(typeof(City.Studio.Tests.HeadlessTestApp))]

namespace City.Studio.Tests;

public sealed class HeadlessTestApp
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
