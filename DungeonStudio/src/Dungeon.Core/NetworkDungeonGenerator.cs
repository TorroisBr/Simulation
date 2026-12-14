using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;

namespace Dungeon.Core;

public enum DungeonGenerationProfile
{
    // Preserve the existing v2 numeric values for callers that persist this enum.
    Branching = 0,
    Looped = 1,
    Comb = 2,
    Crypt = 3
}

/// <summary>
/// Deterministic rectangular network profiles for Slice 3. The v1 comb generator remains
/// unchanged; each profile has a distinct persisted generator identity.
/// </summary>
public static class NetworkDungeonGenerator
{
    public const int GeneratorVersion = 1;
    public const string BranchingGeneratorId = "studio.network.branching";
    public const string LoopedGeneratorId = "studio.network.looped";
    public const int GridWidth = 4;
    public const int GridHeight = 4;
    public const int CellSpacingCm = 1_800;
    public const int MaximumCenterJitterCm = 200;
    public const int CenterJitterStepCm = 50;
    public const int MinimumRooms = 12;
    public const int MaximumRooms = 16;
    private static readonly int[] HalfDimensionsCm = { 300, 400, 500 };
    private static readonly (int X, int Y)[] Directions = { (0, -1), (-1, 0), (1, 0), (0, 1) };

    public static string GeneratorId(DungeonGenerationProfile profile) => profile switch
    {
        DungeonGenerationProfile.Branching => BranchingGeneratorId,
        DungeonGenerationProfile.Looped => LoopedGeneratorId,
        _ => throw new ArgumentOutOfRangeException(nameof(profile))
    };

    public static bool TryGetProfile(string generatorId, int version, out DungeonGenerationProfile profile)
    {
        profile = default;
        if (version != GeneratorVersion) return false;
        if (string.Equals(generatorId, BranchingGeneratorId, StringComparison.Ordinal))
        {
            profile = DungeonGenerationProfile.Branching;
            return true;
        }
        if (string.Equals(generatorId, LoopedGeneratorId, StringComparison.Ordinal))
        {
            profile = DungeonGenerationProfile.Looped;
            return true;
        }
        return false;
    }

