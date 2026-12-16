using City.Core;

namespace City.ProjectFiles;

/// <summary>The exact authored revision captured for a save in an open document session.</summary>
public sealed class CitySaveRevision
{
    public CitySaveRevision(Guid sessionId, AuthoringSnapshot snapshot)
    {
        if (sessionId == Guid.Empty) throw new ArgumentException("A document session is required.", nameof(sessionId));
        ArgumentNullException.ThrowIfNull(snapshot);
        SessionId = sessionId;
        Snapshot = snapshot;
    }

    public Guid SessionId { get; }
    public AuthoringSnapshot Snapshot { get; }

    // A newer active snapshot in the same session does not change what this save commits.
    public bool IsCurrentSession(Guid sessionId, AuthoringSnapshot active) =>
        sessionId == SessionId && ReferenceEquals(Snapshot.BaseSnapshot, active.BaseSnapshot);

    public bool IsPersistedRevision(AuthoringSnapshot active) => ReferenceEquals(Snapshot, active);
}
