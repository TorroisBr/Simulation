using System.Globalization;
using System.Text;
using System.Text.Json;
using Dungeon.Core;

namespace Dungeon.ProjectFiles;

public sealed class ProjectJsonCodec : IEditorDocumentCanonicalizer
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private static readonly JsonDocumentOptions JsonOptions = new() { MaxDepth = 32, AllowTrailingCommas = false, CommentHandling = JsonCommentHandling.Disallow };

    public byte[] WriteCanonical(DungeonDocument document)
    {
        var errors = DungeonValidator.Validate(document);
        if (errors.Count != 0) throw new InvalidDataException(string.Join(Environment.NewLine, errors));
        return StrictUtf8.GetBytes(WriteCore(document, includeOrigin: true, includeTitle: true));
    }

    /// <summary>Writes a structurally safe schema-5 Draft for Dungeon Studio authoring only.</summary>
    public byte[] WriteAuthoringDocument(DungeonDocument document)
    {
        var errors = DungeonValidator.ValidateForAuthoring(document);
        if (errors.Count != 0) throw new InvalidDataException(string.Join(Environment.NewLine, errors));
        return StrictUtf8.GetBytes(WriteCore(document, includeOrigin: true, includeTitle: true));
    }

    public byte[] WriteForEditor(DungeonDocument document) =>
        document.SchemaVersion >= 5 && document.DocumentState == DungeonDocumentState.Draft
            ? WriteAuthoringDocument(document)
            : WriteCanonical(document);

    public string ComputeGenerationResultDigest(DungeonDocument document) =>
        DeterministicEncoding.Hex(DeterministicEncoding.HashRaw(StrictUtf8.GetBytes(WriteCore(document, includeOrigin: false, includeTitle: false))));

    public DungeonDocument FinalizeGeneration(DungeonDocument draft) =>
        draft.WithOrigin(draft.Origin.WithResultDigest(ComputeGenerationResultDigest(draft)));

    public OperationResult<DungeonDocument> ReadAndValidate(byte[] bytes)
    {
        if (bytes.Length > DocumentLimits.MaxProjectBytes)
            return OperationResult<DungeonDocument>.Fail(new Diagnostic("project.size", "", "Project exceeds the 4 MiB limit."));
        try
        {
            _ = StrictUtf8.GetString(bytes);
            using var json = JsonDocument.Parse(bytes, JsonOptions);
            var document = ParseDocument(json.RootElement);
            if (document.SchemaVersion == 6)
                return OperationResult<DungeonDocument>.Fail(new Diagnostic("version.consumer-unsupported", "schemaVersion", "Schema 6 requires explicit consumer support."));
            var diagnostics = DungeonValidator.Validate(document);
            return diagnostics.Count == 0 ? OperationResult<DungeonDocument>.Ok(document) : OperationResult<DungeonDocument>.Fail(diagnostics);
        }
        catch (Exception ex) when (ex is JsonException or DecoderFallbackException or FormatException or InvalidDataException or InvalidOperationException or OverflowException or ArgumentException)
        {
            return OperationResult<DungeonDocument>.Fail(new Diagnostic("project.invalid", "", ex.Message));
        }
    }

    /// <summary>Reads schema-5 Drafts into the Studio editor; strict consumers must use ReadAndValidate.</summary>
    public OperationResult<DungeonDocument> ReadForAuthoring(byte[] bytes)
    {
        if (bytes.Length > DocumentLimits.MaxProjectBytes)
            return OperationResult<DungeonDocument>.Fail(new Diagnostic("project.size", "", "Project exceeds the 4 MiB limit."));
        try
        {
            _ = StrictUtf8.GetString(bytes);
            using var json = JsonDocument.Parse(bytes, JsonOptions);
            var document = ParseDocument(json.RootElement);
            var diagnostics = DungeonValidator.ValidateForAuthoring(document);
            return diagnostics.Count == 0 ? OperationResult<DungeonDocument>.Ok(document) : OperationResult<DungeonDocument>.Fail(diagnostics);
        }
        catch (Exception ex) when (ex is JsonException or DecoderFallbackException or FormatException or InvalidDataException or InvalidOperationException or OverflowException or ArgumentException)
        {
            return OperationResult<DungeonDocument>.Fail(new Diagnostic("project.invalid", "", ex.Message));
        }
    }

    private static string WriteCore(DungeonDocument document, bool includeOrigin, bool includeTitle)
    {
        var b = new StringBuilder(4096);
        b.Append('{');
        Name(b, "format"); String(b, document.Format); b.Append(',');
        Name(b, "schemaVersion"); Number(b, document.SchemaVersion); b.Append(',');
        Name(b, "geometryProfile"); String(b, document.GeometryProfile); b.Append(',');
        if (document.SchemaVersion >= 2)
        {
            Name(b, "documentState"); String(b, DocumentStateToken(document.DocumentState)); b.Append(',');
        }
        Name(b, "projectId"); String(b, document.ProjectId); b.Append(',');
        if (includeTitle) { Name(b, "title"); String(b, document.Title); b.Append(','); }
        if (includeOrigin) { Name(b, "origin"); WriteOrigin(b, document.Origin); b.Append(','); }
        Name(b, "packLock"); Array(b, document.PackLock.OrderBy(item => item.PackId, StringComparer.Ordinal), WritePackLock); b.Append(',');
        Name(b, "appearance"); WriteAppearance(b, document.Appearance); b.Append(',');
        Name(b, "floors"); Array(b, document.Floors.OrderBy(item => item.Id, StringComparer.Ordinal), WriteFloor); b.Append(',');
        Name(b, "rooms"); Array(b, document.Rooms.OrderBy(item => item.Id, StringComparer.Ordinal), WriteRoom); b.Append(',');
        Name(b, "entryRoomId"); String(b, document.EntryRoomId); b.Append(',');
        Name(b, "exitRoomId"); String(b, document.ExitRoomId); b.Append(',');
        Name(b, "connections"); Array(b, document.Connections.OrderBy(item => item.Id, StringComparer.Ordinal), WriteConnection); b.Append(',');
        Name(b, "corridors"); Array(b, document.Corridors.OrderBy(item => item.Id, StringComparer.Ordinal),
            (builder, item) => WriteCorridor(builder, item, document.SchemaVersion >= 3, document.SchemaVersion)); b.Append(',');
        Name(b, "doors"); Array(b, document.Doors.OrderBy(item => item.Id, StringComparer.Ordinal), WriteDoor);
        if (document.SchemaVersion >= 6)
        {
            b.Append(','); Name(b, "roomTexts");
            Array(b, document.RoomTexts.OrderBy(item => item.RoomId, StringComparer.Ordinal), (builder, item) =>
            {
                builder.Append('{'); Name(builder, "roomId"); String(builder, item.RoomId); builder.Append(',');
                Name(builder, "description"); String(builder, item.Description); builder.Append(',');
                Name(builder, "purpose"); String(builder, item.Purpose); builder.Append('}');
            });
            b.Append(','); Name(b, "authoredContents");
            Array(b, document.AuthoredContents.OrderBy(item => item.Id, StringComparer.Ordinal), (builder, item) =>
            {
                builder.Append('{'); Name(builder, "id"); String(builder, item.Id); builder.Append(',');
                Name(builder, "kind"); String(builder, item.Kind == AuthoredContentKind.Object ? "object" : "container"); builder.Append(',');
                Name(builder, "name"); String(builder, item.Name); builder.Append(',');
                Name(builder, "description"); String(builder, item.Description); builder.Append(',');
                Name(builder, "ownerKind"); String(builder, item.Owner.Kind == ContentOwnerKind.Room ? "room" : "container"); builder.Append(',');
                Name(builder, "ownerId"); String(builder, item.Owner.Id); builder.Append(',');
                Name(builder, "referenceKind"); NullableString(builder, item.Reference == null ? null : item.Reference.Kind == ContentReferenceKind.Door ? "door" : "mechanism"); builder.Append(',');
                Name(builder, "referenceId"); NullableString(builder, item.Reference?.Id); builder.Append('}');
            });
            b.Append(','); Name(b, "doorMechanisms");
            Array(b, document.DoorMechanisms.OrderBy(item => item.Id, StringComparer.Ordinal), (builder, item) =>
            {
                builder.Append('{'); Name(builder, "id"); String(builder, item.Id); builder.Append(',');
                Name(builder, "doorId"); String(builder, item.DoorId); builder.Append(',');
                Name(builder, "name"); String(builder, item.Name); builder.Append(',');
                Name(builder, "description"); String(builder, item.Description); builder.Append('}');
            });
        }
        b.Append('}');
        return b.ToString();
    }

    private static void WriteOrigin(StringBuilder b, GenerationOrigin value)
    {
        b.Append('{'); Name(b, "generatorId"); String(b, value.GeneratorId); b.Append(',');
        Name(b, "generatorVersion"); Number(b, value.GeneratorVersion); b.Append(',');
        Name(b, "rulesRevision"); String(b, value.RulesRevision); b.Append(',');
        Name(b, "dungeonTypeId"); String(b, value.DungeonTypeId); b.Append(',');
        Name(b, "seed"); String(b, value.Seed.ToString(CultureInfo.InvariantCulture)); b.Append(',');
        Name(b, "requestDigest"); String(b, value.RequestDigest); b.Append(',');
        Name(b, "packLockFingerprint"); String(b, value.PackLockFingerprint); b.Append(',');
        Name(b, "generationResultDigest"); String(b, value.GenerationResultDigest); b.Append('}');
    }

    private static void WritePackLock(StringBuilder b, PackLockEntry value)
    { b.Append('{'); Name(b, "packId"); String(b, value.PackId); b.Append(','); Name(b, "version"); String(b, value.Version); b.Append(','); Name(b, "sha256"); String(b, value.Sha256); b.Append('}'); }

    private static void WriteAppearance(StringBuilder b, MapAppearance value)
    {
        b.Append('{'); Name(b, "styleId"); String(b, value.StyleId); b.Append(','); Name(b, "background"); String(b, value.Background); b.Append(',');
        Name(b, "roomFill"); String(b, value.RoomFill); b.Append(','); Name(b, "corridorFill"); String(b, value.CorridorFill); b.Append(',');
        Name(b, "wallColor"); String(b, value.WallColor); b.Append(','); Name(b, "doorColor"); String(b, value.DoorColor); b.Append(',');
        Name(b, "labelColor"); String(b, value.LabelColor); b.Append(','); Name(b, "gridColor"); String(b, value.GridColor); b.Append('}');
    }

    private static void WriteFloor(StringBuilder b, FloorModel value)
    { b.Append('{'); Name(b, "id"); String(b, value.Id); b.Append(','); Name(b, "elevationCm"); Number(b, value.ElevationCm); b.Append(','); Name(b, "label"); String(b, value.Label); b.Append('}'); }

    private static void WriteRoom(StringBuilder b, RoomModel value)
    {
        b.Append('{'); Name(b, "id"); String(b, value.Id); b.Append(','); Name(b, "floorId"); String(b, value.FloorId); b.Append(',');
        Name(b, "polygon"); WritePolygon(b, value.Polygon); b.Append(','); Name(b, "role"); String(b, RoleToken(value.Role)); b.Append(',');
        Name(b, "parentRoomId"); NullableString(b, value.ParentRoomId); b.Append(','); Name(b, "roomDefinitionId"); String(b, value.RoomDefinitionId); b.Append(',');
        Name(b, "contentSnapshot"); b.Append('{'); Name(b, "label"); String(b, value.ContentSnapshot.Label); b.Append(','); Name(b, "tags");
        Array(b, value.ContentSnapshot.Tags.OrderBy(tag => tag, StringComparer.Ordinal), String); b.Append('}'); b.Append(',');
        Name(b, "labelOverride"); NullableString(b, value.LabelOverride); b.Append('}');
    }

    private static void WriteConnection(StringBuilder b, ConnectionModel value)
    { b.Append('{'); Name(b, "id"); String(b, value.Id); b.Append(','); Name(b, "fromRoomId"); String(b, value.FromRoomId); b.Append(','); Name(b, "toRoomId"); String(b, value.ToRoomId); b.Append('}'); }

    private static void WriteCorridor(StringBuilder b, CorridorModel value, bool includeRoute, int schemaVersion)
    {
        b.Append('{'); Name(b, "id"); String(b, value.Id); b.Append(','); Name(b, "connectionId"); String(b, value.ConnectionId); b.Append(',');
        Name(b, "floorId"); String(b, value.FloorId); b.Append(','); Name(b, "polygon"); WritePolygon(b, value.Polygon);
        if (includeRoute) { b.Append(','); Name(b, "route"); WriteRoute(b, value.Route, schemaVersion); }
        b.Append('}');
    }

    private static void WriteRoute(StringBuilder b, CorridorRoute route, int schemaVersion)
    {
        if (route.Mode == CorridorRouteMode.Automatic) { b.Append("null"); return; }
        b.Append('{'); Name(b, "mode"); String(b, route.Mode switch
        {
            CorridorRouteMode.Manual => "manual",
            CorridorRouteMode.Fixed => "fixed",
            CorridorRouteMode.Spline when schemaVersion >= 4 => "spline",
            _ => throw new InvalidDataException("Unknown or unsupported corridor route mode.")
        });
        if (route.Mode == CorridorRouteMode.Manual)
        {
            b.Append(','); Name(b, "bends"); Array(b, route.Bends, WritePoint);
        }
        else if (route.Mode == CorridorRouteMode.Spline)
        {
            b.Append(','); Name(b, "segments"); Array(b, route.SplineSegments, WriteSplineSegment);
        }
        b.Append('}');
    }

    private static void WriteSplineSegment(StringBuilder b, CubicBezierSegment segment)
    {
        b.Append('{'); Name(b, "start"); WriteHalfPoint(b, segment.Start); b.Append(',');
        Name(b, "control1"); WriteHalfPoint(b, segment.Control1); b.Append(',');
        Name(b, "control2"); WriteHalfPoint(b, segment.Control2); b.Append(',');
        Name(b, "end"); WriteHalfPoint(b, segment.End); b.Append('}');
    }

    private static void WriteHalfPoint(StringBuilder b, PointHalfCm point)
    { b.Append('{'); Name(b, "x2"); Number(b, point.X2); b.Append(','); Name(b, "y2"); Number(b, point.Y2); b.Append('}'); }

    private static void WriteDoor(StringBuilder b, DoorModel value)
    { b.Append('{'); Name(b, "id"); String(b, value.Id); b.Append(','); Name(b, "roomId"); String(b, value.RoomId); b.Append(','); Name(b, "corridorId"); String(b, value.CorridorId); b.Append(','); Name(b, "floorId"); String(b, value.FloorId); b.Append(','); Name(b, "a"); WritePoint(b, value.A); b.Append(','); Name(b, "b"); WritePoint(b, value.B); b.Append(','); Name(b, "doorDefinitionId"); String(b, value.DoorDefinitionId); b.Append('}'); }

    private static void WritePolygon(StringBuilder b, PolygonCm value) => Array(b, value.Vertices, WritePoint);
    private static void WritePoint(StringBuilder b, PointCm point) { b.Append('{'); Name(b, "x"); Number(b, point.X); b.Append(','); Name(b, "y"); Number(b, point.Y); b.Append('}'); }

    private static string RoleToken(RoomRole role) => role switch { RoomRole.Entrance => "entrance", RoomRole.Exit => "exit", RoomRole.Room => "room", _ => throw new InvalidDataException("Unknown room role.") };
    private static string DocumentStateToken(DungeonDocumentState state) => state switch
    {
        DungeonDocumentState.Draft => "draft",
        DungeonDocumentState.Validated => "validated",
        _ => throw new InvalidDataException("Unknown document state.")
    };
    private static void Name(StringBuilder b, string value) { String(b, value); b.Append(':'); }
    private static void Number(StringBuilder b, int value) => b.Append(value.ToString(CultureInfo.InvariantCulture));
    private static void NullableString(StringBuilder b, string? value) { if (value == null) b.Append("null"); else String(b, value); }
    private static void Array<T>(StringBuilder b, IEnumerable<T> values, Action<StringBuilder, T> write)
    { b.Append('['); var first = true; foreach (var value in values) { if (!first) b.Append(','); first = false; write(b, value); } b.Append(']'); }

    private static void String(StringBuilder b, string value)
    {
        b.Append('"');
        foreach (var c in value)
        {
            switch (c)
            {
                case '"': b.Append("\\\""); break;
                case '\\': b.Append("\\\\"); break;
                default:
                    if (c < 0x20) b.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    else b.Append(c);
                    break;
            }
        }
        b.Append('"');
    }

    private DungeonDocument ParseDocument(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Project root must be an object.");
        var schemaVersionElement = root.TryGetProperty("schemaVersion", out var property)
            ? property
            : throw new InvalidDataException("Project is missing property 'schemaVersion'.");
        var schemaVersion = IntValue(schemaVersionElement, "schemaVersion");
        var r = schemaVersion == 6
            ? Props(root, "", "format", "schemaVersion", "geometryProfile", "documentState", "projectId", "title", "origin", "packLock", "appearance", "floors", "rooms", "entryRoomId", "exitRoomId", "connections", "corridors", "doors", "roomTexts", "authoredContents", "doorMechanisms")
            : schemaVersion >= 2
            ? Props(root, "", "format", "schemaVersion", "geometryProfile", "documentState", "projectId", "title", "origin", "packLock", "appearance", "floors", "rooms", "entryRoomId", "exitRoomId", "connections", "corridors", "doors")
            : Props(root, "", "format", "schemaVersion", "geometryProfile", "projectId", "title", "origin", "packLock", "appearance", "floors", "rooms", "entryRoomId", "exitRoomId", "connections", "corridors", "doors");
        var origin = ParseOrigin(r["origin"]);
        var state = schemaVersion >= 2 ? ParseDocumentState(StringValue(r["documentState"], "documentState")) : DungeonDocumentState.Validated;
        var document = new DungeonDocument(StringValue(r["projectId"], "projectId"), StringValue(r["title"], "title"), origin,
            ArrayValue(r["packLock"], "packLock", ParsePackLock), ParseAppearance(r["appearance"]),
            ArrayValue(r["floors"], "floors", ParseFloor), ArrayValue(r["rooms"], "rooms", ParseRoom),
            StringValue(r["entryRoomId"], "entryRoomId"), StringValue(r["exitRoomId"], "exitRoomId"),
            ArrayValue(r["connections"], "connections", ParseConnection), ArrayValue(r["corridors"], "corridors", e => ParseCorridor(e, schemaVersion)),
            ArrayValue(r["doors"], "doors", ParseDoor), StringValue(r["format"], "format"), IntValue(r["schemaVersion"], "schemaVersion"),
            StringValue(r["geometryProfile"], "geometryProfile"), state);
        if (schemaVersion == 6)
        {
            var texts = ArrayValue(r["roomTexts"], "roomTexts", e =>
            {
                var p = Props(e, "roomTexts[]", "roomId", "description", "purpose");
                return new RoomAuthoringText(StringValue(p["roomId"], "roomId"), StringValue(p["description"], "description"), StringValue(p["purpose"], "purpose"));
            });
            var contents = ArrayValue(r["authoredContents"], "authoredContents", e =>
            {
                var p = Props(e, "authoredContents[]", "id", "kind", "name", "description", "ownerKind", "ownerId", "referenceKind", "referenceId");
                var kind = StringValue(p["kind"], "kind") switch { "object" => AuthoredContentKind.Object, "container" => AuthoredContentKind.Container, _ => throw new InvalidDataException("Invalid content kind.") };
                var owner = StringValue(p["ownerKind"], "ownerKind") switch { "room" => ContentOwnerKind.Room, "container" => ContentOwnerKind.Container, _ => throw new InvalidDataException("Invalid owner kind.") };
                ContentReference? reference = null;
                if (p["referenceKind"].ValueKind != JsonValueKind.Null || p["referenceId"].ValueKind != JsonValueKind.Null)
                {
                    var referenceKind = StringValue(p["referenceKind"], "referenceKind") switch { "door" => ContentReferenceKind.Door, "mechanism" => ContentReferenceKind.Mechanism, _ => throw new InvalidDataException("Invalid reference kind.") };
                    reference = new ContentReference(referenceKind, StringValue(p["referenceId"], "referenceId"));
                }
                return new AuthoredContent(StringValue(p["id"], "id"), kind, StringValue(p["name"], "name"), StringValue(p["description"], "description"), new ContentOwner(owner, StringValue(p["ownerId"], "ownerId")), reference);
            });
            var mechanisms = ArrayValue(r["doorMechanisms"], "doorMechanisms", e =>
            {
                var p = Props(e, "doorMechanisms[]", "id", "doorId", "name", "description");
                return new DoorMechanism(StringValue(p["id"], "id"), StringValue(p["doorId"], "doorId"), StringValue(p["name"], "name"), StringValue(p["description"], "description"));
            });
            document = document.WithAuthoring(texts, contents, mechanisms);
        }
        return schemaVersion < 3 ? ClassifyLegacyRoutes(document) : document;
    }

    private static DungeonDocumentState ParseDocumentState(string value) => value switch
    {
        "draft" => DungeonDocumentState.Draft,
        "validated" => DungeonDocumentState.Validated,
        _ => throw new InvalidDataException("Unknown documentState token.")
    };

    private static GenerationOrigin ParseOrigin(JsonElement element)
    {
        var p = Props(element, "origin", "generatorId", "generatorVersion", "rulesRevision", "dungeonTypeId", "seed", "requestDigest", "packLockFingerprint", "generationResultDigest");
        var seedText = StringValue(p["seed"], "origin.seed");
        if (!long.TryParse(seedText, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var seed)
            || seed.ToString(CultureInfo.InvariantCulture) != seedText) throw new InvalidDataException("origin.seed must be a canonical signed 64-bit decimal string.");
        return new GenerationOrigin(StringValue(p["generatorId"], "origin.generatorId"), IntValue(p["generatorVersion"], "origin.generatorVersion"),
            StringValue(p["rulesRevision"], "origin.rulesRevision"), StringValue(p["dungeonTypeId"], "origin.dungeonTypeId"), seed,
            StringValue(p["requestDigest"], "origin.requestDigest"), StringValue(p["packLockFingerprint"], "origin.packLockFingerprint"),
            StringValue(p["generationResultDigest"], "origin.generationResultDigest"));
    }

    private static PackLockEntry ParsePackLock(JsonElement e) { var p = Props(e, "packLock[]", "packId", "version", "sha256"); return new PackLockEntry(StringValue(p["packId"], "packLock[].packId"), StringValue(p["version"], "packLock[].version"), StringValue(p["sha256"], "packLock[].sha256")); }
    private static MapAppearance ParseAppearance(JsonElement e) { var p = Props(e, "appearance", "styleId", "background", "roomFill", "corridorFill", "wallColor", "doorColor", "labelColor", "gridColor"); return new MapAppearance(S(p, "styleId"), S(p, "background"), S(p, "roomFill"), S(p, "corridorFill"), S(p, "wallColor"), S(p, "doorColor"), S(p, "labelColor"), S(p, "gridColor")); }
    private static FloorModel ParseFloor(JsonElement e) { var p = Props(e, "floors[]", "id", "elevationCm", "label"); return new FloorModel(S(p, "id"), IntValue(p["elevationCm"], "floors[].elevationCm"), S(p, "label")); }

    private static RoomModel ParseRoom(JsonElement e)
    {
        var p = Props(e, "rooms[]", "id", "floorId", "polygon", "role", "parentRoomId", "roomDefinitionId", "contentSnapshot", "labelOverride");
        var content = Props(p["contentSnapshot"], "rooms[].contentSnapshot", "label", "tags");
        var role = S(p, "role") switch { "entrance" => RoomRole.Entrance, "exit" => RoomRole.Exit, "room" => RoomRole.Room, _ => throw new InvalidDataException("Unknown room role token.") };
        return new RoomModel(S(p, "id"), S(p, "floorId"), ParsePolygon(p["polygon"], "rooms[].polygon"), role,
            NullableStringValue(p["parentRoomId"], "rooms[].parentRoomId"), S(p, "roomDefinitionId"),
            new RoomContent(S(content, "label"), ArrayValue(content["tags"], "rooms[].contentSnapshot.tags", e1 => StringValue(e1, "rooms[].contentSnapshot.tags[]"))),
            NullableStringValue(p["labelOverride"], "rooms[].labelOverride"));
    }

    private static ConnectionModel ParseConnection(JsonElement e) { var p = Props(e, "connections[]", "id", "fromRoomId", "toRoomId"); return new ConnectionModel(S(p, "id"), S(p, "fromRoomId"), S(p, "toRoomId")); }
    private static CorridorModel ParseCorridor(JsonElement e, int schemaVersion)
    {
        var p = schemaVersion >= 3
            ? Props(e, "corridors[]", "id", "connectionId", "floorId", "polygon", "route")
            : Props(e, "corridors[]", "id", "connectionId", "floorId", "polygon");
        var route = schemaVersion >= 3 ? ParseRoute(p["route"], schemaVersion) : CorridorRoute.Fixed();
        return new CorridorModel(S(p, "id"), S(p, "connectionId"), S(p, "floorId"), ParsePolygon(p["polygon"], "corridors[].polygon"), route);
    }

    private static CorridorRoute ParseRoute(JsonElement element, int schemaVersion)
    {
        if (element.ValueKind == JsonValueKind.Null) return CorridorRoute.Automatic();
        if (element.ValueKind != JsonValueKind.Object) throw new InvalidDataException("corridors[].route must be null or a route object.");
        if (!element.TryGetProperty("mode", out var modeElement) || modeElement.ValueKind != JsonValueKind.String)
            throw new InvalidDataException("corridors[].route.mode must be a string.");
        var mode = modeElement.GetString();
        if (mode == "fixed")
        {
            _ = Props(element, "corridors[].route", "mode");
            return CorridorRoute.Fixed();
        }
        if (mode == "manual")
        {
            var p = Props(element, "corridors[].route", "mode", "bends");
            return CorridorRoute.Manual(ArrayValue(p["bends"], "corridors[].route.bends", point => ParsePoint(point, "corridors[].route.bends[]")));
        }
        if (mode == "spline")
        {
            if (schemaVersion < 4) throw new InvalidDataException("Spline routes require schema version 4.");
            var p = Props(element, "corridors[].route", "mode", "segments");
            return CorridorRoute.Spline(ArrayValue(p["segments"], "corridors[].route.segments", ParseSplineSegment));
        }
        throw new InvalidDataException("Unknown corridor route mode.");
    }

    private static CubicBezierSegment ParseSplineSegment(JsonElement element)
    {
        var p = Props(element, "corridors[].route.segments[]", "start", "control1", "control2", "end");
        return new CubicBezierSegment(
            ParseHalfPoint(p["start"], "corridors[].route.segments[].start"),
            ParseHalfPoint(p["control1"], "corridors[].route.segments[].control1"),
            ParseHalfPoint(p["control2"], "corridors[].route.segments[].control2"),
            ParseHalfPoint(p["end"], "corridors[].route.segments[].end"));
    }

    private DungeonDocument ClassifyLegacyRoutes(DungeonDocument document)
    {
        if (!string.Equals(document.Origin.GenerationResultDigest, ComputeGenerationResultDigest(document), StringComparison.Ordinal))
            return document;

        var corridors = document.Corridors.Select(corridor =>
        {
            var connection = document.Connections.FirstOrDefault(item => item.Id == corridor.ConnectionId);
            try
            {
                if (connection != null && CorridorRouteGeometry.TryGetCenterLine(document, connection, out var line))
                    return corridor.WithGeometry(corridor.Polygon, CorridorRoute.Automatic(line.Skip(1).Take(line.Count - 2)));
            }
            catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or OverflowException)
            {
                // Keep malformed legacy geometry fixed; the validator reports the actual document errors.
            }
            return corridor;
        }).ToArray();
        return document.WithEditingState(document.Rooms, document.EntryRoomId, document.ExitRoomId,
            document.Connections, corridors, document.Doors, document.SchemaVersion, document.GeometryProfile, document.DocumentState);
    }
    private static DoorModel ParseDoor(JsonElement e) { var p = Props(e, "doors[]", "id", "roomId", "corridorId", "floorId", "a", "b", "doorDefinitionId"); return new DoorModel(S(p, "id"), S(p, "roomId"), S(p, "corridorId"), S(p, "floorId"), ParsePoint(p["a"], "doors[].a"), ParsePoint(p["b"], "doors[].b"), S(p, "doorDefinitionId")); }
    private static PolygonCm ParsePolygon(JsonElement e, string path) => new(ArrayValue(e, path, value => ParsePoint(value, path + "[]")));
    private static PointCm ParsePoint(JsonElement e, string path) { var p = Props(e, path, "x", "y"); return new PointCm(IntValue(p["x"], path + ".x"), IntValue(p["y"], path + ".y")); }
    private static PointHalfCm ParseHalfPoint(JsonElement e, string path) { var p = Props(e, path, "x2", "y2"); return new PointHalfCm(IntValue(p["x2"], path + ".x2"), IntValue(p["y2"], path + ".y2")); }

    private static Dictionary<string, JsonElement> Props(JsonElement element, string path, params string[] required)
    {
        if (element.ValueKind != JsonValueKind.Object) throw new InvalidDataException(path + " must be an object.");
        var expected = new HashSet<string>(required, StringComparer.Ordinal); var values = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
        {
            if (!expected.Contains(property.Name)) throw new InvalidDataException(path + " contains unsupported property '" + property.Name + "'.");
            if (!values.TryAdd(property.Name, property.Value)) throw new InvalidDataException(path + " contains duplicate property '" + property.Name + "'.");
        }
        foreach (var name in required) if (!values.ContainsKey(name)) throw new InvalidDataException(path + " is missing required property '" + name + "'.");
        return values;
    }

    private static List<T> ArrayValue<T>(JsonElement e, string path, Func<JsonElement, T> parse)
    {
        if (e.ValueKind != JsonValueKind.Array) throw new InvalidDataException(path + " must be an array.");
        var result = new List<T>(); foreach (var item in e.EnumerateArray()) result.Add(parse(item)); return result;
    }
    private static int IntValue(JsonElement e, string path)
    {
        if (e.ValueKind != JsonValueKind.Number || !e.TryGetInt32(out var value) || e.GetRawText() != value.ToString(CultureInfo.InvariantCulture))
            throw new InvalidDataException(path + " must be a canonical 32-bit decimal integer.");
        return value;
    }
    private static string StringValue(JsonElement e, string path)
    { if (e.ValueKind != JsonValueKind.String) throw new InvalidDataException(path + " must be a string."); return e.GetString() ?? throw new InvalidDataException(path + " cannot be null."); }
    private static string? NullableStringValue(JsonElement e, string path) => e.ValueKind == JsonValueKind.Null ? null : StringValue(e, path);
    private static string S(Dictionary<string, JsonElement> p, string name) => StringValue(p[name], name);
}
