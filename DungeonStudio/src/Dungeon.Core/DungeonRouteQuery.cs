namespace Dungeon.Core;

public sealed record LogicalRoute(bool Found, IReadOnlyList<string> RoomIds, IReadOnlyList<string> ConnectionIds);

public static class DungeonRouteQuery
{
    public static LogicalRoute Find(DungeonDocument document, string floorId, string from, string to)
    {
        var absent = new LogicalRoute(false, Array.Empty<string>(), Array.Empty<string>());
        if (!document.Floors.Any(f => f.Id == floorId)) return absent;
        if (document.Rooms.Select(r => r.Id).Distinct(StringComparer.Ordinal).Count() != document.Rooms.Count
            || document.Connections.Select(c => c.Id).Distinct(StringComparer.Ordinal).Count() != document.Connections.Count) return absent;

        var rooms = document.Rooms.Where(r => r.FloorId == floorId).Select(r => r.Id).ToHashSet(StringComparer.Ordinal);
        if (!rooms.Contains(from) || !rooms.Contains(to)) return absent;
        var adjacency = rooms.ToDictionary(id => id, _ => new List<(string Next, string Edge)>(), StringComparer.Ordinal);
        foreach (var edge in document.Connections.OrderBy(c => c.Id, StringComparer.Ordinal))
        {
            if (!rooms.Contains(edge.FromRoomId) || !rooms.Contains(edge.ToRoomId)) continue;


            adjacency[edge.FromRoomId].Add((edge.ToRoomId, edge.Id));
            adjacency[edge.ToRoomId].Add((edge.FromRoomId, edge.Id));
        }
        var previous = new Dictionary<string, (string Room, string Edge)>(StringComparer.Ordinal);
        var visited = new HashSet<string>(StringComparer.Ordinal) { from };
        var queue = new Queue<string>();
        queue.Enqueue(from);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (current == to)
            {
                var routeRooms = new List<string> { to };
                var edges = new List<string>();
                while (current != from)
                {
                    var step = previous[current];
                    edges.Add(step.Edge);
                    current = step.Room;
                    routeRooms.Add(current);
                }
                routeRooms.Reverse();
                edges.Reverse();
                return new LogicalRoute(true, routeRooms.AsReadOnly(), edges.AsReadOnly());
            }
            foreach (var (next, edge) in adjacency[current])
                if (visited.Add(next))
                {
                    previous[next] = (current, edge);
                    queue.Enqueue(next);
                }
        }
        return absent;
    }
}
