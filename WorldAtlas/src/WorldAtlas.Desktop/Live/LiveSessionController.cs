using System.ComponentModel;
using System.Runtime.CompilerServices;
using WorldAtlas.Observations.Comparison;
using WorldAtlas.Observations.Models;
using WorldAtlas.Observations.Parsing;

namespace WorldAtlas.Desktop.Live;

public enum LiveSessionState
{
    Idle,
    Starting,
    Paused,
    Running,
    Pausing,
    Stopping,
    Stopped,
    Faulted
}

public enum LivePace
{
    Slow,
    Normal,
    Fast
}

public sealed record LivePaceOption(string Label, LivePace Pace, TimeSpan Interval);

public sealed class LiveSessionController : INotifyPropertyChanged, IAsyncDisposable
{
    private static readonly LivePaceOption[] PaceOptionValues =
    [
        new("Slow · 2 s", LivePace.Slow, TimeSpan.FromMilliseconds(2000)),
        new("Normal · 1 s", LivePace.Normal, TimeSpan.FromMilliseconds(1000)),
        new("Fast · 250 ms", LivePace.Fast, TimeSpan.FromMilliseconds(250))
    ];

    private readonly ObservationFileReader _reader;
    private readonly ObservationComparer _comparer;
    private readonly ILiveHostSessionFactory _hostFactory;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay;
    private readonly SemaphoreSlim _operationGate = new(1, 1);
    private Func<ObservationDocument, bool, bool>? _observationAdmission;
    private ILiveHostSession? _session;
    private ObservationDocument? _currentObservation;
    private CancellationTokenSource? _scheduleCancellation;
    private Task? _runLoopTask;
    private TaskCompletionSource? _paceChanged;
    private LiveSessionState _state;
    private LivePaceOption _selectedPace = PaceOptionValues[1];
    private bool _operationInFlight;
    private string? _failureMessage;
    private LiveObservationProfile _requestedProfile = LiveObservationProfile.DailyMapAndStock;

    internal LiveSessionController(
        ObservationFileReader reader,
        ILiveHostSessionFactory? hostFactory = null,
        Func<TimeSpan, CancellationToken, Task>? delay = null,
        ObservationComparer? comparer = null)
    {
        _reader = reader ?? throw new ArgumentNullException(nameof(reader));
        _hostFactory = hostFactory ?? new PinnedLiveHostSessionFactory();
        _delay = delay ?? Task.Delay;
        _comparer = comparer ?? new ObservationComparer();
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action<ObservationDocument, ObservationDocument?>? ObservationCaptured;

    internal void SetObservationAdmission(Func<ObservationDocument, bool, bool> admission)
    {
        ArgumentNullException.ThrowIfNull(admission);
        if (_state != LiveSessionState.Idle || _operationInFlight || _session is not null)
        {
            throw new InvalidOperationException("Observation admission must be configured before the live session starts.");
        }

        _observationAdmission = admission;
    }

    public IReadOnlyList<LivePaceOption> PaceOptions => PaceOptionValues;

    public LivePaceOption SelectedPace
    {
        get => _selectedPace;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (!PaceOptionValues.Contains(value) || ReferenceEquals(_selectedPace, value)) return;
            _selectedPace = value;
            _paceChanged?.TrySetResult();
            OnPropertyChanged();
        }
    }

    public LiveSessionState State => _state;
    public string StateLabel => _state switch
    {
        LiveSessionState.Idle => "Offline · ready to start",
        LiveSessionState.Starting => "Starting Lab · waiting for Day 1",
        LiveSessionState.Paused => "Paused",
        LiveSessionState.Running => "Running",
        LiveSessionState.Pausing => "Pausing · current advance will settle",
        LiveSessionState.Stopping => "Stopping · waiting for Lab acknowledgement",
        LiveSessionState.Stopped => "Stopped",
        LiveSessionState.Faulted => _currentObservation is null
            ? "Faulted · no live observation was captured"
            : "Faulted · last validated observation is stale",
        _ => "Unavailable"
    };

    public string BoundaryLabel => _currentObservation is { } observation
        ? $"Day {observation.Boundary.AbsoluteDay} · sequence {observation.Boundary.CompletedSequence}"
        : "No live observation yet";

