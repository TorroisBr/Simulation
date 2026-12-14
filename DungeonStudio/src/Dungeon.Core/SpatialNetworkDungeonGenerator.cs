using System.Buffers.Binary;
using System.Globalization;

namespace Dungeon.Core;

/// <summary>
/// Version 2 realization of the branching and looped network profiles. The graph is selected
/// independently of the integer-centimeter room placement and polygon archetypes. Version 1
/// remains available through <see cref="NetworkDungeonGenerator"/> for existing projects.
/// </summary>
public static class SpatialNetworkDungeonGenerator
{
    public const int GeneratorVersion = 2;
    public const int MinimumRooms = 12;
    public const int MaximumRooms = 16;
    public const int MaximumLayoutAttempts = 16;
    public const int PlacementCandidatesPerRoom = 48;
    public const string BranchingGeneratorId = NetworkDungeonGenerator.BranchingGeneratorId;
    public const string LoopedGeneratorId = NetworkDungeonGenerator.LoopedGeneratorId;

    private const int PlacementStepCm = 25;
    private const int RootOffsetSteps = 600;
    private const int MaximumLateralOffsetCm = 1_000;
    private const int MinimumPlacementDistanceCm = 1_700;
    private const int PlacementDistanceRangeCm = 2_800;
    private const int RequiredBranchChildren = 3;

    private enum Shape { Small, Standard, Hall, LargeHall, L, T }
    private sealed class RoomSpec
    {
        public string Key { get; }
        public int Index { get; }
        public int ParentIndex { get; }
        public RoomRole Role { get; }
        public PolygonCm LocalPolygon { get; }
        public int Width { get; }
        public int Height { get; }
        public RoomSpec(string key, int index, int parentIndex, RoomRole role, PolygonCm localPolygon, int width, int height)
        { Key = key; Index = index; ParentIndex = parentIndex; Role = role; LocalPolygon = localPolygon; Width = width; Height = height; }
    }

    private sealed class PlacedRoom
    {
        public RoomSpec Spec { get; }
        public RoomModel Model { get; }
        public int CenterX { get; }
        public int CenterY { get; }
        public PlacedRoom(RoomSpec spec, RoomModel model, int centerX, int centerY)
        { Spec = spec; Model = model; CenterX = centerX; CenterY = centerY; }
    }

    private sealed class PassageParts
    {
        public ConnectionModel Connection { get; }
        public CorridorModel Corridor { get; }
        public DoorModel DoorA { get; }
        public DoorModel DoorB { get; }
        public PassageParts(ConnectionModel connection, CorridorModel corridor, DoorModel doorA, DoorModel doorB)
        { Connection = connection; Corridor = corridor; DoorA = doorA; DoorB = doorB; }
    }

