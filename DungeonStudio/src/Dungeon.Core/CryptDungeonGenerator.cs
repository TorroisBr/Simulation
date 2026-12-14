using System.Globalization;

namespace Dungeon.Core;

/// <summary>A fixed purpose-driven Crypt profile with a mandatory processional burial chamber.</summary>
public static class CryptDungeonGenerator
{
    public const string GeneratorId = "studio.crypt";
    public const int GeneratorVersion = 1;
    public const string ProfileRulesRevision = "studio.crypt/v1";
    public const string PackRulesRevision = "studio.comb/v1";
    public const string DungeonTypeId = "org.simulation.core:dungeon-type/classic";
    public const string PackId = "org.simulation.core";
    public const string PackVersion = "1.0.0";
    public const string PackSha256 = "e921d249bafa2e5f326984e16a23d9226a62376ed277b8fc675c0ac87a609608";
    public const string PackLockFingerprint = "4715e264cf5fb062293fff0246cbab14247060187a0239d739850ee5d7472155";
    private const string EntranceDefinitionId = "org.simulation.core:room/entrance";
    private const string ExitDefinitionId = "org.simulation.core:room/exit";
    private const string RoomDefinitionId = "org.simulation.core:room/generic";
    private const string DoorDefinitionId = "org.simulation.core:door/standard";
    private const string StyleId = "org.simulation.core:style/classic";

    private const int MainSlotSpacingCm = 1_800;
    private const int BranchOffsetCm = 1_400;
    private const int PassageWidthCm = DocumentLimits.MinimumPassageWidthCm;

    private sealed class RoomSpec
    {
        public string Key { get; }
        public string Label { get; }
        public RoomRole Role { get; }
        public (int HalfWidth, int HalfHeight) Size0 { get; }
        public (int HalfWidth, int HalfHeight) Size1 { get; }

        public RoomSpec(string key, string label, RoomRole role,
            (int HalfWidth, int HalfHeight) size0, (int HalfWidth, int HalfHeight) size1)
        {
            Key = key;
            Label = label;
            Role = role;
            Size0 = size0;
            Size1 = size1;
        }
    }

    private sealed class PlannedRoom
    {
        public RoomSpec Spec { get; }
        public string Id { get; }
        public int CenterX { get; }
        public int CenterY { get; }
        public int HalfWidth { get; }
        public int HalfHeight { get; }
        public RoomModel Model { get; }

        public PlannedRoom(RoomSpec spec, string id, int centerX, int centerY,
            int halfWidth, int halfHeight, RoomModel model)
        {
            Spec = spec;
            Id = id;
            CenterX = centerX;
            CenterY = centerY;
            HalfWidth = halfWidth;
            HalfHeight = halfHeight;
            Model = model;
        }
    }

    private sealed class PassageGeometry
    {
        public PolygonCm Polygon { get; }
        public IReadOnlyDictionary<string, (PointCm A, PointCm B)> DoorSegments { get; }

        public PassageGeometry(PolygonCm polygon, IReadOnlyDictionary<string, (PointCm A, PointCm B)> doorSegments)
        {
            Polygon = polygon;
            DoorSegments = doorSegments;
        }
    }

    private static readonly IReadOnlyDictionary<string, RoomSpec> Specs = new Dictionary<string, RoomSpec>(StringComparer.Ordinal)
    {
        ["entrance"] = new("entrance", "Crypt Entrance", RoomRole.Entrance, (300, 300), (350, 300)),
        ["vestibule"] = new("vestibule", "Vestibule", RoomRole.Room, (350, 350), (400, 400)),
        ["hall"] = new("hall", "Processional Hall", RoomRole.Room, (550, 400), (600, 450)),
        ["antechamber"] = new("antechamber", "Antechamber", RoomRole.Room, (350, 300), (400, 350)),
        ["tomb"] = new("tomb", "Burial Chamber", RoomRole.Room, (500, 500), (550, 550)),
        ["egress"] = new("egress", "Crypt Egress", RoomRole.Exit, (300, 300), (350, 300)),
        ["offering-vault"] = new("offering-vault", "Offering Vault", RoomRole.Room, (300, 300), (350, 300)),
        ["burial-vault"] = new("burial-vault", "Burial Vault", RoomRole.Room, (350, 350), (400, 350))
    };

    public static bool TryGetProfile(string generatorId, int version, out DungeonGenerationProfile profile)
    {
        profile = default;
        if (version != GeneratorVersion || !string.Equals(generatorId, GeneratorId, StringComparison.Ordinal))
            return false;
        profile = DungeonGenerationProfile.Crypt;
        return true;
    }

