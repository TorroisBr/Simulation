using System.Globalization;
using System.IO;
using System.Text.Json;
using Dungeon.Core;

namespace Dungeon.ProjectFiles;

public sealed class LoadedCorePack
{
    public EffectiveDungeonRules Rules { get; }
    public string PackHash { get; }
    public LoadedCorePack(EffectiveDungeonRules rules, string packHash) { Rules = rules; PackHash = packHash; }
}

public static class ContentPackLoader
{
    private static readonly JsonDocumentOptions Options = new() { MaxDepth = 32, AllowTrailingCommas = false, CommentHandling = JsonCommentHandling.Disallow };
    private const string PackId = "org.simulation.core";
    private const string PackVersion = "1.0.0";
    private const string DungeonTypeId = "org.simulation.core:dungeon-type/classic";
    private const string StyleId = "org.simulation.core:style/classic";

    public static OperationResult<LoadedCorePack> LoadBuiltInDirectory(string directory)
    {
        try
        {
            var root = Path.GetFullPath(directory);
            var manifestPath = Path.Combine(root, "manifest.json");
            var manifest = ReadCapped(manifestPath, 1024 * 1024);
            using var manifestJson = JsonDocument.Parse(manifest, Options);
            var m = Props(manifestJson.RootElement, "manifest", "format", "schemaVersion", "packId", "version", "compatibleContentApi", "dependencies", "files");
            Require(Text(m, "format") == "dungeon.studio.pack", "Unsupported pack format.");
            Require(Int(m, "schemaVersion") == 1 && Int(m, "compatibleContentApi") == 1, "Unsupported content pack schema/API.");
            Require(Text(m, "packId") == PackId && Text(m, "version") == PackVersion, "Bundled core pack identity does not match the approved identity.");
            Require(Array(m["dependencies"], "manifest.dependencies").Length == 0, "Slice 1 built-in pack must not declare dependencies.");
            var files = Array(m["files"], "manifest.files");
            Require(files.Length == 1, "Slice 1 core pack requires exactly one payload.");
            var file = Props(files[0], "manifest.files[]", "path", "kind", "sha256");
            var relativePath = Text(file, "path");
            var kind = Text(file, "kind");
            var expectedHash = Text(file, "sha256");
            Require(relativePath == "core.json" && kind == "definitions-v1", "Built-in pack payload path or kind is unsupported.");
            Require(IsLowerHex(expectedHash, 64), "Built-in payload hash must be lowercase SHA-256.");
            var payloadPath = Path.GetFullPath(Path.Combine(root, relativePath));
            Require(payloadPath.StartsWith(root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase), "Pack payload escapes the selected folder.");
            var payload = ReadCapped(payloadPath, 4 * 1024 * 1024);
            Require(DeterministicEncoding.Hex(DeterministicEncoding.HashRaw(payload)) == expectedHash, "Built-in payload hash mismatch.");

            var packHash = ComputePackHash(manifest, relativePath, kind, payload);
            var lockEntries = new[] { new PackLockEntry(PackId, PackVersion, packHash) };
            var lockFingerprint = DeterministicEncoding.ComputePackLockFingerprint(lockEntries);
            using var payloadJson = JsonDocument.Parse(payload, Options);
            var p = Props(payloadJson.RootElement, "core", "format", "schemaVersion", "packId", "version", "definitions");
            Require(Text(p, "format") == "dungeon.studio.definitions" && Int(p, "schemaVersion") == 1, "Unsupported definitions payload.");
            Require(Text(p, "packId") == PackId && Text(p, "version") == PackVersion, "Payload identity does not match manifest.");
            var defs = Props(p["definitions"], "core.definitions", "dungeonTypes", "roomDefinitions", "doorDefinitions", "styles");
            var type = Single( Array(defs["dungeonTypes"], "dungeonTypes"), "dungeonTypes");
            var t = Props(type, "dungeonTypes[]", "id", "generatorId", "generatorVersion", "rulesRevision", "minSpineRooms", "maxSpineRooms", "spineSpacingCm", "leafOffsetCm", "halfDimensionsCm", "passageWidthCm", "roomDefinitions", "doorDefinitionId", "styleId");
            Require(Text(t, "id") == DungeonTypeId && Text(t, "generatorId") == DungeonCombGenerator.GeneratorId
                && Int(t, "generatorVersion") == DungeonCombGenerator.GeneratorVersion && Text(t, "rulesRevision") == "studio.comb/v1",
                "Built-in dungeon type identity is not supported by this generator.");
            Require(Int(t, "minSpineRooms") == 4 && Int(t, "maxSpineRooms") == 6 && Int(t, "spineSpacingCm") == 2000
                && Int(t, "leafOffsetCm") == 1800 && Int(t, "passageWidthCm") == 200,
                "Built-in generator rule values do not match studio.comb/v1.");
            var dimensions = Array(t["halfDimensionsCm"], "dungeonTypes[].halfDimensionsCm");
            Require(dimensions.Length == 3 && IntValue(dimensions[0], "halfDimensionsCm[]") == 300
                && IntValue(dimensions[1], "halfDimensionsCm[]") == 400 && IntValue(dimensions[2], "halfDimensionsCm[]") == 500,
                "Built-in room dimensions do not match studio.comb/v1.");
            var roomRefs = Props(t["roomDefinitions"], "dungeonTypes[].roomDefinitions", "entrance", "exit", "generic");
            var entranceId = Text(roomRefs, "entrance"); var exitId = Text(roomRefs, "exit"); var roomId = Text(roomRefs, "generic");
            Require(Text(t, "styleId") == StyleId, "Built-in style reference is unsupported.");
            var roomDefinitions = Array(defs["roomDefinitions"], "roomDefinitions").Select(item =>
            {
                var r = Props(item, "roomDefinitions[]", "id", "label", "tags");
                return (Id: Text(r, "id"), Label: Text(r, "label"), Tags: Array(r["tags"], "roomDefinitions[].tags").Select(value => StringValue(value, "tags[]")).ToArray());
            }).ToDictionary(item => item.Id, StringComparer.Ordinal);
            Require(roomDefinitions.Count == 3 && roomDefinitions.ContainsKey(entranceId) && roomDefinitions.ContainsKey(exitId) && roomDefinitions.ContainsKey(roomId),
                "Core pack room definitions are missing, duplicated or ambiguous.");
            var door = Single(Array(defs["doorDefinitions"], "doorDefinitions"), "doorDefinitions");
            var d = Props(door, "doorDefinitions[]", "id", "widthCm");
            Require(Text(d, "id") == Text(t, "doorDefinitionId") && Int(d, "widthCm") == 200, "Standard door definition is incompatible.");
            var style = Single(Array(defs["styles"], "styles"), "styles");
            var s = Props(style, "styles[]", "id", "background", "roomFill", "corridorFill", "wallColor", "doorColor", "labelColor", "gridColor");
            Require(Text(s, "id") == StyleId, "Core map style id is invalid.");
            var appearance = new MapAppearance(StyleId, Text(s, "background"), Text(s, "roomFill"), Text(s, "corridorFill"),
                Text(s, "wallColor"), Text(s, "doorColor"), Text(s, "labelColor"), Text(s, "gridColor"));
            var entrance = roomDefinitions[entranceId]; var exit = roomDefinitions[exitId]; var generic = roomDefinitions[roomId];
            var rules = new EffectiveDungeonRules(DungeonTypeId, Text(t, "rulesRevision"), lockFingerprint, lockEntries,
                appearance, entrance.Label, exit.Label, generic.Label, entrance.Tags, exit.Tags, generic.Tags,
                entranceId, exitId, roomId, Text(d, "id"));
            return OperationResult<LoadedCorePack>.Ok(new LoadedCorePack(rules, packHash));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or FormatException or ArgumentException or OverflowException)
        {
            return OperationResult<LoadedCorePack>.Fail(new Diagnostic("pack.invalid", "content/core", ex.Message));
        }
    }