    private sealed class SpatialLayout
    {
        public List<PlacedRoom> Rooms { get; } = new();
        public List<ConnectionModel> Connections { get; } = new();
        public List<CorridorModel> Corridors { get; } = new();
        public List<DoorModel> Doors { get; } = new();
        public PassageParts? Loop { get; set; }
    }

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
                DeterministicEncoding.Utf8("studio-network-request/v2"),
                DeterministicEncoding.Utf8(generatorId), DeterministicEncoding.Int32(GeneratorVersion),
                DeterministicEncoding.Utf8(rules.DungeonTypeId), DeterministicEncoding.Utf8(rules.RulesRevision),
                rulesDigest, lockDigest, DeterministicEncoding.Int64(seed));

            var roomCount = MinimumRooms + (int)Draw(requestDigest, "topology/room-count", MaximumRooms - MinimumRooms + 1);
            var parents = SelectParents(roomCount, requestDigest);
            var treeEdges = Enumerable.Range(1, roomCount - 1).Select(index => (A: parents[index], B: index)).ToArray();
            var loopEdge = profile == DungeonGenerationProfile.Looped ? SelectLoopEdge(parents, requestDigest) : ((int A, int B)?)null;
            var depth = TreeDepths(parents);
            var rootIndex = 0;
            var exitIndex = Enumerable.Range(0, roomCount).OrderByDescending(index => depth[index]).ThenBy(index => index).First();
            var specs = new RoomSpec[roomCount];
            for (var index = 0; index < roomCount; index++)
            {
                var key = RoomKey(index);
                var role = index == rootIndex ? RoomRole.Entrance : index == exitIndex ? RoomRole.Exit : RoomRole.Room;
                var shape = ChooseShape(requestDigest, key, role);
                var local = BuildLocalPolygon(shape, requestDigest, key);
                specs[index] = new RoomSpec(key, index, parents[index], role, local,
                    local.Vertices.Max(point => point.X), local.Vertices.Max(point => point.Y));
            }

            var projectId = DeterministicEncoding.DeriveMemberId(requestDigest, "project", DeterministicEncoding.Utf8("root"));
            var floorId = DeterministicEncoding.DeriveMemberId(requestDigest, "floor", DeterministicEncoding.Utf8("floor/0000"));
            var lastPlacementFailure = false;
            var lastRouteFailure = false;
            var lastRouteFailureMessage = "No complete physical route set was found.";
            for (var attempt = 0; attempt < MaximumLayoutAttempts; attempt++)
            {
                var layout = TryPlace(specs, treeEdges, loopEdge, requestDigest, attempt,
                    projectId, floorId, seed, rules, profile);
                if (layout == null)
                {
                    lastPlacementFailure = true;
                    continue;
                }
                var roomsByIndex = layout.Rooms.ToDictionary(item => item.Spec.Index, item => item.Model);
                var connections = layout.Connections.ToList();
                var corridors = layout.Corridors.ToList();
                var doors = layout.Doors.ToList();
                if (loopEdge.HasValue)
                {
                    if (layout.Loop == null)
                    {
                        lastRouteFailure = true;
                        lastRouteFailureMessage = "The bounded placement did not reserve a valid physical loop route.";
                        continue;
                    }
                    connections.Add(layout.Loop.Connection);
                    corridors.Add(layout.Loop.Corridor);
                    doors.Add(layout.Loop.DoorA);
                    doors.Add(layout.Loop.DoorB);
                }
                var document = new DungeonDocument(projectId,
                    "Dungeon " + (profile == DungeonGenerationProfile.Branching ? "Branching" : "Looped")
                        + " Seed " + seed.ToString(CultureInfo.InvariantCulture),
                    new GenerationOrigin(generatorId, GeneratorVersion, rules.RulesRevision, rules.DungeonTypeId,
                        seed, DeterministicEncoding.Hex(requestDigest), rules.PackLockFingerprint, string.Empty),
                    rules.PackLock, rules.Appearance, new[] { new FloorModel(floorId, 0, "Ground") },
                    layout.Rooms.Select(item => item.Model).OrderBy(room => room.Id, StringComparer.Ordinal),
                    roomsByIndex[rootIndex].Id, roomsByIndex[exitIndex].Id,
                    connections.OrderBy(connection => connection.Id, StringComparer.Ordinal),
                    corridors.OrderBy(corridor => corridor.Id, StringComparer.Ordinal),
                    doors.OrderBy(door => door.Id, StringComparer.Ordinal), schemaVersion: 2,
                    geometryProfile: "simple-polygon-single-floor/v1", documentState: DungeonDocumentState.Validated);

                var diagnostics = DungeonValidator.Validate(document, allowDraftGenerationDigest: true);
                if (diagnostics.Count != 0)
                {
                    lastRouteFailure = true;
                    continue;
                }
                if (profile == DungeonGenerationProfile.Branching && MaximumDegree(document) < 3)
                    return Fail("generation.topology", "The generated branching profile lost its required three-way junction.");
                if (profile == DungeonGenerationProfile.Looped
                    && document.Connections.Count - document.Rooms.Count + 1 != 1)
                    return Fail("generation.topology", "The generated looped profile did not produce exactly one cycle.");
                return OperationResult<DungeonDocument>.Ok(document);
            }

            if (lastRouteFailure)
                return Fail("generation.route-unavailable", "No complete valid corridor layout was found within the deterministic retry limit. "
                    + lastRouteFailureMessage);
            if (lastPlacementFailure)
                return Fail("generation.placement-unavailable", "No collision-free room layout was found within the deterministic retry limit.");
            return Fail("generation.failed", "The bounded spatial realization did not produce a complete dungeon.");
        }
        catch (Exception ex) when (ex is ArgumentException or OverflowException or FormatException or InvalidOperationException)
        {
            return OperationResult<DungeonDocument>.Fail(new Diagnostic("generation.failed", "", ex.Message));
        }
    }

    private static byte[] ComputeRulesDigest(EffectiveDungeonRules rules) => DeterministicEncoding.Hash(
        DeterministicEncoding.Utf8("studio-network-rules/v2"),
        DeterministicEncoding.Utf8(rules.DungeonTypeId), DeterministicEncoding.Utf8(rules.RulesRevision),
        DeterministicEncoding.Int32(MinimumRooms), DeterministicEncoding.Int32(MaximumRooms),
        DeterministicEncoding.Int32(DocumentLimits.MinimumPassageWidthCm),
        DeterministicEncoding.Int32(MaximumLayoutAttempts), DeterministicEncoding.Int32(PlacementCandidatesPerRoom),
        DeterministicEncoding.Int32(PlacementStepCm), DeterministicEncoding.Int32(RootOffsetSteps),
        DeterministicEncoding.Int32(MaximumLateralOffsetCm), DeterministicEncoding.Int32(MinimumPlacementDistanceCm),
        DeterministicEncoding.Int32(PlacementDistanceRangeCm), DeterministicEncoding.Int32(RequiredBranchChildren),
        DeterministicEncoding.FrameText("small:600x600", "standard:800-1200x700-1100",
            "hall:1500-1900x700-1000", "large-hall:2000x900", "L:1400x1400/500", "T:1500x1300/500",
            "weights:small1,standard3,hall2,large1,L2,T1", "orientations:4", "placement-directions:8"));

    private static int[] SelectParents(int roomCount, byte[] digest)
    {
        var parents = Enumerable.Repeat(-1, roomCount).ToArray();
        for (var index = 1; index < roomCount; index++)
        {
            var parentBound = index;
            if (index <= RequiredBranchChildren) parentBound = 1;
            parents[index] = (int)Draw(digest, "topology/parent/" + Slot(index), checked((uint)parentBound));
        }
        return parents;
    }

    private static (int A, int B) SelectLoopEdge(int[] parents, byte[] digest)
    {
        var siblings = (from a in Enumerable.Range(1, RequiredBranchChildren)
                        from b in Enumerable.Range(a + 1, RequiredBranchChildren - a)
                        where parents[a] == parents[b]
                        select (A: a, B: b)).ToArray();
        if (siblings.Length == 0) throw new InvalidOperationException("No deterministic sibling loop edge is available.");
        return siblings[(int)Draw(digest, "topology/loop-edge", checked((uint)siblings.Length))];
    }

    private static int[] TreeDepths(int[] parents)
    {
        var depths = new int[parents.Length];
        for (var index = 1; index < parents.Length; index++) depths[index] = depths[parents[index]] + 1;
        return depths;
    }

    private static SpatialLayout? TryPlace(RoomSpec[] specs, IReadOnlyList<(int A, int B)> treeEdges,
        (int A, int B)? loopEdge, byte[] digest, int attempt, string projectId, string floorId,
        long seed, EffectiveDungeonRules rules, DungeonGenerationProfile profile)
    {
        var layout = new SpatialLayout();
        var root = specs[0];
        var rootSteps = checked((uint)(RootOffsetSteps * 2 + 1));
        var rootX = DrawSigned(digest, "layout/" + attempt + "/root/x", rootSteps, PlacementStepCm);
        var rootY = DrawSigned(digest, "layout/" + attempt + "/root/y", rootSteps, PlacementStepCm);
        layout.Rooms.Add(CreatePlaced(root, rootX, rootY, digest, floorId, rules));

        foreach (var spec in specs.Skip(1))
        {
            var parent = layout.Rooms[spec.ParentIndex];
            var accepted = false;
            for (var candidateIndex = 0; candidateIndex < PlacementCandidatesPerRoom; candidateIndex++)
            {
                var center = CandidateCenter(parent, spec, digest, attempt, candidateIndex);
                if (Math.Abs((long)center.X) + spec.Width > DocumentLimits.MaxCoordinateCm
                    || Math.Abs((long)center.Y) + spec.Height > DocumentLimits.MaxCoordinateCm) continue;
                var candidate = CreatePlaced(spec, center.X, center.Y, digest, floorId, rules);
                if (layout.Rooms.Any(existing => PolygonGeometry.PolygonsTouchOrOverlap(existing.Model.Polygon, candidate.Model.Polygon)))
                    continue;
                if (layout.Corridors.Any(corridor => PolygonGeometry.PolygonsTouchOrOverlap(candidate.Model.Polygon, corridor.Polygon))
                    || layout.Loop != null && PolygonGeometry.PolygonsTouchOrOverlap(candidate.Model.Polygon, layout.Loop.Corridor.Polygon))
                    continue;

                var parentEdge = treeEdges.Single(edge => edge.B == spec.Index);
                var parentKeyA = RoomKey(parentEdge.A);
                var parentKeyB = RoomKey(parentEdge.B);
                var allRooms = layout.Rooms.Select(item => item.Model).Append(candidate.Model).ToArray();
                var blockedCorridors = layout.Corridors.AsEnumerable();
                if (layout.Loop != null) blockedCorridors = blockedCorridors.Append(layout.Loop.Corridor);
                var parentRoute = FindClearDirectRoute(allRooms, layout.Rooms[parentEdge.A].Model,
                    candidate.Model, blockedCorridors.ToArray(), digest,
                    "layout/" + attempt + "/tree/" + EdgeKey(parentEdge.A, parentEdge.B));
                if (parentRoute == null) continue;

                var parentPassage = MakePassage(parentEdge.A, parentEdge.B, layout.Rooms[parentEdge.A].Model,
                    candidate.Model, parentRoute, digest, floorId, rules.DoorDefinitionId);
                PassageParts? candidateLoop = null;
                if (loopEdge.HasValue && loopEdge.Value.B == spec.Index)
                {
                    var loopA = layout.Rooms[loopEdge.Value.A].Model;
                    var loopB = candidate.Model;
                    var currentConnections = layout.Connections.Append(parentPassage.Connection).ToArray();
                    var currentCorridors = layout.Corridors.Append(parentPassage.Corridor)
                        .Concat(layout.Loop == null ? Array.Empty<CorridorModel>() : new[] { layout.Loop.Corridor }).ToArray();
                    var currentDoors = layout.Doors.Concat(new[] { parentPassage.DoorA, parentPassage.DoorB })
                        .Concat(layout.Loop == null ? Array.Empty<DoorModel>() : new[] { layout.Loop.DoorA, layout.Loop.DoorB }).ToArray();
                    var loopRoute = FindRoute(allRooms, loopA, loopB, digest,
                        "layout/" + attempt + "/loop/" + EdgeKey(loopEdge.Value.A, loopEdge.Value.B),
                        currentConnections, currentCorridors, currentDoors, projectId, floorId, seed, rules, profile,
                        out _);
                    if (loopRoute == null) continue;
                    candidateLoop = MakePassage(loopEdge.Value.A, loopEdge.Value.B, loopA, loopB,
                        loopRoute, digest, floorId, rules.DoorDefinitionId);
                }

                layout.Rooms.Add(candidate);
                AddPassage(layout, parentPassage);
                if (candidateLoop != null) layout.Loop = candidateLoop;
                accepted = true;
                break;
            }
            if (!accepted) return null;
        }
        return layout;
    }

    private static (int X, int Y) CandidateCenter(PlacedRoom parent, RoomSpec spec, byte[] digest,
        int attempt, int candidateIndex)
    {
        var prefix = "layout/" + attempt.ToString(CultureInfo.InvariantCulture) + "/room/" + spec.Key
            + "/candidate/" + candidateIndex.ToString(CultureInfo.InvariantCulture);
        var direction = (int)Draw(digest, prefix + "/direction", 8);
        var distance = MinimumPlacementDistanceCm + (int)Draw(digest, prefix + "/distance",
            checked((uint)(PlacementDistanceRangeCm / PlacementStepCm + 1))) * PlacementStepCm;
        var lateralSteps = checked((uint)(MaximumLateralOffsetCm * 2 / PlacementStepCm + 1));
        var lateral = ((int)Draw(digest, prefix + "/lateral", lateralSteps)
            - MaximumLateralOffsetCm / PlacementStepCm) * PlacementStepCm;
        var halfDistance = distance / 2;
        var (dx, dy) = direction switch
        {
            0 => (distance, lateral),
            1 => (distance, halfDistance + lateral),
            2 => (lateral, distance),
            3 => (-distance, halfDistance + lateral),
            4 => (-distance, lateral),
            5 => (-distance, -halfDistance + lateral),
            6 => (lateral, -distance),
            _ => (distance, -halfDistance + lateral)
        };
        return (checked(parent.CenterX + dx), checked(parent.CenterY + dy));
    }

    private static PlacedRoom CreatePlaced(RoomSpec spec, int centerX, int centerY, byte[] digest,
        string floorId, EffectiveDungeonRules rules)
    {
        var rotation = (int)Draw(digest, "room/" + spec.Key + "/orientation", 4);
        var polygon = Transform(spec.LocalPolygon, spec.Width, spec.Height, rotation, centerX, centerY);
        var id = DeterministicEncoding.DeriveMemberId(digest, "room", DeterministicEncoding.Utf8(spec.Key));
        var parentId = spec.ParentIndex < 0 ? null : DeterministicEncoding.DeriveMemberId(digest, "room",
            DeterministicEncoding.Utf8(RoomKey(spec.ParentIndex)));
        var (label, definition, tags) = spec.Role switch
        {
            RoomRole.Entrance => (rules.EntranceLabel, rules.EntranceDefinitionId, rules.EntranceTags),
            RoomRole.Exit => (rules.ExitLabel, rules.ExitDefinitionId, rules.ExitTags),
            _ => (rules.RoomLabel, rules.RoomDefinitionId, rules.RoomTags)
        };
        return new PlacedRoom(spec, new RoomModel(id, floorId, polygon, spec.Role, parentId,
            definition, new RoomContent(label, tags), null), centerX, centerY);
    }

    private static PolygonCm Transform(PolygonCm local, int width, int height, int rotation, int centerX, int centerY)
    {
        var rotated = local.Vertices.Select(point => rotation switch
        {
            0 => point,
            1 => new PointCm(height - point.Y, point.X),
            2 => new PointCm(width - point.X, height - point.Y),
            _ => new PointCm(point.Y, width - point.X)
        }).ToArray();
        var rotatedWidth = rotation % 2 == 0 ? width : height;
        var rotatedHeight = rotation % 2 == 0 ? height : width;
        var left = centerX - rotatedWidth / 2;
        var bottom = centerY - rotatedHeight / 2;
        return PolygonGeometry.Normalize(rotated.Select(point => new PointCm(left + point.X, bottom + point.Y)));
    }

    private static Shape ChooseShape(byte[] digest, string key, RoomRole role)
    {
        // Entrance and exit rooms receive a small probability of the compact rectangular class;
        // all roles otherwise use the same deterministic shape and scale distribution.
        if (role != RoomRole.Room && Draw(digest, "room/" + key + "/access-shape", 4) == 0) return Shape.Standard;
        var draw = (int)Draw(digest, "room/" + key + "/shape", 10);
        return draw switch { 0 => Shape.Small, <= 3 => Shape.Standard, <= 5 => Shape.Hall,
            6 => Shape.LargeHall, <= 8 => Shape.L, _ => Shape.T };
    }

    private static PolygonCm BuildLocalPolygon(Shape shape, byte[] digest, string key)
    {
        int width; int height;
        PointCm[] points;
        switch (shape)
        {
            case Shape.Small:
                width = height = 600;
                points = RectanglePoints(width, height);
                break;
            case Shape.Standard:
                width = 800 + (int)Draw(digest, "room/" + key + "/width", 9) * 50;
                height = 700 + (int)Draw(digest, "room/" + key + "/height", 9) * 50;
                points = RectanglePoints(width, height);
                break;
            case Shape.Hall:
                width = 1_500 + (int)Draw(digest, "room/" + key + "/width", 9) * 50;
                height = 700 + (int)Draw(digest, "room/" + key + "/height", 7) * 50;
                points = RectanglePoints(width, height);
                break;
            case Shape.L:
                width = height = 1_400;
                const int arm = 500;
                points = new[] { new PointCm(0, 0), new PointCm(width, 0), new PointCm(width, arm),
                    new PointCm(arm, arm), new PointCm(arm, height), new PointCm(0, height) };
                break;
            case Shape.T:
                width = 1_500; height = 1_300;
                points = new[] { new PointCm(0, 0), new PointCm(width, 0), new PointCm(width, 500),
                    new PointCm(1_000, 500), new PointCm(1_000, height), new PointCm(500, height),
                    new PointCm(500, 500), new PointCm(0, 500) };
                break;
            default:
                width = 2_000; height = 900;
                points = RectanglePoints(width, height);
                break;
        }
        return PolygonGeometry.Normalize(points);
    }

    private static PointCm[] RectanglePoints(int width, int height) => new[]
    {
        new PointCm(0, 0), new PointCm(width, 0), new PointCm(width, height), new PointCm(0, height)
    };

    private static DirectPassageRoute? FindClearDirectRoute(IReadOnlyList<RoomModel> rooms,
        RoomModel roomA, RoomModel roomB, IReadOnlyList<CorridorModel> corridors, byte[] digest, string routeKey)
    {
        var candidates = DirectPassageRouter.FindCandidates(roomA, roomB);
        if (candidates.Count == 0) return null;
        var start = (int)Draw(digest, routeKey + "/direct", checked((uint)candidates.Count));
        for (var offset = 0; offset < candidates.Count; offset++)
        {
            var route = candidates[(start + offset) % candidates.Count];
            if (RouteIsClear(route, rooms, roomA, roomB, corridors)) return route;
        }
        return null;
    }

    private static PassageParts MakePassage(int indexA, int indexB, RoomModel roomA, RoomModel roomB,
        DirectPassageRoute route, byte[] digest, string floorId, string doorDefinitionId)
    {
        var keyA = RoomKey(indexA); var keyB = RoomKey(indexB);
        var connectionId = DeterministicEncoding.DeriveEdgeId(digest, "connection", keyA, keyB);
        var corridorId = DeterministicEncoding.DeriveEdgeId(digest, "corridor", keyA, keyB);
        var from = string.CompareOrdinal(roomA.Id, roomB.Id) <= 0 ? roomA.Id : roomB.Id;
        var to = from == roomA.Id ? roomB.Id : roomA.Id;
        var centerLine = roomA.Id == from ? route.CenterLine : route.CenterLine.Reverse().ToArray();
        return new PassageParts(new ConnectionModel(connectionId, from, to),
            new CorridorModel(corridorId, connectionId, floorId, route.CorridorPolygon,
                CorridorRoute.Automatic(centerLine.Skip(1).Take(centerLine.Count - 2))),
            new DoorModel(DeterministicEncoding.DeriveDoorId(digest, keyA, keyB, keyA), roomA.Id, corridorId,
                floorId, route.RoomADoorA, route.RoomADoorB, doorDefinitionId),
            new DoorModel(DeterministicEncoding.DeriveDoorId(digest, keyA, keyB, keyB), roomB.Id, corridorId,
                floorId, route.RoomBDoorA, route.RoomBDoorB, doorDefinitionId));
    }

    private static void AddPassage(SpatialLayout layout, PassageParts passage)
    {
        layout.Connections.Add(passage.Connection);
        layout.Corridors.Add(passage.Corridor);
        layout.Doors.Add(passage.DoorA);
        layout.Doors.Add(passage.DoorB);
    }

    private static DirectPassageRoute? FindRoute(IReadOnlyList<RoomModel> rooms, RoomModel roomA, RoomModel roomB,
        byte[] digest, string routeKey, IReadOnlyList<ConnectionModel> connections,
        IReadOnlyList<CorridorModel> corridors, IReadOnlyList<DoorModel> doors,
        string projectId, string floorId, long seed, EffectiveDungeonRules rules,
        DungeonGenerationProfile profile, out string failureMessage)
    {
        failureMessage = "all candidates were rejected by collision checks";
        var direct = DirectPassageRouter.FindCandidates(roomA, roomB);
        if (direct.Count > 0)
        {
            var start = (int)Draw(digest, routeKey + "/direct", checked((uint)direct.Count));
            for (var offset = 0; offset < direct.Count; offset++)
            {
                var route = direct[(start + offset) % direct.Count];
                if (RouteIsClear(route, rooms, roomA, roomB, corridors)) return route;
            }
        }

        var origin = new GenerationOrigin(GeneratorId(profile), GeneratorVersion, rules.RulesRevision,
            rules.DungeonTypeId, seed, DeterministicEncoding.Hex(digest), rules.PackLockFingerprint, string.Empty);
        var partial = new DungeonDocument(projectId, "Spatial route candidate", origin, rules.PackLock, rules.Appearance,
            new[] { new FloorModel(floorId, 0, "Ground") }, rooms, roomA.Id, roomB.Id,
            connections, corridors, doors, schemaVersion: 2, geometryProfile: "simple-polygon-single-floor/v1");
        var routed = OrthogonalPassageRouter.FindCandidates(partial, roomA, roomB);
        if (routed.Count == 0)
        {
            failureMessage = direct.Count == 0 ? "neither direct nor orthogonal routing found a candidate"
                : "orthogonal fallback found no candidate after direct routes were rejected";
            return null;
        }
        var fallbackStart = (int)Draw(digest, routeKey + "/orthogonal", checked((uint)routed.Count));
        for (var offset = 0; offset < routed.Count; offset++)
        {
            var route = routed[(fallbackStart + offset) % routed.Count];
            if (RouteIsClear(route, rooms, roomA, roomB, corridors)) return route;
        }
        return null;
    }

    private static bool RouteIsClear(DirectPassageRoute route, IReadOnlyList<RoomModel> rooms,
        RoomModel roomA, RoomModel roomB, IReadOnlyList<CorridorModel> corridors)
    {
        foreach (var room in rooms)
        {
            if (room.Id == roomA.Id)
            {
                if (!PolygonGeometry.DoorSegmentMatchesBoundaryPair(room.Polygon, route.CorridorPolygon,
                        route.RoomADoorA, route.RoomADoorB)
                    || !PolygonGeometry.PolygonIntersectionsStayWithinSegment(room.Polygon, route.CorridorPolygon,
                        route.RoomADoorA, route.RoomADoorB)) return false;
            }
            else if (room.Id == roomB.Id)
            {
                if (!PolygonGeometry.DoorSegmentMatchesBoundaryPair(room.Polygon, route.CorridorPolygon,
                        route.RoomBDoorA, route.RoomBDoorB)
                    || !PolygonGeometry.PolygonIntersectionsStayWithinSegment(room.Polygon, route.CorridorPolygon,
                        route.RoomBDoorA, route.RoomBDoorB)) return false;
            }
            else if (PolygonGeometry.PolygonsTouchOrOverlap(room.Polygon, route.CorridorPolygon)) return false;
        }
        return corridors.All(corridor => !PolygonGeometry.PolygonsTouchOrOverlap(corridor.Polygon, route.CorridorPolygon));
    }

    private static int MaximumDegree(DungeonDocument document) => document.Rooms.Max(room => document.Connections.Count(connection =>
        connection.FromRoomId == room.Id || connection.ToRoomId == room.Id));

    private static int DrawSigned(byte[] digest, string key, uint bound, int stepCm) =>
        checked(((int)Draw(digest, key, bound) - (int)((bound - 1) / 2)) * stepCm);

    private static ulong Draw(byte[] digest, string key, uint bound)
    {
        if (bound == 0) throw new ArgumentOutOfRangeException(nameof(bound));
        var range = 1UL << 32; var limit = range - range % bound;
        for (uint retry = 0; retry < 64; retry++)
        {
            var drawDigest = DeterministicEncoding.Hash(DeterministicEncoding.Utf8("studio-draw/v1"), digest,
                DeterministicEncoding.Utf8(key), DeterministicEncoding.UInt32(retry));
            var value = BinaryPrimitives.ReadUInt32BigEndian(drawDigest.AsSpan(0, 4));
            if (value < limit) return value % bound;
        }
        throw new InvalidOperationException("The deterministic draw exceeded its 64 retry limit.");
    }

    private static string RoomKey(int index) => "room/" + Slot(index);
    private static string Slot(int value) => value.ToString("D4", CultureInfo.InvariantCulture);
    private static string EdgeKey(int first, int second) => first < second
        ? RoomKey(first) + "\0" + RoomKey(second) : RoomKey(second) + "\0" + RoomKey(first);
    private static OperationResult<DungeonDocument> Fail(string code, string message) =>
        OperationResult<DungeonDocument>.Fail(new Diagnostic(code, "generation", message));
}