    public static OperationResult<DungeonDocument> Generate(long seed, EffectiveDungeonRules rules)
    {
        if (!HasSupportedInputs(rules))
            return Fail("generation.crypt-input", "Crypt v1 requires the pinned classic dungeon type and core content pack.");

        try
        {
            var lockDigest = DeterministicEncoding.ParseLowerHex(rules.PackLockFingerprint, 32);
            var requestDigest = DeterministicEncoding.Hash(
                DeterministicEncoding.Utf8("studio-crypt-request/v1"),
                DeterministicEncoding.Utf8(GeneratorId),
                DeterministicEncoding.Int32(GeneratorVersion),
                DeterministicEncoding.Utf8(rules.DungeonTypeId),
                DeterministicEncoding.Utf8(ProfileRulesRevision),
                DeterministicEncoding.Utf8(PackRulesRevision),
                lockDigest,
                DeterministicEncoding.Int64(seed));

            var hasAntechamber = Draw(requestDigest, "progression/antechamber", 2) == 1;
            var offeringHostKey = Draw(requestDigest, "branch/offering-host", 2) == 0 ? "vestibule" : "hall";
            var offeringSide = Draw(requestDigest, "branch/offering-vault/side", 2) == 0 ? -1 : 1;
            var burialSide = Draw(requestDigest, "branch/burial-vault/side", 2) == 0 ? -1 : 1;
            var rotation = Draw(requestDigest, "layout/rotation", 4);

            var mainKeys = new List<string> { "entrance", "vestibule", "hall" };
            if (hasAntechamber) mainKeys.Add("antechamber");
            mainKeys.Add("tomb");
            mainKeys.Add("egress");

            var specsByKey = new Dictionary<string, RoomSpec>(StringComparer.Ordinal);
            foreach (var key in mainKeys) specsByKey.Add(key, Specs[key]);
            specsByKey.Add("offering-vault", Specs["offering-vault"]);
            specsByKey.Add("burial-vault", Specs["burial-vault"]);

            var sizes = new Dictionary<string, (int HalfWidth, int HalfHeight)>(StringComparer.Ordinal);
            foreach (var key in specsByKey.Keys.OrderBy(value => value, StringComparer.Ordinal))
            {
                var spec = specsByKey[key];
                sizes.Add(key, Draw(requestDigest, "room/" + key + "/size", 2) == 0 ? spec.Size0 : spec.Size1);
            }

            var positions = new Dictionary<string, (int X, int Y)>(StringComparer.Ordinal);
            for (var index = 0; index < mainKeys.Count; index++)
                positions.Add(mainKeys[index], (checked(MainSlotSpacingCm * index), 0));
            positions.Add("offering-vault", (positions[offeringHostKey].X, checked(offeringSide * BranchOffsetCm)));
            positions.Add("burial-vault", (positions["tomb"].X, checked(burialSide * BranchOffsetCm)));

            var projectId = DeterministicEncoding.DeriveMemberId(requestDigest, "project", DeterministicEncoding.Utf8("root"));
            var floorId = DeterministicEncoding.DeriveMemberId(requestDigest, "floor", DeterministicEncoding.Utf8("floor/0000"));
            var roomsByKey = new Dictionary<string, PlannedRoom>(StringComparer.Ordinal);
            foreach (var key in specsByKey.Keys.OrderBy(value => value, StringComparer.Ordinal))
            {
                var spec = specsByKey[key];
                var (centerX, centerY) = positions[key];
                var (halfWidth, halfHeight) = sizes[key];
                var unrotated = Rectangle(checked(centerX - halfWidth), checked(centerY - halfHeight),
                    checked(centerX + halfWidth), checked(centerY + halfHeight));
                var id = DeterministicEncoding.DeriveMemberId(requestDigest, "room", DeterministicEncoding.Utf8(key));
                var definitionId = spec.Role switch
                {
                    RoomRole.Entrance => rules.EntranceDefinitionId,
                    RoomRole.Exit => rules.ExitDefinitionId,
                    _ => rules.RoomDefinitionId
                };
                var room = new RoomModel(id, floorId, Rotate(unrotated, rotation), spec.Role, null,
                    definitionId, new RoomContent(spec.Label, new[] { "crypt/" + key }), null);
                roomsByKey.Add(key, new PlannedRoom(spec, id, centerX, centerY, halfWidth, halfHeight, room));
            }

            var edgeKeys = new List<(string A, string B)>();
            for (var index = 0; index < mainKeys.Count - 1; index++)
                edgeKeys.Add((mainKeys[index], mainKeys[index + 1]));
            edgeKeys.Add((offeringHostKey, "offering-vault"));
            edgeKeys.Add(("tomb", "burial-vault"));

            var connections = new List<ConnectionModel>();
            var corridors = new List<CorridorModel>();
            var doors = new List<DoorModel>();
            foreach (var edge in edgeKeys.OrderBy(item => EdgeSortKey(item.A, item.B), StringComparer.Ordinal))
            {
                var roomA = roomsByKey[edge.A];
                var roomB = roomsByKey[edge.B];
                var connectionId = DeterministicEncoding.DeriveEdgeId(requestDigest, "connection", edge.A, edge.B);
                var corridorId = DeterministicEncoding.DeriveEdgeId(requestDigest, "corridor", edge.A, edge.B);
                var from = string.CompareOrdinal(roomA.Id, roomB.Id) <= 0 ? roomA.Id : roomB.Id;
                var to = string.Equals(from, roomA.Id, StringComparison.Ordinal) ? roomB.Id : roomA.Id;
                var geometry = BuildPassage(roomA, roomB, rotation);
                connections.Add(new ConnectionModel(connectionId, from, to));
                corridors.Add(new CorridorModel(corridorId, connectionId, floorId, geometry.Polygon,
                    CorridorRoute.Automatic()));
                foreach (var doorRoom in new[] { roomA, roomB })
                {
                    var segment = geometry.DoorSegments[doorRoom.Spec.Key];
                    doors.Add(new DoorModel(
                        DeterministicEncoding.DeriveDoorId(requestDigest, edge.A, edge.B, doorRoom.Spec.Key),
                        doorRoom.Id, corridorId, floorId, segment.A, segment.B, rules.DoorDefinitionId));
                }
            }

            var entrance = roomsByKey["entrance"];
            var egress = roomsByKey["egress"];
            var document = new DungeonDocument(projectId,
                "Crypt Seed " + seed.ToString(CultureInfo.InvariantCulture),
                new GenerationOrigin(GeneratorId, GeneratorVersion, ProfileRulesRevision, rules.DungeonTypeId, seed,
                    DeterministicEncoding.Hex(requestDigest), rules.PackLockFingerprint, string.Empty),
                rules.PackLock, rules.Appearance, new[] { new FloorModel(floorId, 0, "Ground") },
                roomsByKey.Values.Select(item => item.Model).OrderBy(room => room.Id, StringComparer.Ordinal),
                entrance.Id, egress.Id,
                connections.OrderBy(connection => connection.Id, StringComparer.Ordinal),
                corridors.OrderBy(corridor => corridor.Id, StringComparer.Ordinal),
                doors.OrderBy(door => door.Id, StringComparer.Ordinal), schemaVersion: 2,
                geometryProfile: "simple-polygon-single-floor/v1", documentState: DungeonDocumentState.Validated);

            var diagnostics = DungeonValidator.Validate(document, allowDraftGenerationDigest: true);
            if (diagnostics.Count != 0)
            {
                var details = string.Join("; ", diagnostics.Select(item => item.Code + " @ " + item.Path));
                return Fail("generation.crypt-layout", "The deterministic Crypt layout failed strict validation: " + details);
            }
            return OperationResult<DungeonDocument>.Ok(document);
        }
        catch (Exception exception) when (exception is ArgumentException or OverflowException or FormatException or InvalidOperationException)
        {
            return Fail("generation.crypt-layout", "The deterministic Crypt layout could not be materialized: " + exception.GetType().Name);
        }
    }