    public static string ComputePackHash(byte[] exactManifestBytes, string path, string kind, byte[] payloadBytes)
    {
        var fields = new[] { DeterministicEncoding.Utf8("studio-pack/v1"), exactManifestBytes,
            DeterministicEncoding.Utf8(path), DeterministicEncoding.Utf8(kind), payloadBytes };
        return DeterministicEncoding.Hex(DeterministicEncoding.Hash(fields));
    }

    private static byte[] ReadCapped(string path, int limit)
    { var info = new FileInfo(path); if (!info.Exists || info.Length > limit) throw new InvalidDataException("Pack file is missing or exceeds its size limit: " + path); return File.ReadAllBytes(path); }
    private static JsonElement[] Array(JsonElement e, string path) { if (e.ValueKind != JsonValueKind.Array) throw new InvalidDataException(path + " must be an array."); return e.EnumerateArray().ToArray(); }
    private static JsonElement Single(JsonElement[] values, string path) { Require(values.Length == 1, path + " must contain exactly one record in Slice 1."); return values[0]; }
    private static Dictionary<string, JsonElement> Props(JsonElement e, string path, params string[] names)
    {
        if (e.ValueKind != JsonValueKind.Object) throw new InvalidDataException(path + " must be an object.");
        var expected = new HashSet<string>(names, StringComparer.Ordinal); var result = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var property in e.EnumerateObject())
        {
            if (!expected.Contains(property.Name)) throw new InvalidDataException(path + " contains unsupported field " + property.Name + ".");
            if (!result.TryAdd(property.Name, property.Value)) throw new InvalidDataException(path + " contains duplicate field " + property.Name + ".");
        }
        foreach (var name in names) if (!result.ContainsKey(name)) throw new InvalidDataException(path + " is missing field " + name + ".");
        return result;
    }
    private static string Text(Dictionary<string, JsonElement> p, string name) => StringValue(p[name], name);
    private static string StringValue(JsonElement e, string path) => e.ValueKind == JsonValueKind.String ? e.GetString() ?? throw new InvalidDataException(path + " cannot be null.") : throw new InvalidDataException(path + " must be a string.");
    private static int Int(Dictionary<string, JsonElement> p, string name) => IntValue(p[name], name);
    private static int IntValue(JsonElement e, string path) => e.ValueKind == JsonValueKind.Number && e.TryGetInt32(out var value) && e.GetRawText() == value.ToString(CultureInfo.InvariantCulture) ? value : throw new InvalidDataException(path + " must be an integer.");
    private static bool IsLowerHex(string value, int length) => value.Length == length && value.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
}
