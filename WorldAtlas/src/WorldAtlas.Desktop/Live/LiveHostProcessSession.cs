using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace WorldAtlas.Desktop.Live;

internal interface ILiveHostSessionFactory
{
    ILiveHostSession StartSession(LiveObservationProfile profile);
}

internal interface ILiveHostSession : IAsyncDisposable
{
    bool HasExited { get; }
    Task<LiveHostReply> StartAsync(CancellationToken cancellationToken = default);
    Task<LiveHostReply> AdvanceAsync(string runId, long absoluteDay, long completedSequence,
        CancellationToken cancellationToken = default);
    Task<LiveHostReply> StopAsync(string runId, long absoluteDay, long completedSequence,
        CancellationToken cancellationToken = default);
}

internal sealed class PinnedLiveHostSessionFactory : ILiveHostSessionFactory
{
    internal const string ExpectedExecutableSha256 = "dcf98d341bba3a29d87be6181b7d8381dddb312303c3ba0c214f43b929eef9cd";
    private readonly string _applicationBaseDirectory;

    internal PinnedLiveHostSessionFactory(string? applicationBaseDirectory = null) =>
        _applicationBaseDirectory = applicationBaseDirectory ?? AppContext.BaseDirectory;

    public ILiveHostSession StartSession(LiveObservationProfile profile)
    {
        var arguments = LiveObservationProfileContract.HostArguments(profile);
        if (!OperatingSystem.IsWindows() || !Environment.Is64BitOperatingSystem)
        {
            throw new PlatformNotSupportedException("The pinned live Lab host is qualified for Windows x64 only.");
        }

        var executable = Path.GetFullPath(Path.Combine(_applicationBaseDirectory, "LabHost", "Simulation.Lab.GenesisNet10.exe"));
        if (!File.Exists(executable))
        {
            throw new FileNotFoundException("The pinned live Lab host package is not present beside World Atlas.", executable);
        }

        using (var stream = File.OpenRead(executable))
        {
            var digest = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
            if (!StringComparer.Ordinal.Equals(digest, ExpectedExecutableSha256))
            {
                throw new InvalidDataException("The packaged live Lab host identity does not match the reviewed Windows x64 build.");
            }
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = executable,
            WorkingDirectory = Path.GetDirectoryName(executable)!,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = new UTF8Encoding(false, true),
            StandardErrorEncoding = new UTF8Encoding(false, true)
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }
        return LiveHostProcessSession.Start(startInfo);
    }
}

internal sealed class LiveHostProcessSession : ILiveHostSession
{
    private const int MaximumDiagnosticCharacters = 64 * 1024;
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(5);
    private readonly Process _process;
    private readonly SemaphoreSlim _requestGate = new(1, 1);
    private readonly object _diagnosticLock = new();
    private readonly StringBuilder _diagnostics = new();
    private readonly Task _stderrDrain;
    private long _nextRequestId = 1;
    private int _disposed;

    private LiveHostProcessSession(Process process)
    {
        _process = process;
        _stderrDrain = DrainStandardErrorAsync();
    }

    public bool HasExited
    {
        get
        {
            try { return _process.HasExited; }
            catch (InvalidOperationException) { return true; }
        }
    }

    internal int ProcessId => _process.Id;

    internal string DiagnosticTail
    {
        get { lock (_diagnosticLock) return _diagnostics.ToString(); }
    }

    public static LiveHostProcessSession Start(ProcessStartInfo startInfo)
    {
        ArgumentNullException.ThrowIfNull(startInfo);
        var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        try
        {
            if (!process.Start())
            {
                process.Dispose();
                throw new InvalidOperationException("The pinned live Lab host did not start.");
            }

            return new LiveHostProcessSession(process);
        }
        catch
        {
            process.Dispose();
            throw;
        }
    }

    public Task<LiveHostReply> StartAsync(CancellationToken cancellationToken = default) =>
        ExchangeAsync("start", null, null, null, RequestTimeout, cancellationToken);

    public Task<LiveHostReply> AdvanceAsync(string runId, long absoluteDay, long completedSequence,
        CancellationToken cancellationToken = default) =>
        ExchangeAsync("advance-one-day", runId, absoluteDay, completedSequence, RequestTimeout, cancellationToken);

