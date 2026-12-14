using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Dungeon.Core;

public static class DeterministicEncoding
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public static byte[] Utf8(string value) => StrictUtf8.GetBytes(value);
    public static byte[] Int32(int value) { var bytes = new byte[4]; BinaryPrimitives.WriteInt32BigEndian(bytes, value); return bytes; }
    public static byte[] Int64(long value) { var bytes = new byte[8]; BinaryPrimitives.WriteInt64BigEndian(bytes, value); return bytes; }
    public static byte[] UInt32(uint value) { var bytes = new byte[4]; BinaryPrimitives.WriteUInt32BigEndian(bytes, value); return bytes; }

    public static byte[] Frame(params byte[][] fields)
    {
        var length = 0L;
        foreach (var field in fields) length += 4L + field.Length;
        if (length > int.MaxValue) throw new ArgumentOutOfRangeException(nameof(fields));
        var result = new byte[(int)length];
        var offset = 0;
        foreach (var field in fields)
        {
            BinaryPrimitives.WriteUInt32BigEndian(result.AsSpan(offset, 4), checked((uint)field.Length));
            offset += 4;
            Buffer.BlockCopy(field, 0, result, offset, field.Length);
            offset += field.Length;
        }
        return result;
    }

    public static byte[] FrameText(params string[] fields) => Frame(fields.Select(Utf8).ToArray());
    public static byte[] Hash(params byte[][] fields)
    {
        using var sha = SHA256.Create();
        return sha.ComputeHash(Frame(fields));
    }
    public static byte[] HashRaw(byte[] bytes)
    {
        using var sha = SHA256.Create();
        return sha.ComputeHash(bytes);
    }
    public static string Hex(byte[] bytes)
    {
        const string digits = "0123456789abcdef";
        var chars = new char[bytes.Length * 2];
        for (var i = 0; i < bytes.Length; i++) { chars[i * 2] = digits[bytes[i] >> 4]; chars[i * 2 + 1] = digits[bytes[i] & 0x0f]; }
        return new string(chars);
    }

    public static byte[] ParseLowerHex(string value, int byteCount)
    {
        if (value.Length != byteCount * 2 || value.Any(c => !(c is >= '0' and <= '9' or >= 'a' and <= 'f')))
            throw new FormatException("Expected lowercase hexadecimal digest.");
        var bytes = new byte[byteCount];
        for (var i = 0; i < bytes.Length; i++) bytes[i] = checked((byte)((HexNibble(value[i * 2]) << 4) | HexNibble(value[i * 2 + 1])));
        return bytes;
    }

    private static int HexNibble(char value) => value <= '9' ? value - '0' : value - 'a' + 10;

    public static int CompareUtf8Ordinal(string left, string right)
    {
        var a = Utf8(left); var b = Utf8(right);
        var count = Math.Min(a.Length, b.Length);
        for (var i = 0; i < count; i++) { var comparison = a[i].CompareTo(b[i]); if (comparison != 0) return comparison; }
        return a.Length.CompareTo(b.Length);
    }

    public static string DeriveMemberId(byte[] requestDigest, string kind, byte[] memberKey) =>
        kind + "-v1-" + Hex(Hash(Utf8("studio-member/v1"), requestDigest, Utf8(kind), memberKey));

    public static byte[] EdgeKey(string firstRoomKey, string secondRoomKey)
    {
        var low = CompareUtf8Ordinal(firstRoomKey, secondRoomKey) <= 0 ? firstRoomKey : secondRoomKey;
        var high = string.Equals(low, firstRoomKey, StringComparison.Ordinal) ? secondRoomKey : firstRoomKey;
        return Frame(Utf8("studio-edge/v1"), Utf8(low), Utf8(high));
    }

    public static string DeriveEdgeId(byte[] requestDigest, string kind, string firstRoomKey, string secondRoomKey) =>
        DeriveMemberId(requestDigest, kind, EdgeKey(firstRoomKey, secondRoomKey));

    public static string DeriveDoorId(byte[] requestDigest, string firstRoomKey, string secondRoomKey, string owningRoomKey)
    {
        var doorKey = Frame(Utf8("studio-door/v1"), EdgeKey(firstRoomKey, secondRoomKey), Utf8(owningRoomKey));
        return DeriveMemberId(requestDigest, "door", doorKey);
    }

    public static string ComputePackLockFingerprint(IEnumerable<PackLockEntry> entries)
    {
        var fields = new List<byte[]> { Utf8("studio-lock/v1") };
        foreach (var entry in entries.OrderBy(item => item.PackId, StringComparer.Ordinal))
        {
            fields.Add(Utf8(entry.PackId)); fields.Add(Utf8(entry.Version)); fields.Add(Utf8(entry.Sha256));
        }
        return Hex(Hash(fields.ToArray()));
    }
}