    public string StatusMessage => _failureMessage ?? StateLabel;
    public string? FailureDetail => _failureMessage;
    public bool HasFailure => _failureMessage is not null;
    public bool IsStale => _state == LiveSessionState.Faulted && _currentObservation is not null;
    public bool IsSessionActive => _state is LiveSessionState.Starting or LiveSessionState.Paused or
        LiveSessionState.Running or LiveSessionState.Pausing or LiveSessionState.Stopping;
    public bool CanStart => _state == LiveSessionState.Idle && !_operationInFlight;
    public bool CanSelectProfile => _state == LiveSessionState.Idle && !_operationInFlight;
    public bool CanStep => _state == LiveSessionState.Paused && !_operationInFlight;
    public bool CanPause => _state == LiveSessionState.Running;
    public bool CanResume => _state == LiveSessionState.Paused && !_operationInFlight;
    public bool CanStop => _state is LiveSessionState.Paused or LiveSessionState.Running or LiveSessionState.Pausing;
    public bool CanOpenWorldDocument => !IsSessionActive || _state == LiveSessionState.Paused;
    public bool HasLiveView => _currentObservation is not null;
    public ObservationDocument? CurrentObservation => _currentObservation;

    public async Task<bool> StartAsync(LiveObservationProfile profile = LiveObservationProfile.DailyMapAndStock)
    {
        if (!LiveObservationProfileContract.IsSupported(profile))
        {
            throw new ArgumentOutOfRangeException(nameof(profile));
        }

        if (_state != LiveSessionState.Idle || !await _operationGate.WaitAsync(0).ConfigureAwait(true)) return false;
        _requestedProfile = profile;
        SetState(LiveSessionState.Starting);
        SetOperationInFlight(true);
        try
        {
            _session = _hostFactory.StartSession(profile);
            var reply = await _session.StartAsync().ConfigureAwait(true);
            if (reply.Status != "captured")
            {
                throw new InvalidDataException($"The Lab start response was '{reply.Status}'.");
            }

            var observation = _reader.Read(reply.Body);
            if (observation.SourceKind != ObservationSourceKind.Core ||
                observation.Profile != LiveObservationProfileContract.ObservationProfileName(profile) || observation.ObservationIndex != 0 ||
                observation.Boundary.AbsoluteDay != 1 || observation.Boundary.CompletedSequence != 1 ||
                observation.PreviousDigest is not null)
            {
                throw new InvalidDataException("The Lab did not publish the required fresh Core Day 1 cut.");
            }

            EnsureObservationAdmitted(observation, isInitialObservation: true);
            _currentObservation = observation;
            OnPropertyChanged(nameof(CurrentObservation));
            ObservationCaptured?.Invoke(observation, null);
            OnPropertyChanged(nameof(BoundaryLabel));
            OnPropertyChanged(nameof(HasLiveView));
            SetState(LiveSessionState.Paused);
            return true;
        }
        catch (Exception exception) when (IsSessionFailure(exception))
        {
            await FaultAsync(exception).ConfigureAwait(true);
            return false;
        }
        finally
        {
            SetOperationInFlight(false);
            _operationGate.Release();
        }
    }

    public async Task<bool> StepAsync()
    {
        if (_state != LiveSessionState.Paused || !await _operationGate.WaitAsync(0).ConfigureAwait(true)) return false;
        SetOperationInFlight(true);
        try
        {
            return await AdvanceOneAsync().ConfigureAwait(true);
        }
        finally
        {
            SetOperationInFlight(false);
            _operationGate.Release();
        }
    }

    public bool Resume()
    {
        if (_state != LiveSessionState.Paused || _operationInFlight || _runLoopTask is not null) return false;
        _scheduleCancellation?.Dispose();
        _scheduleCancellation = new CancellationTokenSource();
        SetState(LiveSessionState.Running);
        _runLoopTask = RunLoopAsync(_scheduleCancellation.Token);
        return true;
    }

    public async Task<bool> PauseAsync()
    {
        if (_state == LiveSessionState.Running)
        {
            SetState(LiveSessionState.Pausing);
            _scheduleCancellation?.Cancel();
        }

        if (_state == LiveSessionState.Pausing && _runLoopTask is { } loop)
        {
            await loop.ConfigureAwait(true);
        }

        await _operationGate.WaitAsync().ConfigureAwait(true);
        _operationGate.Release();
        return _state == LiveSessionState.Paused || !IsSessionActive;
    }