    private static bool HasSupportedInputs(EffectiveDungeonRules? rules)
    {
        if (rules == null || !string.Equals(rules.DungeonTypeId, DungeonTypeId, StringComparison.Ordinal)
            || !string.Equals(rules.RulesRevision, PackRulesRevision, StringComparison.Ordinal)
            || !string.Equals(rules.PackLockFingerprint, PackLockFingerprint, StringComparison.Ordinal)
            || rules.PackLock.Count != 1
            || !string.Equals(rules.EntranceDefinitionId, EntranceDefinitionId, StringComparison.Ordinal)
            || !string.Equals(rules.ExitDefinitionId, ExitDefinitionId, StringComparison.Ordinal)
            || !string.Equals(rules.RoomDefinitionId, RoomDefinitionId, StringComparison.Ordinal)
            || !string.Equals(rules.DoorDefinitionId, DoorDefinitionId, StringComparison.Ordinal)
            || !HasPinnedAppearance(rules.Appearance))
            return false;
        var entry = rules.PackLock[0];
        return string.Equals(entry.PackId, PackId, StringComparison.Ordinal)
            && string.Equals(entry.Version, PackVersion, StringComparison.Ordinal)
            && string.Equals(entry.Sha256, PackSha256, StringComparison.Ordinal)
            && string.Equals(DeterministicEncoding.ComputePackLockFingerprint(rules.PackLock), PackLockFingerprint,
                StringComparison.Ordinal);
    }