public sealed class EffectiveDungeonRules
{
    public string DungeonTypeId { get; }
    public string RulesRevision { get; }
    public string PackLockFingerprint { get; }
    public IReadOnlyList<PackLockEntry> PackLock { get; }
    public MapAppearance Appearance { get; }
    public string EntranceLabel { get; }
    public string ExitLabel { get; }
    public string RoomLabel { get; }
    public IReadOnlyList<string> EntranceTags { get; }
    public IReadOnlyList<string> ExitTags { get; }
    public IReadOnlyList<string> RoomTags { get; }
    public string EntranceDefinitionId { get; }
    public string ExitDefinitionId { get; }
    public string RoomDefinitionId { get; }
    public string DoorDefinitionId { get; }
    public EffectiveDungeonRules(string dungeonTypeId, string rulesRevision, string packLockFingerprint,
        IEnumerable<PackLockEntry> packLock, MapAppearance appearance, string entranceLabel, string exitLabel,
        string roomLabel, IEnumerable<string> entranceTags, IEnumerable<string> exitTags, IEnumerable<string> roomTags,
        string entranceDefinitionId, string exitDefinitionId, string roomDefinitionId, string doorDefinitionId)
    {
        DungeonTypeId = dungeonTypeId; RulesRevision = rulesRevision; PackLockFingerprint = packLockFingerprint;
        PackLock = Array.AsReadOnly(packLock.ToArray()); Appearance = appearance; EntranceLabel = entranceLabel;
        ExitLabel = exitLabel; RoomLabel = roomLabel;
        EntranceTags = Array.AsReadOnly(entranceTags.OrderBy(tag => tag, StringComparer.Ordinal).ToArray());
        ExitTags = Array.AsReadOnly(exitTags.OrderBy(tag => tag, StringComparer.Ordinal).ToArray());
        RoomTags = Array.AsReadOnly(roomTags.OrderBy(tag => tag, StringComparer.Ordinal).ToArray());
        EntranceDefinitionId = entranceDefinitionId;
        ExitDefinitionId = exitDefinitionId; RoomDefinitionId = roomDefinitionId; DoorDefinitionId = doorDefinitionId;
    }
}

public static class DungeonCombGenerator
{
    public const string GeneratorId = "studio.comb";
    public const int GeneratorVersion = 1;
    public const int MinSpineRooms = 4;
    public const int MaxSpineRooms = 6;
    public const int SpineSpacingCm = 2_000;
    public const int LeafOffsetCm = 1_800;
    private static readonly int[] HalfDimensions = { 300, 400, 500 };

    public static string ComputeRulesDigest(EffectiveDungeonRules rules)
    {
        var values = new[] { MinSpineRooms, MaxSpineRooms, SpineSpacingCm, LeafOffsetCm, 300, 400, 500, DocumentLimits.MinimumPassageWidthCm };
        var fields = new List<byte[]> { DeterministicEncoding.Utf8("studio-rules/v1"), DeterministicEncoding.Utf8(rules.DungeonTypeId), DeterministicEncoding.Utf8(rules.RulesRevision) };
        fields.AddRange(values.Select(DeterministicEncoding.Int32));
        return DeterministicEncoding.Hex(DeterministicEncoding.Hash(fields.ToArray()));
    }