    public static OperationResult<DungeonDocument> Generate(long seed, EffectiveDungeonRules rules,
        DungeonGenerationProfile profile)
    {
        try
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            var generatorId = GeneratorId(profile);
            var lockDigest = DeterministicEncoding.ParseLowerHex(rules.PackLockFingerprint, 32);
            var rulesDigest = ComputeRulesDigest(rules);
            var requestDigest = DeterministicEncoding.Hash(
                DeterministicEncoding.Utf8("studio-network-request/v1"),
                DeterministicEncoding.Utf8(generatorId),
                DeterministicEncoding.Int32(GeneratorVersion),
                DeterministicEncoding.Utf8(rules.DungeonTypeId),
                DeterministicEncoding.Utf8(rules.RulesRevision),
                rulesDigest,
                lockDigest,
                DeterministicEncoding.Int64(seed));

            var cells = BuildCells(requestDigest);
            var treeEdges = BuildSpanningTree(cells, requestDigest);
            if (treeEdges.Count != cells.Count - 1)
                return Fail("generation.topology", "The deterministic room topology is not a spanning tree.");

            var edgeKeys = treeEdges.ToList();
            if (profile == DungeonGenerationProfile.Looped)
            {
                var treePairKeys = treeEdges.Select(edge => PairKey(edge.A, edge.B)).ToHashSet(StringComparer.Ordinal);
                var availableLoops = AdjacentPairs(cells)
                    .Where(pair => !treePairKeys.Contains(PairKey(CellKey(pair.A), CellKey(pair.B))))
                    .ToArray();
                if (availableLoops.Length == 0)
                    return Fail("generation.loop-unavailable", "The selected layout has no bounded physical loop candidate.");
                var loop = availableLoops[(int)Draw(requestDigest, "topology/loop-edge", checked((uint)availableLoops.Length))];
                edgeKeys.Add((CellKey(loop.A), CellKey(loop.B)));
            }

            var parents = treeEdges.SelectMany(edge => new[] { (edge.A, edge.B), (edge.B, edge.A) })
                .GroupBy(item => item.Item1, StringComparer.Ordinal)
                .ToDictionary(group => group.Key,
                    group => group.Select(item => item.Item2).OrderBy(value => value, StringComparer.Ordinal).ToArray(),
                    StringComparer.Ordinal);
            var rootKey = CellKey(ChooseRoot(requestDigest));
            var depthAndParents = TraverseTree(rootKey, parents);
            if (depthAndParents.Count != cells.Count)
                return Fail("generation.topology", "The deterministic room topology does not reach every room.");
            var exitKey = depthAndParents.OrderByDescending(item => item.Value.Depth)
                .ThenBy(item => item.Key, StringComparer.Ordinal).First().Key;

            var projectId = DeterministicEncoding.DeriveMemberId(requestDigest, "project", DeterministicEncoding.Utf8("root"));
            var floorId = DeterministicEncoding.DeriveMemberId(requestDigest, "floor", DeterministicEncoding.Utf8("floor/0000"));
            var roomsByKey = new Dictionary<string, RoomModel>(StringComparer.Ordinal);
            foreach (var cell in cells.OrderBy(CellKey, StringComparer.Ordinal))
            {
                var key = CellKey(cell);
                var role = key == rootKey ? RoomRole.Entrance : key == exitKey ? RoomRole.Exit : RoomRole.Room;
                var halfWidth = HalfDimensionsCm[Draw(requestDigest, "room/" + key + "/half-width", 3)];
                var halfHeight = HalfDimensionsCm[Draw(requestDigest, "room/" + key + "/half-height", 3)];
                var centerX = checked((cell.X * 2 - (GridWidth - 1)) * CellSpacingCm / 2
                    + CenterJitter(cell, requestDigest, "x"));
                var centerY = checked((cell.Y * 2 - (GridHeight - 1)) * CellSpacingCm / 2
                    + CenterJitter(cell, requestDigest, "y"));
                var parentKey = depthAndParents[key].ParentKey;
                var parentId = parentKey == null ? null : DeterministicEncoding.DeriveMemberId(requestDigest,
                    "room", DeterministicEncoding.Utf8(parentKey));
                var id = DeterministicEncoding.DeriveMemberId(requestDigest, "room", DeterministicEncoding.Utf8(key));
                var label = role switch
                {
                    RoomRole.Entrance => rules.EntranceLabel,
                    RoomRole.Exit => rules.ExitLabel,
                    _ => rules.RoomLabel
                };
                var definition = role switch
                {
                    RoomRole.Entrance => rules.EntranceDefinitionId,
                    RoomRole.Exit => rules.ExitDefinitionId,
                    _ => rules.RoomDefinitionId
                };
                var tags = role switch
                {
                    RoomRole.Entrance => rules.EntranceTags,
                    RoomRole.Exit => rules.ExitTags,
                    _ => rules.RoomTags
                };
                roomsByKey.Add(key, new RoomModel(id, floorId,
                    Rectangle(checked(centerX - halfWidth), checked(centerY - halfHeight),
                        checked(centerX + halfWidth), checked(centerY + halfHeight)), role, parentId,
                    definition, new RoomContent(label, tags), null));
            }

            var connections = new List<ConnectionModel>();
            var corridors = new List<CorridorModel>();
            var doors = new List<DoorModel>();
            foreach (var edge in edgeKeys.OrderBy(item => PairKey(item.A, item.B), StringComparer.Ordinal))
            {
                var edgeName = PairKey(edge.A, edge.B);
                var roomKeyA = string.CompareOrdinal(edge.A, edge.B) <= 0 ? edge.A : edge.B;
                var roomKeyB = roomKeyA == edge.A ? edge.B : edge.A;
                var roomA = roomsByKey[roomKeyA];
                var roomB = roomsByKey[roomKeyB];
                var connectionId = DeterministicEncoding.DeriveEdgeId(requestDigest, "connection", roomKeyA, roomKeyB);
                var corridorId = DeterministicEncoding.DeriveEdgeId(requestDigest, "corridor", roomKeyA, roomKeyB);
                var from = string.CompareOrdinal(roomA.Id, roomB.Id) <= 0 ? roomA.Id : roomB.Id;
                var to = from == roomA.Id ? roomB.Id : roomA.Id;
                var route = FindRoute(roomsByKey, roomA, roomB, requestDigest, edgeName,
                    connections, corridors, doors, projectId, floorId, seed, rules, profile);
                if (route == null)
                    return Fail("generation.route-unavailable", "No valid deterministic corridor route was found for " + edgeName + ".");

                connections.Add(new ConnectionModel(connectionId, from, to));
                var centerLine = roomA.Id == from ? route.CenterLine : route.CenterLine.Reverse().ToArray();
                corridors.Add(new CorridorModel(corridorId, connectionId, floorId, route.CorridorPolygon,
                    CorridorRoute.Automatic(centerLine.Skip(1).Take(centerLine.Count - 2))));
                doors.Add(new DoorModel(DeterministicEncoding.DeriveDoorId(requestDigest, roomKeyA, roomKeyB, roomKeyA),
                    roomA.Id, corridorId, floorId, route.RoomADoorA, route.RoomADoorB, rules.DoorDefinitionId));
                doors.Add(new DoorModel(DeterministicEncoding.DeriveDoorId(requestDigest, roomKeyA, roomKeyB, roomKeyB),
                    roomB.Id, corridorId, floorId, route.RoomBDoorA, route.RoomBDoorB, rules.DoorDefinitionId));
            }

            var orderedRooms = roomsByKey.Values.OrderBy(room => room.Id, StringComparer.Ordinal).ToArray();
            var schema = corridors.All(corridor => IsV1Rectangle(corridor.Polygon)) ? 1 : 2;
            var geometryProfile = schema == 1 ? "rectangular-single-floor/v1" : "simple-polygon-single-floor/v1";
            var document = new DungeonDocument(projectId,
                "Dungeon " + (profile == DungeonGenerationProfile.Branching ? "Branching" : "Looped") + " Seed "
                    + seed.ToString(CultureInfo.InvariantCulture),
                new GenerationOrigin(generatorId, GeneratorVersion, rules.RulesRevision, rules.DungeonTypeId, seed,
                    DeterministicEncoding.Hex(requestDigest), rules.PackLockFingerprint, string.Empty),
                rules.PackLock, rules.Appearance,
                new[] { new FloorModel(floorId, 0, "Ground") }, orderedRooms,
                roomsByKey[rootKey].Id, roomsByKey[exitKey].Id,
                connections.OrderBy(connection => connection.Id, StringComparer.Ordinal),
                corridors.OrderBy(corridor => corridor.Id, StringComparer.Ordinal),
                doors.OrderBy(door => door.Id, StringComparer.Ordinal), schemaVersion: schema,
                geometryProfile: geometryProfile, documentState: DungeonDocumentState.Validated);

            var diagnostics = DungeonValidator.Validate(document, allowDraftGenerationDigest: true);
            if (diagnostics.Count != 0) return OperationResult<DungeonDocument>.Fail(diagnostics);
            if (profile == DungeonGenerationProfile.Branching && !HasBranch(treeEdges))
                return Fail("generation.branch-unavailable", "The generated tree did not retain its required branch.");
            if (profile == DungeonGenerationProfile.Looped && connections.Count != roomsByKey.Count)
                return Fail("generation.loop-unavailable", "The generated loop profile did not produce exactly one cycle.");
            return OperationResult<DungeonDocument>.Ok(document);
        }
        catch (Exception ex) when (ex is ArgumentException or OverflowException or FormatException or InvalidOperationException)
        {
            return OperationResult<DungeonDocument>.Fail(new Diagnostic("generation.failed", "", ex.Message));
        }
    }

    private static byte[] ComputeRulesDigest(EffectiveDungeonRules rules) => DeterministicEncoding.Hash(
        DeterministicEncoding.Utf8("studio-network-rules/v1"),
        DeterministicEncoding.Utf8(rules.DungeonTypeId),
        DeterministicEncoding.Utf8(rules.RulesRevision),
        DeterministicEncoding.Int32(GridWidth), DeterministicEncoding.Int32(GridHeight),
        DeterministicEncoding.Int32(CellSpacingCm), DeterministicEncoding.Int32(MinimumRooms),
        DeterministicEncoding.Int32(MaximumRooms), DeterministicEncoding.Int32(DocumentLimits.MinimumPassageWidthCm),
        DeterministicEncoding.Int32(MaximumCenterJitterCm), DeterministicEncoding.Int32(CenterJitterStepCm),
        DeterministicEncoding.Int32(HalfDimensionsCm[0]), DeterministicEncoding.Int32(HalfDimensionsCm[1]),
        DeterministicEncoding.Int32(HalfDimensionsCm[2]));

    private static List<(int X, int Y)> BuildCells(byte[] digest)
    {
        var root = ChooseRoot(digest);
        var cells = new List<(int X, int Y)> { root };
        var neighbors = Neighbors(root).ToArray();
        var omittedNeighbor = neighbors[(int)Draw(digest, "layout/initial-gap", 4)];
        var rootNeighbors = neighbors
            .Where(cell => InGrid(cell) && cell != omittedNeighbor)
            .OrderBy(CellKey, StringComparer.Ordinal).ToArray();
        cells.AddRange(rootNeighbors);

        var targetCount = MinimumRooms + (int)Draw(digest, "layout/room-count", MaximumRooms - MinimumRooms + 1);
        while (cells.Count < targetCount)
        {
            var occupied = cells.ToHashSet();
            var frontier = cells.SelectMany(Neighbors).Where(InGrid).Where(cell => !occupied.Contains(cell))
                .Distinct().OrderBy(CellKey, StringComparer.Ordinal).ToArray();
            if (frontier.Length == 0) throw new InvalidOperationException("The bounded room grid was exhausted.");
            var cell = frontier[(int)Draw(digest, "layout/grow/" + cells.Count.ToString(CultureInfo.InvariantCulture), checked((uint)frontier.Length))];
            cells.Add(cell);
        }
        return cells;
    }

    private static (int X, int Y) ChooseRoot(byte[] digest)
    {
        var roots = new[] { (X: 1, Y: 1), (X: 2, Y: 1), (X: 1, Y: 2), (X: 2, Y: 2) };
        return roots[(int)Draw(digest, "layout/root", checked((uint)roots.Length))];
    }

    private static List<(string A, string B)> BuildSpanningTree(IReadOnlyList<(int X, int Y)> cells, byte[] digest)
    {
        var root = ChooseRoot(digest);
        var selected = new HashSet<(int X, int Y)> { root };
        var edges = new List<(string A, string B)>();
        var neighbors = Neighbors(root).ToArray();
        var omittedNeighbor = neighbors[(int)Draw(digest, "layout/initial-gap", 4)];
        var rootNeighbors = neighbors.Where(InGrid)
            .Where(cell => cell != omittedNeighbor)
            .OrderBy(CellKey, StringComparer.Ordinal).ToArray();
        foreach (var cell in rootNeighbors)
        {
            selected.Add(cell);
            edges.Add((CellKey(root), CellKey(cell)));
        }

        foreach (var cell in cells.Where(cell => !selected.Contains(cell)).ToArray())
        {
            var priorNeighbors = Neighbors(cell).Where(selected.Contains).OrderBy(CellKey, StringComparer.Ordinal).ToArray();
            if (priorNeighbors.Length == 0) throw new InvalidOperationException("A placed room has no previously connected parent.");
            var parent = priorNeighbors[(int)Draw(digest, "topology/parent/" + CellKey(cell), checked((uint)priorNeighbors.Length))];
            edges.Add((CellKey(parent), CellKey(cell)));
            selected.Add(cell);
        }
        return edges;
    }

    private static Dictionary<string, (int Depth, string? ParentKey)> TraverseTree(string root,
        IReadOnlyDictionary<string, string[]> adjacency)
    {
        var result = new Dictionary<string, (int Depth, string? ParentKey)>(StringComparer.Ordinal) { [root] = (0, null) };
        var queue = new Queue<string>();
        queue.Enqueue(root);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var next in adjacency[current])
            {
                if (result.ContainsKey(next)) continue;
                result.Add(next, (result[current].Depth + 1, current));
                queue.Enqueue(next);
            }
        }
        return result;
    }

    private static DirectPassageRoute? FindRoute(IReadOnlyDictionary<string, RoomModel> rooms,
        RoomModel roomA, RoomModel roomB, byte[] digest, string edgeName,
        IReadOnlyList<ConnectionModel> connections, IReadOnlyList<CorridorModel> corridors,
        IReadOnlyList<DoorModel> doors, string projectId, string floorId, long seed,
        EffectiveDungeonRules rules, DungeonGenerationProfile profile)
    {
        var direct = DirectPassageRouter.FindCandidates(roomA, roomB);
        if (direct.Count > 0)
        {
            var start = (int)Draw(digest, "route/" + edgeName, checked((uint)direct.Count));
            var selected = SelectClearDirectRoute(direct, rooms.Values, roomA.Id, roomB.Id, corridors, start);
            if (selected != null) return selected;
        }

        var partialOrigin = new GenerationOrigin(GeneratorId(profile), GeneratorVersion, rules.RulesRevision,
            rules.DungeonTypeId, seed, DeterministicEncoding.Hex(digest), rules.PackLockFingerprint, string.Empty);
        var partial = new DungeonDocument(projectId, "Dungeon route candidate", partialOrigin, rules.PackLock,
            rules.Appearance, new[] { new FloorModel(floorId, 0, "Ground") },
            rooms.Values.OrderBy(room => room.Id, StringComparer.Ordinal), roomA.Id, roomB.Id,
            connections, corridors, doors);
        var routed = OrthogonalPassageRouter.FindCandidates(partial, roomA, roomB);
        if (routed.Count == 0) return null;
        var fallbackStart = (int)Draw(digest, "route/fallback/" + edgeName, checked((uint)routed.Count));
        for (var offset = 0; offset < routed.Count; offset++)
        {
            var candidate = routed[(fallbackStart + offset) % routed.Count];
            if (RouteIsClear(candidate, rooms.Values, roomA.Id, roomB.Id, corridors)) return candidate;
        }
        return null;
    }

    internal static DirectPassageRoute? SelectClearDirectRoute(IReadOnlyList<DirectPassageRoute> candidates,
        IEnumerable<RoomModel> rooms, string roomAId, string roomBId, IEnumerable<CorridorModel> corridors, int startIndex)
    {
        if (candidates.Count == 0) return null;
        var start = ((startIndex % candidates.Count) + candidates.Count) % candidates.Count;
        for (var offset = 0; offset < candidates.Count; offset++)
        {
            var candidate = candidates[(start + offset) % candidates.Count];
            if (RouteIsClear(candidate, rooms, roomAId, roomBId, corridors)) return candidate;
        }
        return null;
    }

    private static bool RouteIsClear(DirectPassageRoute route, IEnumerable<RoomModel> rooms,
        string roomAId, string roomBId, IEnumerable<CorridorModel> corridors)
    {
        if (!IsV1Rectangle(route.CorridorPolygon)) return true;
        var routeBounds = Bounds(route.CorridorPolygon);
        foreach (var room in rooms)
        {
            var roomBounds = Bounds(room.Polygon);
            var isEndpoint = room.Id == roomAId || room.Id == roomBId;
            if (isEndpoint ? InteriorsOverlap(routeBounds, roomBounds) : InteriorsTouchOrOverlap(routeBounds, roomBounds))
                return false;
        }
        foreach (var corridor in corridors)
            if (InteriorsTouchOrOverlap(routeBounds, Bounds(corridor.Polygon))) return false;
        return true;
    }

    private static (int MinX, int MinY, int MaxX, int MaxY) Bounds(PolygonCm polygon) =>
        (polygon.Vertices.Min(point => point.X), polygon.Vertices.Min(point => point.Y),
            polygon.Vertices.Max(point => point.X), polygon.Vertices.Max(point => point.Y));

    private static bool InteriorsOverlap((int MinX, int MinY, int MaxX, int MaxY) left,
        (int MinX, int MinY, int MaxX, int MaxY) right) =>
        left.MinX < right.MaxX && left.MaxX > right.MinX && left.MinY < right.MaxY && left.MaxY > right.MinY;

    private static bool InteriorsTouchOrOverlap((int MinX, int MinY, int MaxX, int MaxY) left,
        (int MinX, int MinY, int MaxX, int MaxY) right) =>
        left.MinX <= right.MaxX && left.MaxX >= right.MinX && left.MinY <= right.MaxY && left.MaxY >= right.MinY;

    private static IEnumerable<((int X, int Y) A, (int X, int Y) B)> AdjacentPairs(IReadOnlyList<(int X, int Y)> cells)
    {
        var set = cells.ToHashSet();
        foreach (var cell in cells.OrderBy(CellKey, StringComparer.Ordinal))
        foreach (var neighbor in Neighbors(cell).Where(set.Contains).OrderBy(CellKey, StringComparer.Ordinal))
            if (string.CompareOrdinal(CellKey(cell), CellKey(neighbor)) < 0) yield return (cell, neighbor);
    }

    private static IEnumerable<(int X, int Y)> Neighbors((int X, int Y) cell) =>
        Directions.Select(direction => (cell.X + direction.X, cell.Y + direction.Y));

    private static bool InGrid((int X, int Y) cell) => cell.X >= 0 && cell.X < GridWidth && cell.Y >= 0 && cell.Y < GridHeight;
    private static string CellKey((int X, int Y) cell) => "cell/" + cell.Y.ToString("D2", CultureInfo.InvariantCulture)
        + "/" + cell.X.ToString("D2", CultureInfo.InvariantCulture);
    private static int CenterJitter((int X, int Y) cell, byte[] digest, string axis) =>
        checked((int)Draw(digest, "room/" + CellKey(cell) + "/center-jitter-" + axis,
            (uint)(MaximumCenterJitterCm * 2 / CenterJitterStepCm + 1)) * CenterJitterStepCm - MaximumCenterJitterCm);
    private static string PairKey(string a, string b) => string.CompareOrdinal(a, b) <= 0 ? a + "\0" + b : b + "\0" + a;
    private static bool HasBranch(IEnumerable<(string A, string B)> edges) => edges
        .SelectMany(edge => new[] { edge.A, edge.B }).GroupBy(key => key, StringComparer.Ordinal).Any(group => group.Count() >= 3);

    private static PolygonCm Rectangle(int minX, int minY, int maxX, int maxY) => new(new[]
    {
        new PointCm(minX, minY), new PointCm(maxX, minY), new PointCm(maxX, maxY), new PointCm(minX, maxY)
    });

    private static bool IsV1Rectangle(PolygonCm polygon)
    {
        if (polygon.Vertices.Count != 4 || !PolygonGeometry.IsCanonical(polygon)) return false;
        var minX = polygon.Vertices.Min(point => point.X); var minY = polygon.Vertices.Min(point => point.Y);
        var maxX = polygon.Vertices.Max(point => point.X); var maxY = polygon.Vertices.Max(point => point.Y);
        return minX < maxX && minY < maxY && polygon.Vertices.SequenceEqual(new[]
        {
            new PointCm(minX, minY), new PointCm(maxX, minY), new PointCm(maxX, maxY), new PointCm(minX, maxY)
        });
    }

    private static ulong Draw(byte[] requestDigest, string key, uint bound)
    {
        if (bound == 0) throw new ArgumentOutOfRangeException(nameof(bound));
        var range = 1UL << 32;
        var limit = range - range % bound;
        for (uint retry = 0; retry < 64; retry++)
        {
            var digest = DeterministicEncoding.Hash(DeterministicEncoding.Utf8("studio-draw/v1"), requestDigest,
                DeterministicEncoding.Utf8(key), DeterministicEncoding.UInt32(retry));
            var value = BinaryPrimitives.ReadUInt32BigEndian(digest.AsSpan(0, 4));
            if (value < limit) return value % bound;
        }
        throw new InvalidOperationException("The deterministic draw exceeded its 64 retry limit.");
    }

    private static OperationResult<DungeonDocument> Fail(string code, string message) =>
        OperationResult<DungeonDocument>.Fail(new Diagnostic(code, "generation", message));
}
