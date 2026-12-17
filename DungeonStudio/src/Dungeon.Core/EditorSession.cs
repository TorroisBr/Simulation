namespace Dungeon.Core;

public abstract class EditorCommand { }

/// <summary>Creates a validated command result without changing an editor session.</summary>
public static class EditorCommandPreview
{
    public static OperationResult<DungeonDocument> Apply(DungeonDocument document, EditorCommand command)
    {
        if (document == null) throw new ArgumentNullException(nameof(document));
        if (command == null) throw new ArgumentNullException(nameof(command));
        return EditorCommandApplier.Apply(document, command);
    }

    public static OperationResult<DungeonDocument> ApplyForAuthoring(DungeonDocument document, EditorCommand command)
    {
        if (document == null) throw new ArgumentNullException(nameof(document));
        if (command == null) throw new ArgumentNullException(nameof(command));
        return EditorCommandApplier.ApplyForAuthoring(document, command);
    }
}

public sealed class EditRoomLabelCommand : EditorCommand
{
    public string RoomId { get; }
    public string? LabelOverride { get; }
    public EditRoomLabelCommand(string roomId, string? labelOverride) { RoomId = roomId; LabelOverride = labelOverride; }
}

public sealed class SessionSnapshot
{
    public DungeonDocument? Document { get; }
    public long Revision { get; }
    public bool CanUndo { get; }
    public bool CanRedo { get; }
    public bool IsDirty { get; }
    public SessionSnapshot(DungeonDocument? document, long revision, bool canUndo, bool canRedo, bool isDirty)
    { Document = document; Revision = revision; CanUndo = canUndo; CanRedo = canRedo; IsDirty = isDirty; }
}

public sealed class EditorSession
{
    private readonly IDocumentCanonicalizer _canonicalizer;
    private readonly Stack<DungeonDocument> _undo = new();
    private readonly Stack<DungeonDocument> _redo = new();
    private readonly HashSet<string> _issuedIds = new(StringComparer.Ordinal);
    private DungeonDocument? _document;
    private byte[]? _savedCanonicalBytes;
    private long _revision;

    public EditorSession(IDocumentCanonicalizer canonicalizer) => _canonicalizer = canonicalizer;
    public SessionSnapshot Snapshot => new(_document, _revision, _undo.Count > 0, _redo.Count > 0, IsDirty());

    public OperationResult<SessionSnapshot> Close(long expectedRevision)
    {
        if (expectedRevision != _revision) return Stale();
        _document = null; _savedCanonicalBytes = null; _undo.Clear(); _redo.Clear(); _issuedIds.Clear(); _revision++;
        return OperationResult<SessionSnapshot>.Ok(Snapshot);
    }

    public OperationResult<SessionSnapshot> Replace(long expectedRevision, DungeonDocument document, bool asSaved)
    {
        if (expectedRevision != _revision) return Stale();
        var errors = DungeonValidator.Validate(document);
        if (errors.Count != 0) return OperationResult<SessionSnapshot>.Fail(errors);
        _document = document; _undo.Clear(); _redo.Clear(); _savedCanonicalBytes = asSaved ? _canonicalizer.WriteCanonical(document) : null;
        _issuedIds.Clear();
        RememberIds(document);
        _revision++;
        return OperationResult<SessionSnapshot>.Ok(Snapshot);
    }

    public OperationResult<SessionSnapshot> ReplacePreservingSave(long expectedRevision, DungeonDocument document)
    {
        if (expectedRevision != _revision) return Stale();
        var errors = DungeonValidator.Validate(document);
        if (errors.Count != 0) return OperationResult<SessionSnapshot>.Fail(errors);
        _document = document; _undo.Clear(); _redo.Clear(); _revision++;
        _issuedIds.Clear();
        RememberIds(document);
        return OperationResult<SessionSnapshot>.Ok(Snapshot);
    }

    public OperationResult<SessionSnapshot> ReplaceForAuthoring(long expectedRevision, DungeonDocument document, bool asSaved)
    {
        if (expectedRevision != _revision) return Stale();
        var errors = DungeonValidator.ValidateForAuthoring(document);
        if (errors.Count != 0) return OperationResult<SessionSnapshot>.Fail(errors);
        _document = document; _undo.Clear(); _redo.Clear();
        _savedCanonicalBytes = asSaved ? WriteForSession(document) : null;
        _issuedIds.Clear();
        RememberIds(document);
        _revision++;
        return OperationResult<SessionSnapshot>.Ok(Snapshot);
    }

    public OperationResult<SessionSnapshot> Apply(long expectedRevision, EditorCommand command)
    {
        if (expectedRevision != _revision) return Stale();
        if (_document == null) return OperationResult<SessionSnapshot>.Fail(new Diagnostic("session.empty", "", "Generate or open a dungeon before editing."));
        var allocatedIds = EditorCommandApplier.AllocatedIds(command);
        var reused = allocatedIds.FirstOrDefault(id => _issuedIds.Contains(id));
        if (reused != null)
            return OperationResult<SessionSnapshot>.Fail(new Diagnostic("id.reused", reused, "A previously issued entity identity cannot be reused."));
        var applied = EditorCommandApplier.Apply(_document, command);
        if (!applied.Success || applied.Value == null) return OperationResult<SessionSnapshot>.Fail(applied.Diagnostics);
        var candidate = applied.Value;
        var candidateBytes = WriteForSession(candidate);
        if (candidateBytes.Length > DocumentLimits.MaxProjectBytes)
            return OperationResult<SessionSnapshot>.Fail(new Diagnostic("project.size", "", "Project exceeds the 4 MiB limit."));
        if (candidateBytes.SequenceEqual(WriteForSession(_document)))
            return OperationResult<SessionSnapshot>.Ok(Snapshot);
        _undo.Push(_document); _redo.Clear(); _document = candidate; _revision++;
        foreach (var id in allocatedIds) _issuedIds.Add(id);
        return OperationResult<SessionSnapshot>.Ok(Snapshot);
    }