    private static bool HasPinnedAppearance(MapAppearance? appearance) => appearance != null
        && string.Equals(appearance.StyleId, StyleId, StringComparison.Ordinal)
        && string.Equals(appearance.Background, "#eee8d5", StringComparison.Ordinal)
        && string.Equals(appearance.RoomFill, "#e1d4b5", StringComparison.Ordinal)
        && string.Equals(appearance.CorridorFill, "#d4c29a", StringComparison.Ordinal)
        && string.Equals(appearance.WallColor, "#2e281e", StringComparison.Ordinal)
        && string.Equals(appearance.DoorColor, "#9a542f", StringComparison.Ordinal)
        && string.Equals(appearance.LabelColor, "#33291f", StringComparison.Ordinal)
        && string.Equals(appearance.GridColor, "#c5b99e", StringComparison.Ordinal);

    private static PassageGeometry BuildPassage(PlannedRoom roomA, PlannedRoom roomB, int rotation)
    {
        var doorSegments = new Dictionary<string, (PointCm A, PointCm B)>(StringComparer.Ordinal);
        PolygonCm polygon;
        if (roomA.CenterY == roomB.CenterY)
        {
            var left = roomA.CenterX < roomB.CenterX ? roomA : roomB;
            var right = ReferenceEquals(left, roomA) ? roomB : roomA;
            var x0 = checked(left.CenterX + left.HalfWidth);
            var x1 = checked(right.CenterX - right.HalfWidth);
            var y0 = -PassageWidthCm / 2;
            var y1 = PassageWidthCm / 2;
            polygon = Rectangle(x0, y0, x1, y1);
            doorSegments.Add(left.Spec.Key, (new PointCm(x0, y0), new PointCm(x0, y1)));
            doorSegments.Add(right.Spec.Key, (new PointCm(x1, y0), new PointCm(x1, y1)));
        }
        else
        {
            var vault = roomA.Spec.Key.EndsWith("-vault", StringComparison.Ordinal) ? roomA : roomB;
            var host = ReferenceEquals(vault, roomA) ? roomB : roomA;
            var vaultIsNorth = vault.CenterY > host.CenterY;
            var hostY = vaultIsNorth ? checked(host.CenterY + host.HalfHeight) : checked(host.CenterY - host.HalfHeight);
            var vaultY = vaultIsNorth ? checked(vault.CenterY - vault.HalfHeight) : checked(vault.CenterY + vault.HalfHeight);
            var y0 = Math.Min(hostY, vaultY);
            var y1 = Math.Max(hostY, vaultY);
            var x0 = checked(host.CenterX - PassageWidthCm / 2);
            var x1 = checked(host.CenterX + PassageWidthCm / 2);
            polygon = Rectangle(x0, y0, x1, y1);
            doorSegments.Add(host.Spec.Key, (new PointCm(x0, hostY), new PointCm(x1, hostY)));
            doorSegments.Add(vault.Spec.Key, (new PointCm(x0, vaultY), new PointCm(x1, vaultY)));
        }

        var rotatedDoors = doorSegments.ToDictionary(pair => pair.Key,
            pair => SortPoints(Rotate(pair.Value.A, rotation), Rotate(pair.Value.B, rotation)), StringComparer.Ordinal);
        return new PassageGeometry(Rotate(polygon, rotation), rotatedDoors);
    }

    private static (PointCm A, PointCm B) SortPoints(PointCm first, PointCm second) =>
        first.CompareTo(second) <= 0 ? (first, second) : (second, first);

    private static PolygonCm Rectangle(int minX, int minY, int maxX, int maxY) => PolygonGeometry.Normalize(new[]
    {
        new PointCm(minX, minY), new PointCm(maxX, minY), new PointCm(maxX, maxY), new PointCm(minX, maxY)
    });

    private static PolygonCm Rotate(PolygonCm polygon, int quarterTurns) =>
        PolygonGeometry.Normalize(polygon.Vertices.Select(point => Rotate(point, quarterTurns)));

    private static PointCm Rotate(PointCm point, int quarterTurns)
    {
        var x = point.X;
        var y = point.Y;
        for (var turn = 0; turn < quarterTurns; turn++)
            (x, y) = (checked(-y), x);
        return new PointCm(x, y);
    }

    private static int Draw(byte[] requestDigest, string key, int bound)
    {
        if (bound is not (2 or 4)) throw new ArgumentOutOfRangeException(nameof(bound));
        var digest = DeterministicEncoding.Hash(DeterministicEncoding.Utf8("studio-crypt-draw/v1"),
            requestDigest, DeterministicEncoding.Utf8(key));
        return digest[0] % bound;
    }

    private static string EdgeSortKey(string first, string second) =>
        string.CompareOrdinal(first, second) <= 0 ? first + "\0" + second : second + "\0" + first;

    private static OperationResult<DungeonDocument> Fail(string code, string message) =>
        OperationResult<DungeonDocument>.Fail(new Diagnostic(code, "generation", message));
}