    public async Task<bool> StopAsync()
    {
        if (_state is LiveSessionState.Idle or LiveSessionState.Stopped or LiveSessionState.Faulted)
        {
            return true;
        }

        if (!IsSessionActive || _state == LiveSessionState.Starting)
        {
            return false;
        }

        SetState(LiveSessionState.Stopping);
        _scheduleCancellation?.Cancel();
        if (_runLoopTask is { } loop)
        {
            await loop.ConfigureAwait(true);
        }

        await _operationGate.WaitAsync().ConfigureAwait(true);
        SetOperationInFlight(true);
        try
        {
            if (_session is null || _currentObservation is null)
            {
                throw new InvalidOperationException("There is no validated live boundary to stop.");
            }

            var current = _currentObservation;
            var reply = await _session.StopAsync(current.RunId, current.Boundary.AbsoluteDay,
                current.Boundary.CompletedSequence).ConfigureAwait(true);
            if (reply.Status != "stopped")
            {
                throw new InvalidDataException("The Lab did not acknowledge stop.");
            }

            await DisposeSessionAsync().ConfigureAwait(true);
            SetState(LiveSessionState.Stopped);
            return true;
        }
        catch (Exception exception) when (IsSessionFailure(exception))
        {
            await FaultAsync(exception).ConfigureAwait(true);
            return false;
        }
        finally
        {
            SetOperationInFlight(false);
            _operationGate.Release();
        }
    }

    public async Task<bool> EnsurePausedForNavigationAsync()
    {
        if (_state == LiveSessionState.Starting)
        {
            await _operationGate.WaitAsync().ConfigureAwait(true);
            _operationGate.Release();
        }

        if (_state == LiveSessionState.Running || _state == LiveSessionState.Pausing)
        {
            if (!await PauseAsync().ConfigureAwait(true)) return false;
        }

        if (_state == LiveSessionState.Paused)
        {
            await _operationGate.WaitAsync().ConfigureAwait(true);
            _operationGate.Release();
            return _state == LiveSessionState.Paused;
        }

        return !IsSessionActive;
    }

    public async ValueTask DisposeAsync()
    {
        _scheduleCancellation?.Cancel();
        if (_runLoopTask is { } loop)
        {
            try { await loop.ConfigureAwait(false); } catch (OperationCanceledException) { }
        }

        await _operationGate.WaitAsync().ConfigureAwait(false);
        try { await DisposeSessionAsync().ConfigureAwait(false); }
        finally { _operationGate.Release(); }
        _scheduleCancellation?.Dispose();
        _operationGate.Dispose();
    }

