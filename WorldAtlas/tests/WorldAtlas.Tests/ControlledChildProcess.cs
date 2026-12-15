using System.Diagnostics;
using WorldAtlas.Desktop.Live;

namespace WorldAtlas.Tests;

internal static class ControlledChildProcess
{
    // This child intentionally ignores redirected stdin and blocks without network or timer dependencies.
    private const string BlockUntilTerminated =
        "[System.Threading.Thread]::Sleep([System.Threading.Timeout]::Infinite)";

    public static LiveHostProcessSession StartIgnoringStdinEof()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("The controlled child-process fixture requires Windows.");
        }

        var powerShell = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
        if (!File.Exists(powerShell))
        {
            throw new InvalidOperationException("Windows PowerShell is required for the controlled child-process fixture.");
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = powerShell,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        startInfo.ArgumentList.Add("-NoLogo");
        startInfo.ArgumentList.Add("-NoProfile");
        startInfo.ArgumentList.Add("-NonInteractive");
        startInfo.ArgumentList.Add("-Command");
        startInfo.ArgumentList.Add(BlockUntilTerminated);

        return LiveHostProcessSession.Start(startInfo);
    }
}