    public OperationResult<SessionSnapshot> ApplyForAuthoring(long expectedRevision, EditorCommand command)
    {
        if (expectedRevision != _revision) return Stale();
        if (_document == null) return OperationResult<SessionSnapshot>.Fail(new Diagnostic("session.empty", "", "Open a dungeon before editing a spline."));
        var applied = EditorCommandApplier.ApplyForAuthoring(_document, command);
        if (!applied.Success || applied.Value == null) return OperationResult<SessionSnapshot>.Fail(applied.Diagnostics);
        var candidate = applied.Value;
        var candidateBytes = WriteForSession(candidate);
        if (candidateBytes.Length > DocumentLimits.MaxProjectBytes)
            return OperationResult<SessionSnapshot>.Fail(new Diagnostic("project.size", "", "Project exceeds the 4 MiB limit."));
        if (candidateBytes.SequenceEqual(WriteForSession(_document)))
            return OperationResult<SessionSnapshot>.Ok(Snapshot);
        _undo.Push(_document); _redo.Clear(); _document = candidate; _revision++;
        return OperationResult<SessionSnapshot>.Ok(Snapshot);
    }

    public OperationResult<SessionSnapshot> ValidateAndPromoteDraft(long expectedRevision)
    {
        if (expectedRevision != _revision) return Stale();
        if (_document == null) return OperationResult<SessionSnapshot>.Fail(new Diagnostic("session.empty", "", "Open a dungeon before validating it."));
        var promoted = EditorCommandApplier.PromoteAuthoringDraft(_document);
        if (!promoted.Success || promoted.Value == null) return OperationResult<SessionSnapshot>.Fail(promoted.Diagnostics);
        if (WriteForSession(promoted.Value).SequenceEqual(WriteForSession(_document)))
            return OperationResult<SessionSnapshot>.Ok(Snapshot);
        _undo.Push(_document); _redo.Clear(); _document = promoted.Value; _revision++;
        return OperationResult<SessionSnapshot>.Ok(Snapshot);
    }

    public OperationResult<SessionSnapshot> Undo(long expectedRevision)
    {
        if (expectedRevision != _revision) return Stale();
        if (_undo.Count == 0 || _document == null) return OperationResult<SessionSnapshot>.Fail(new Diagnostic("undo.empty", "", "There is no edit to undo."));
        _redo.Push(_document); _document = _undo.Pop(); _revision++;
        return OperationResult<SessionSnapshot>.Ok(Snapshot);
    }

    public OperationResult<SessionSnapshot> Redo(long expectedRevision)
    {
        if (expectedRevision != _revision) return Stale();
        if (_redo.Count == 0 || _document == null) return OperationResult<SessionSnapshot>.Fail(new Diagnostic("redo.empty", "", "There is no edit to redo."));
        _undo.Push(_document); _document = _redo.Pop(); _revision++;
        return OperationResult<SessionSnapshot>.Ok(Snapshot);
    }

    public void MarkSaved(DungeonDocument writtenSnapshot)
    {
        _savedCanonicalBytes = WriteForSession(writtenSnapshot);
    }

    private bool IsDirty() => _document != null && (_savedCanonicalBytes == null
        || !WriteForSession(_document).SequenceEqual(_savedCanonicalBytes));

    private byte[] WriteForSession(DungeonDocument document) => _canonicalizer is IEditorDocumentCanonicalizer editorCanonicalizer
        ? editorCanonicalizer.WriteForEditor(document)
        : _canonicalizer.WriteCanonical(document);

    private void RememberIds(DungeonDocument document)
    {
        _issuedIds.Add(document.ProjectId);
        foreach (var floor in document.Floors) _issuedIds.Add(floor.Id);
        foreach (var room in document.Rooms) _issuedIds.Add(room.Id);
        foreach (var connection in document.Connections) _issuedIds.Add(connection.Id);
        foreach (var corridor in document.Corridors) _issuedIds.Add(corridor.Id);
        foreach (var door in document.Doors) _issuedIds.Add(door.Id);
        foreach (var item in document.AuthoredContents)
        {
            _issuedIds.Add(item.Id);
            if (item.Reference != null) _issuedIds.Add(item.Reference.Id);
        }
        foreach (var mechanism in document.DoorMechanisms)
        {
            _issuedIds.Add(mechanism.Id);
            _issuedIds.Add(mechanism.DoorId);
        }
    }

    private OperationResult<SessionSnapshot> Stale() => OperationResult<SessionSnapshot>.Fail(
        new Diagnostic("session.stale", "", "The command was based on an outdated session revision."));
}