    private async Task RunLoopAsync(CancellationToken cancellationToken)
    {
        await Task.Yield();
        try
        {
            while (_state == LiveSessionState.Running)
            {
                if (!await AdvanceFromScheduleAsync(cancellationToken).ConfigureAwait(true)) break;
                if (_state != LiveSessionState.Running) break;
                while (_state == LiveSessionState.Running)
                {
                    var paceChanged = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                    _paceChanged = paceChanged;
                    using var delayCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    var delayTask = _delay(_selectedPace.Interval, delayCancellation.Token);
                    var completed = await Task.WhenAny(delayTask, paceChanged.Task).ConfigureAwait(true);
                    _paceChanged = null;
                    if (completed == paceChanged.Task)
                    {
                        delayCancellation.Cancel();
                        try { await delayTask.ConfigureAwait(true); }
                        catch (OperationCanceledException) when (delayCancellation.IsCancellationRequested) { }
                        continue;
                    }

                    await delayTask.ConfigureAwait(true);
                    break;
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Pause and stop cancel only the future scheduler delay.
        }
        catch (Exception exception) when (IsSessionFailure(exception))
        {
            await FaultAsync(exception).ConfigureAwait(true);
        }
        finally
        {
            if (_state == LiveSessionState.Pausing) SetState(LiveSessionState.Paused);
            _runLoopTask = null;
            _scheduleCancellation?.Dispose();
            _scheduleCancellation = null;
            OnPropertyChanged(nameof(CanResume));
            OnPropertyChanged(nameof(CanPause));
        }
    }

    private async Task<bool> AdvanceFromScheduleAsync(CancellationToken cancellationToken)
    {
        await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(true);
        SetOperationInFlight(true);
        try { return await AdvanceOneAsync().ConfigureAwait(true); }
        finally
        {
            SetOperationInFlight(false);
            _operationGate.Release();
        }
    }

    private async Task<bool> AdvanceOneAsync()
    {
        if (_session is null || _currentObservation is null)
        {
            await FaultAsync(new InvalidOperationException("The live session has no validated current cut.")).ConfigureAwait(true);
            return false;
        }

        try
        {
            var previous = _currentObservation;
            var reply = await _session.AdvanceAsync(previous.RunId, previous.Boundary.AbsoluteDay,
                previous.Boundary.CompletedSequence).ConfigureAwait(true);
            if (reply.Status != "captured")
            {
                throw new InvalidDataException($"The Lab advance response was '{reply.Status}'.");
            }

            var next = _reader.Read(reply.Body);
            if (!IsExactSuccessor(previous, next, _requestedProfile) || !_comparer.Compare(previous, next).IsComparable)
            {
                throw new InvalidDataException("The Lab cut is not the exact next comparable observation in this run.");
            }

            EnsureObservationAdmitted(next, isInitialObservation: false);
            _currentObservation = next;
            OnPropertyChanged(nameof(CurrentObservation));
            ObservationCaptured?.Invoke(next, previous);
            OnPropertyChanged(nameof(BoundaryLabel));
            OnPropertyChanged(nameof(HasLiveView));
            return true;
        }
        catch (Exception exception) when (IsSessionFailure(exception))
        {
            await FaultAsync(exception).ConfigureAwait(true);
            return false;
        }
    }

    private static bool IsExactSuccessor(ObservationDocument previous, ObservationDocument next,
        LiveObservationProfile expectedProfile) =>
        next.SourceKind == ObservationSourceKind.Core &&
        next.Profile == LiveObservationProfileContract.ObservationProfileName(expectedProfile) &&
        StringComparer.Ordinal.Equals(next.WorldId, previous.WorldId) &&
        StringComparer.Ordinal.Equals(next.RunId, previous.RunId) &&
        previous.ObservationIndex < long.MaxValue && next.ObservationIndex == previous.ObservationIndex + 1 &&
        previous.Boundary.AbsoluteDay < long.MaxValue && next.Boundary.AbsoluteDay == previous.Boundary.AbsoluteDay + 1 &&
        previous.Boundary.CompletedSequence < long.MaxValue && next.Boundary.CompletedSequence == previous.Boundary.CompletedSequence + 1 &&
        StringComparer.Ordinal.Equals(next.PreviousDigest, previous.RawDigest);

    private void EnsureObservationAdmitted(ObservationDocument observation, bool isInitialObservation)
    {
        if (_observationAdmission is not { } admission || admission(observation, isInitialObservation))
        {
            return;
        }

        throw new InvalidDataException(
            "The Lab observation conflicts with population evidence already admitted for this source/world/run cut.");
    }

    private async Task FaultAsync(Exception exception)
    {
        _failureMessage = _currentObservation is null
            ? $"Live run faulted before a valid observation was captured. {exception.Message}"
            : $"Live run faulted; the last validated observation is stale. {exception.Message}";
        await DisposeSessionAsync().ConfigureAwait(true);
        SetState(LiveSessionState.Faulted);
        OnPropertyChanged(nameof(FailureDetail));
        OnPropertyChanged(nameof(HasFailure));
        OnPropertyChanged(nameof(IsStale));
        OnPropertyChanged(nameof(HasLiveView));
    }

    private async Task DisposeSessionAsync()
    {
        var session = _session;
        _session = null;
        if (session is not null)
        {
            await session.DisposeAsync().ConfigureAwait(true);
        }
    }

    private void SetState(LiveSessionState state)
    {
        if (_state == state) return;
        _state = state;
        OnPropertyChanged(nameof(State));
        OnPropertyChanged(nameof(StateLabel));
        OnPropertyChanged(nameof(StatusMessage));
        OnPropertyChanged(nameof(IsStale));
        OnPropertyChanged(nameof(IsSessionActive));
        OnPropertyChanged(nameof(CanStart));
        OnPropertyChanged(nameof(CanSelectProfile));
        OnPropertyChanged(nameof(CanStep));
        OnPropertyChanged(nameof(CanPause));
        OnPropertyChanged(nameof(CanResume));
        OnPropertyChanged(nameof(CanStop));
        OnPropertyChanged(nameof(CanOpenWorldDocument));
    }

    private void SetOperationInFlight(bool value)
    {
        if (_operationInFlight == value) return;
        _operationInFlight = value;
        OnPropertyChanged(nameof(CanStart));
        OnPropertyChanged(nameof(CanSelectProfile));
        OnPropertyChanged(nameof(CanStep));
        OnPropertyChanged(nameof(CanResume));
    }

    private static bool IsSessionFailure(Exception exception) => exception is not
        (StackOverflowException or OutOfMemoryException or AccessViolationException);

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
