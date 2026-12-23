using City.Core;
using City.ProjectFiles;

namespace City.Studio;

/// <summary>Identifies one publication of an authored snapshot in this session.</summary>
public sealed class CityAuthoringPublication
{
    internal CityAuthoringPublication(AuthoringSnapshot snapshot) => Snapshot = snapshot;
    public AuthoringSnapshot Snapshot { get; }
}

public sealed partial class CitySession
{
    private CityCompanionStore? _store;
    private AuthoringSnapshot? _authoring;
    private AuthoringSnapshot? _clean;
    private readonly Stack<AuthoringSnapshot> _undo = new();
    private readonly Stack<AuthoringSnapshot> _redo = new();

    public AuthoringSnapshot? Authoring => _authoring;
    public CityAuthoringPublication? AuthoringPublication { get; private set; }
    public bool HasAuthoringFile => _store is not null;
    public bool IsDirty => !ReferenceEquals(_authoring, _clean);
    public bool RecoveryRequired => _store?.RecoveryRequired == true;
    public CityDiagnostic? CompanionError => _store?.CompanionError;

    private void ResetAuthoring()
    {
        _store?.Dispose();
        _store = null;
        _authoring = _clean = null;
        AuthoringPublication = null;
        _undo.Clear();
        _redo.Clear();
    }

    internal void PublishImage(CitySnapshot expected, string path, byte[] png)
    {
        if (_store is null || !ReferenceEquals(Current, expected))
            throw new IOException("Open a saved City before exporting.");
        _store.PublishImage(path, png, () => ReferenceEquals(Current, expected));
    }

    public void Dispose() => ResetAuthoring();

    private void PublishAuthoring(AuthoringSnapshot snapshot)
    {
        _authoring = snapshot;
        AuthoringPublication = new CityAuthoringPublication(snapshot);
    }

    private CityActionResult OpenPair(string path)
    {
        CityCompanionStore candidate;
        try { candidate = new CityCompanionStore(path); }
        catch (CityBaseValidationException error)
        {
            return CityActionResult.Failure(error.Diagnostic);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or PlatformNotSupportedException)
        {
            return CityActionResult.Failure(new CityDiagnostic("city.open-failed", "/city", error.Message));
        }
        var empty = CityAuthoringCodec.TryCreateEmpty(candidate.Base, AuthoringDocumentId.FromGuid(Guid.NewGuid()));
        var authored = candidate.PersistedRevision ?? empty.Snapshot;
        var encoded = CityProjectCodec.TryEncode(candidate.Base);
        if (authored is null || !encoded.Succeeded)
        {
            candidate.Dispose();
            return CityActionResult.Failure(empty.Error ?? encoded.Error!);
        }
        ResetAuthoring();
        _store = candidate;
        _clean = authored;
        PublishAuthoring(authored);
        Publish(new CitySnapshot(candidate.Base, encoded.ResultSha256!));
        return CityActionResult.Success();
    }

    public CityActionResult Apply(CityAuthoringPublication expected, Func<CityDocument, AuthoringSnapshot, AuthoringResult> command)
    {
        if (Current is null || AuthoringPublication is null || !ReferenceEquals(AuthoringPublication, expected) || RecoveryRequired || CompanionError is not null)
            return CityActionResult.Failure(new CityDiagnostic("city.stale-action", "/", "The active authored snapshot is unavailable or changed."));
        var result = command(Current.Document, expected.Snapshot);
        if (!result.Succeeded) return CityActionResult.Failure(result.Error!);
        _undo.Push(expected.Snapshot);
        _redo.Clear();
        PublishAuthoring(result.Snapshot!);
        return CityActionResult.Success();
    }

    public void UndoAuthoring()
    {
        if (_authoring is null || !_undo.TryPop(out var previous)) return;
        _redo.Push(_authoring);
        PublishAuthoring(previous);
    }

    public void RedoAuthoring()
    {
        if (_authoring is null || !_redo.TryPop(out var next)) return;
        _undo.Push(_authoring);
        PublishAuthoring(next);
    }

    public CityCompanionSaveOutcome SaveAuthoring()
    {
        var store = _store;
        var snapshot = _authoring;
        if (store is null || snapshot is null) return CityCompanionSaveOutcome.Rejected;
        var result = store.Save(new CitySaveRevision(store.SessionId, snapshot));
        if (ReferenceEquals(store, _store) && result is CityCompanionSaveOutcome.Saved or CityCompanionSaveOutcome.CleanupPending)
            _clean = snapshot;
        return result;
    }

    public CityCompanionSaveOutcome RestoreAuthoring()
    {
        if (_store is null) return CityCompanionSaveOutcome.Rejected;
        var hadUnsavedEdits = IsDirty;
        var result = _store.RestoreInterruptedSave();
        if (result == CityCompanionSaveOutcome.Saved)
        {
            _clean = _store.PersistedRevision;
            if (!hadUnsavedEdits)
            {
                if (_clean is not null) PublishAuthoring(_clean);
                _undo.Clear();
                _redo.Clear();
            }
        }
        return result;
    }
}