    public async Task<LiveHostReply> StopAsync(string runId, long absoluteDay, long completedSequence,
        CancellationToken cancellationToken = default)
    {
        var reply = await ExchangeAsync("stop", runId, absoluteDay, completedSequence, StopTimeout,
            cancellationToken, waitForExit: true).ConfigureAwait(false);
        if (reply.Status != "stopped" || _process.ExitCode != 0)
        {
            throw new InvalidDataException("The live Lab host did not acknowledge a successful stop.");
        }

        return reply;
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        if (!HasExited)
        {
            await AbortOwnedProcessAsync().ConfigureAwait(false);
        }

        try { await _stderrDrain.ConfigureAwait(false); }
        catch (Exception exception) when (exception is IOException or ObjectDisposedException) { }
        _requestGate.Dispose();
        _process.Dispose();
    }

    private async Task<LiveHostReply> ExchangeAsync(string operation, string? runId,
        long? absoluteDay, long? completedSequence, TimeSpan timeout,
        CancellationToken cancellationToken, bool waitForExit = false)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            throw new ObjectDisposedException(nameof(LiveHostProcessSession));
        }

        await _requestGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (HasExited)
            {
                throw new EndOfStreamException("The owned live Lab host exited before the next request.");
            }

            if (_nextRequestId <= 0)
            {
                throw new InvalidOperationException("The live-host request ID space is exhausted.");
            }

            var id = _nextRequestId;
            _nextRequestId = id == long.MaxValue ? 0 : id + 1;
            using var deadline = new CancellationTokenSource(timeout);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);
            try
            {
                await LiveHostProtocol.WriteRequestAsync(_process.StandardInput.BaseStream, id, operation,
                    runId, absoluteDay, completedSequence, linked.Token).ConfigureAwait(false);
                var reply = await LiveHostProtocol.ReadReplyAsync(_process.StandardOutput.BaseStream, id,
                    linked.Token).ConfigureAwait(false);
                if (waitForExit)
                {
                    await _process.WaitForExitAsync(linked.Token).ConfigureAwait(false);
                }
                else if (HasExited)
                {
                    throw new EndOfStreamException("The live Lab host exited after its reply.");
                }

                return reply;
            }
            catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
            {
                await AbortOwnedProcessAsync().ConfigureAwait(false);
                throw new TimeoutException($"The live Lab host did not complete {operation} within {timeout.TotalSeconds:0} seconds.", exception);
            }
            catch (Exception)
            {
                if (waitForExit || operation != "stop")
                {
                    await AbortOwnedProcessAsync().ConfigureAwait(false);
                }

                throw;
            }
        }
        finally
        {
            _requestGate.Release();
        }
    }

    private async Task DrainStandardErrorAsync()
    {
        var buffer = new byte[4096];
        while (true)
        {
            var read = await _process.StandardError.BaseStream.ReadAsync(buffer).ConfigureAwait(false);
            if (read == 0) return;

            var text = Encoding.UTF8.GetString(buffer, 0, read);
            lock (_diagnosticLock)
            {
                var remaining = MaximumDiagnosticCharacters - _diagnostics.Length;
                if (remaining > 0)
                {
                    _diagnostics.Append(text.Length <= remaining ? text : text[..remaining]);
                }
            }
        }
    }

    private Task AbortOwnedProcessAsync()
        => StopOwnedProcessAsync(_process);

    private static async Task StopOwnedProcessAsync(Process process)
    {
        ArgumentNullException.ThrowIfNull(process);
        try
        {
            if (process.HasExited)
            {
                return;
            }

            try { process.StandardInput.Close(); }
            catch (IOException) { }
            catch (InvalidOperationException) { }

            var exitTask = process.WaitForExitAsync();
            if (await WaitForExitWithinAsync(exitTask, StopTimeout).ConfigureAwait(false))
            {
                return;
            }

            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await WaitForExitWithinAsync(exitTask, StopTimeout).ConfigureAwait(false);
            }
        }
        catch (InvalidOperationException) { }
        catch (System.ComponentModel.Win32Exception) { }
    }

    private static async Task<bool> WaitForExitWithinAsync(Task exitTask, TimeSpan timeout)
    {
        try
        {
            await exitTask.WaitAsync(timeout).ConfigureAwait(false);
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
    }
}
