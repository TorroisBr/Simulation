using System.Diagnostics;
using WorldAtlas.Desktop.Live;

namespace WorldAtlas.Tests;

[TestFixture]
public sealed class LiveHostProcessShutdownTests
{
    [Test]
    public async Task DisposeClosesStdinAndAllowsChildToExitGracefully()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Ignore("The controlled child-process shutdown cases require Windows.");
        }

        var more = Path.Combine(Environment.SystemDirectory, "more.com");
        Assert.That(File.Exists(more), Is.True, "The Windows stdin consumer is required for this process test.");

        await using var session = StartChild(more);
        var pid = session.ProcessId;
        using var childMonitor = Process.GetProcessById(pid);

        var stopwatch = Stopwatch.StartNew();
        await session.DisposeAsync();
        stopwatch.Stop();

        Assert.That(stopwatch.Elapsed, Is.LessThan(TimeSpan.FromMilliseconds(4500)),
            "The stdin consumer should exit gracefully before the forced-termination deadline.");
        Assert.That(childMonitor.HasExited, Is.True);
        Assert.That(IsProcessAlive(pid), Is.False);
    }

    [Test]
    public async Task DisposeTerminatesOnlyAfterGracePeriodWhenChildIgnoresStdinEof()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Ignore("The controlled child-process shutdown cases require Windows.");
        }

        await using var session = ControlledChildProcess.StartIgnoringStdinEof();
        var pid = session.ProcessId;
        using var childMonitor = Process.GetProcessById(pid);
        Assert.That(childMonitor.WaitForExit(100), Is.False, "The child must still be alive before the shutdown request.");

        var stopwatch = Stopwatch.StartNew();
        await session.DisposeAsync();
        stopwatch.Stop();

        Assert.That(stopwatch.Elapsed, Is.GreaterThanOrEqualTo(TimeSpan.FromMilliseconds(4500)));
        Assert.That(childMonitor.HasExited, Is.True, "The process shutdown path must leave no running child.");
        Assert.That(IsProcessAlive(pid), Is.False);
    }

    private static LiveHostProcessSession StartChild(string executable, params string[] arguments)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = executable,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        var session = LiveHostProcessSession.Start(startInfo);
        Assert.That(session.HasExited, Is.False, "The controlled child must be running before disposal.");
        return session;
    }

    private static bool IsProcessAlive(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return !process.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
