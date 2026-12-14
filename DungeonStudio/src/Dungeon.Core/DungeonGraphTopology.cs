namespace Dungeon.Core;

/// <summary>Graph calculations that count each passage identity as a distinct edge.</summary>
public static class DungeonGraphTopology
{
    /// <summary>Returns the undirected cycle rank E - V + C, including parallel edges.</summary>
    public static int CycleRank(DungeonDocument document)
    {
        if (document == null) throw new ArgumentNullException(nameof(document));
        var parent = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var room in document.Rooms)
            if (!parent.TryAdd(room.Id, room.Id))
                throw new ArgumentException("Room IDs must be unique when calculating graph topology.", nameof(document));

        var components = parent.Count;
        string Find(string roomId)
        {
            var root = roomId;
            while (!string.Equals(parent[root], root, StringComparison.Ordinal)) root = parent[root];
            while (!string.Equals(parent[roomId], roomId, StringComparison.Ordinal))
            {
                var next = parent[roomId];
                parent[roomId] = root;
                roomId = next;
            }
            return root;
        }

        foreach (var connection in document.Connections)
        {
            if (!parent.ContainsKey(connection.FromRoomId) || !parent.ContainsKey(connection.ToRoomId))
                throw new ArgumentException("Every connection endpoint must identify a room when calculating graph topology.", nameof(document));
            var fromRoot = Find(connection.FromRoomId);
            var toRoot = Find(connection.ToRoomId);
            if (string.Equals(fromRoot, toRoot, StringComparison.Ordinal)) continue;
            parent[toRoot] = fromRoot;
            components--;
        }

        return checked(document.Connections.Count - parent.Count + components);
    }
}