    public static OperationResult<DungeonDocument> Generate(long seed, EffectiveDungeonRules rules)
    {
        try
        {
            var rulesDigest = DeterministicEncoding.ParseLowerHex(ComputeRulesDigest(rules), 32);
            var lockDigest = DeterministicEncoding.ParseLowerHex(rules.PackLockFingerprint, 32);
            var requestDigest = DeterministicEncoding.Hash(
                DeterministicEncoding.Utf8("studio-request/v1"),
                DeterministicEncoding.Utf8(GeneratorId), DeterministicEncoding.Int32(GeneratorVersion),
                DeterministicEncoding.Utf8(rules.DungeonTypeId), DeterministicEncoding.Utf8(rules.RulesRevision),
                rulesDigest, lockDigest, DeterministicEncoding.Int64(seed));

            var spineCount = MinSpineRooms + (int)Draw(requestDigest, "spine/count", 3);
            var enabled = new bool[spineCount - 1];
            var sides = new bool[spineCount - 1];
            for (var slot = 0; slot < enabled.Length; slot++)
            {
                var index = Slot(slot);
                enabled[slot] = Draw(requestDigest, $"leaf/{index}/enabled", 2) == 1;
                if (enabled[slot]) sides[slot] = Draw(requestDigest, $"leaf/{index}/side", 2) == 0;
            }
            if (!enabled.Any(value => value))
            {
                enabled[0] = true;
                sides[0] = Draw(requestDigest, "leaf/0000/side", 2) == 0;
            }

            var keys = new List<string>();
            for (var i = 0; i < spineCount; i++) keys.Add("spine/" + Slot(i));
            for (var slot = 0; slot < enabled.Length; slot++) if (enabled[slot]) keys.Add("leaf/" + Slot(slot));

            var dimensions = new Dictionary<string, (int W, int H)>(StringComparer.Ordinal);
            foreach (var key in keys)
            {
                dimensions.Add(key, (HalfDimensions[Draw(requestDigest, $"room/{key}/half-width", 3)],
                    HalfDimensions[Draw(requestDigest, $"room/{key}/half-height", 3)]));
            }

            var projectId = DeterministicEncoding.DeriveMemberId(requestDigest, "project", DeterministicEncoding.Utf8("root"));
            var floorId = DeterministicEncoding.DeriveMemberId(requestDigest, "floor", DeterministicEncoding.Utf8("floor/0000"));
            var roomsByKey = new Dictionary<string, RoomModel>(StringComparer.Ordinal);
            for (var i = 0; i < spineCount; i++)
            {
                var key = "spine/" + Slot(i);
                var role = i == 0 ? RoomRole.Entrance : i == spineCount - 1 ? RoomRole.Exit : RoomRole.Room;
                var id = DeterministicEncoding.DeriveMemberId(requestDigest, "room", DeterministicEncoding.Utf8(key));
                var d = dimensions[key];
                var x = checked(i * SpineSpacingCm);
                var label = role == RoomRole.Entrance ? rules.EntranceLabel : role == RoomRole.Exit ? rules.ExitLabel : rules.RoomLabel;
                var definition = role == RoomRole.Entrance ? rules.EntranceDefinitionId : role == RoomRole.Exit ? rules.ExitDefinitionId : rules.RoomDefinitionId;
                roomsByKey.Add(key, new RoomModel(id, floorId, Rectangle(x - d.W, -d.H, x + d.W, d.H), role, null,
                    definition, new RoomContent(label, role == RoomRole.Entrance ? rules.EntranceTags : role == RoomRole.Exit ? rules.ExitTags : rules.RoomTags), null));
            }
            for (var slot = 0; slot < enabled.Length; slot++)
            {
                if (!enabled[slot]) continue;
                var key = "leaf/" + Slot(slot);
                var parentKey = "spine/" + Slot(slot);
                var id = DeterministicEncoding.DeriveMemberId(requestDigest, "room", DeterministicEncoding.Utf8(key));
                var d = dimensions[key];
                var y = sides[slot] ? LeafOffsetCm : -LeafOffsetCm;
                roomsByKey.Add(key, new RoomModel(id, floorId, Rectangle(slot * SpineSpacingCm - d.W, y - d.H,
                    slot * SpineSpacingCm + d.W, y + d.H), RoomRole.Room, roomsByKey[parentKey].Id, rules.RoomDefinitionId,
                    new RoomContent(rules.RoomLabel, rules.RoomTags), null));
            }

            var edgeKeys = new List<(string A, string B)>();
            for (var i = 0; i < spineCount - 1; i++) edgeKeys.Add(("spine/" + Slot(i), "spine/" + Slot(i + 1)));
            for (var slot = 0; slot < enabled.Length; slot++) if (enabled[slot]) edgeKeys.Add(("spine/" + Slot(slot), "leaf/" + Slot(slot)));

            var connections = new List<ConnectionModel>();
            var corridors = new List<CorridorModel>();
            var doors = new List<DoorModel>();
            foreach (var edge in edgeKeys)
            {
                var a = roomsByKey[edge.A]; var b = roomsByKey[edge.B];
                var edgeId = DeterministicEncoding.DeriveEdgeId(requestDigest, "connection", edge.A, edge.B);
                var corridorId = DeterministicEncoding.DeriveEdgeId(requestDigest, "corridor", edge.A, edge.B);
                var from = DeterministicEncoding.CompareUtf8Ordinal(a.Id, b.Id) <= 0 ? a.Id : b.Id;
                var to = from == a.Id ? b.Id : a.Id;
                connections.Add(new ConnectionModel(edgeId, from, to));

                var polygon = BuildCorridor(edge.A, edge.B, roomsByKey);
                var start = new PointCm((polygon.DoorA.Item1.X + polygon.DoorA.Item2.X) / 2,
                    (polygon.DoorA.Item1.Y + polygon.DoorA.Item2.Y) / 2);
                var end = new PointCm((polygon.DoorB.Item1.X + polygon.DoorB.Item2.X) / 2,
                    (polygon.DoorB.Item1.Y + polygon.DoorB.Item2.Y) / 2);
                var centerLine = a.Id == from ? new[] { start, end } : new[] { end, start };
                corridors.Add(new CorridorModel(corridorId, edgeId, floorId, polygon.Polygon,
                    CorridorRoute.Automatic(centerLine.Skip(1).Take(centerLine.Length - 2))));
                doors.Add(new DoorModel(DeterministicEncoding.DeriveDoorId(requestDigest, edge.A, edge.B, edge.A), a.Id,
                    corridorId, floorId, polygon.DoorA.Item1, polygon.DoorA.Item2, rules.DoorDefinitionId));
                doors.Add(new DoorModel(DeterministicEncoding.DeriveDoorId(requestDigest, edge.A, edge.B, edge.B), b.Id,
                    corridorId, floorId, polygon.DoorB.Item1, polygon.DoorB.Item2, rules.DoorDefinitionId));
            }

            var rooms = roomsByKey.Values.OrderBy(room => room.Id, StringComparer.Ordinal).ToArray();
            var entryId = roomsByKey["spine/0000"].Id;
            var exitId = roomsByKey["spine/" + Slot(spineCount - 1)].Id;
            var doc = new DungeonDocument(projectId, "Dungeon Seed " + seed.ToString(CultureInfo.InvariantCulture),
                new GenerationOrigin(GeneratorId, GeneratorVersion, rules.RulesRevision, rules.DungeonTypeId, seed,
                    DeterministicEncoding.Hex(requestDigest), rules.PackLockFingerprint, string.Empty),
                rules.PackLock, rules.Appearance, new[] { new FloorModel(floorId, 0, "Ground") }, rooms, entryId, exitId,
                connections.OrderBy(c => c.Id, StringComparer.Ordinal), corridors.OrderBy(c => c.Id, StringComparer.Ordinal),
                doors.OrderBy(d => d.Id, StringComparer.Ordinal));
            var diagnostics = DungeonValidator.Validate(doc, allowDraftGenerationDigest: true);
            return diagnostics.Count == 0 ? OperationResult<DungeonDocument>.Ok(doc) : OperationResult<DungeonDocument>.Fail(diagnostics);
        }
        catch (Exception ex) when (ex is ArgumentException or OverflowException or FormatException or InvalidOperationException)
        {
            return OperationResult<DungeonDocument>.Fail(new Diagnostic("generation.failed", "", ex.Message));
        }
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

    private static string Slot(int value) => value.ToString("D4", CultureInfo.InvariantCulture);
    private static PolygonCm Rectangle(int minX, int minY, int maxX, int maxY) => new(new[]
    {
        new PointCm(minX, minY), new PointCm(maxX, minY), new PointCm(maxX, maxY), new PointCm(minX, maxY)
    });

    private static (PolygonCm Polygon, (PointCm, PointCm) DoorA, (PointCm, PointCm) DoorB) BuildCorridor(
        string keyA, string keyB, IReadOnlyDictionary<string, RoomModel> rooms)
    {
        var a = rooms[keyA]; var b = rooms[keyB];
        var boundsA = Bounds(a.Polygon); var boundsB = Bounds(b.Polygon);
        var isSpineEdge = keyA.StartsWith("spine/", StringComparison.Ordinal) && keyB.StartsWith("spine/", StringComparison.Ordinal);
        if (isSpineEdge)
        {
            var left = boundsA.MinX < boundsB.MinX ? (a, boundsA) : (b, boundsB);
            var right = boundsA.MinX < boundsB.MinX ? (b, boundsB) : (a, boundsA);
            var y0 = -DocumentLimits.MinimumPassageWidthCm / 2; var y1 = DocumentLimits.MinimumPassageWidthCm / 2;
            return (Rectangle(left.Item2.MaxX, y0, right.Item2.MinX, y1),
                (new PointCm(left.Item2.MaxX, y0), new PointCm(left.Item2.MaxX, y1)),
                (new PointCm(right.Item2.MinX, y0), new PointCm(right.Item2.MinX, y1)));
        }

        var leafKey = keyA.StartsWith("leaf/", StringComparison.Ordinal) ? keyA : keyB;
        var spineKey = leafKey == keyA ? keyB : keyA;
        var slot = int.Parse(leafKey.Substring("leaf/".Length), CultureInfo.InvariantCulture);
        var north = Bounds(rooms[leafKey].Polygon).MinY > Bounds(rooms[spineKey].Polygon).MinY;
        var x0 = slot * SpineSpacingCm - DocumentLimits.MinimumPassageWidthCm / 2;
        var x1 = slot * SpineSpacingCm + DocumentLimits.MinimumPassageWidthCm / 2;
        var spineBounds = Bounds(rooms[spineKey].Polygon); var leafBounds = Bounds(rooms[leafKey].Polygon);
        var spineDoorY = north ? spineBounds.MaxY : spineBounds.MinY;
        var leafDoorY = north ? leafBounds.MinY : leafBounds.MaxY;
        var polygon = north ? Rectangle(x0, spineDoorY, x1, leafDoorY) : Rectangle(x0, leafDoorY, x1, spineDoorY);
        var spineDoor = (new PointCm(x0, spineDoorY), new PointCm(x1, spineDoorY));
        var leafDoor = (new PointCm(x0, leafDoorY), new PointCm(x1, leafDoorY));
        return leafKey == keyA ? (polygon, leafDoor, spineDoor) : (polygon, spineDoor, leafDoor);
    }

    private readonly struct RectBounds
    {
        public int MinX { get; } public int MinY { get; } public int MaxX { get; } public int MaxY { get; }
        public RectBounds(int minX, int minY, int maxX, int maxY) { MinX = minX; MinY = minY; MaxX = maxX; MaxY = maxY; }
    }
    private static RectBounds Bounds(PolygonCm polygon) => new(polygon.Vertices.Min(p => p.X), polygon.Vertices.Min(p => p.Y),
        polygon.Vertices.Max(p => p.X), polygon.Vertices.Max(p => p.Y));
}
