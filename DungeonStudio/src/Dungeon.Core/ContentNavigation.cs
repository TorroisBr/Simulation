namespace Dungeon.Core;

/// <summary>Resolves authored references using exact persisted identities only.</summary>
public static class ContentNavigation
{
    /// <summary>Content diagnostics are advisory and never alter physical validation.</summary>
    public static IReadOnlyList<Diagnostic> Diagnostics(DungeonDocument document)
    {
        var result = new List<Diagnostic>();
        foreach (var item in document.AuthoredContents.Where(x => x.Reference != null))
        {
            var reference = item.Reference!;
            var description = Describe(document, reference);
            if (description.StartsWith("Unresolved mechanism", StringComparison.Ordinal))
                result.Add(new Diagnostic("content.mechanism-unresolved", item.Id, description));
            else if (description.StartsWith("Unresolved door", StringComparison.Ordinal))
                result.Add(new Diagnostic("content.door-unresolved", item.Id, description));
            else if (description.EndsWith("Destination context unavailable", StringComparison.Ordinal))
                result.Add(new Diagnostic("content.destination-unavailable", item.Id, description));
        }
        foreach (var mechanism in document.DoorMechanisms)
            if (!document.Doors.Any(x => x.Id == mechanism.DoorId))
                result.Add(new Diagnostic("content.door-unresolved", mechanism.Id, "Unresolved door · " + mechanism.DoorId));
        return result;
    }

    public static string Describe(DungeonDocument document, ContentReference reference)
    {
        string doorId;
        if (reference.Kind == ContentReferenceKind.Mechanism)
        {
            var mechanism = document.DoorMechanisms.FirstOrDefault(x => x.Id == reference.Id);
            if (mechanism == null) return "Unresolved mechanism · " + reference.Id;
            doorId = mechanism.DoorId;
        }
        else if (reference.Kind == ContentReferenceKind.Door) doorId = reference.Id;
        else return "Unknown reference type.";
        var door = document.Doors.FirstOrDefault(x => x.Id == doorId);
        if (door == null) return "Unresolved door · " + doorId;
        var corridor = document.Corridors.FirstOrDefault(x => x.Id == door.CorridorId);
        var connection = corridor == null ? null : document.Connections.FirstOrDefault(x => x.Id == corridor.ConnectionId);
        if (connection == null || (connection.FromRoomId != door.RoomId && connection.ToRoomId != door.RoomId))
            return "Door · " + door.Id + " · Destination context unavailable";
        var destinationId = connection.FromRoomId == door.RoomId ? connection.ToRoomId : connection.FromRoomId;
        var destination = document.Rooms.FirstOrDefault(x => x.Id == destinationId);
        return destination == null ? "Door · " + door.Id + " · Destination context unavailable"
            : "Door · " + door.Id + " · Passage · " + connection.Id + " · Room · " + destination.DisplayLabel;
    }
}
