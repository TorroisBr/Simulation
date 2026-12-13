using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using City.Core;

namespace City.ProjectFiles;

public sealed class CityAuthoringCodecResult
{
    private CityAuthoringCodecResult(AuthoringSnapshot? snapshot, byte[]? bytes, string? authoringSha256, CityDiagnostic? error)
    {
        Snapshot = snapshot;
        Bytes = bytes is null ? null : (byte[])bytes.Clone();
        AuthoringSha256 = authoringSha256;
        Error = error;
    }

    public AuthoringSnapshot? Snapshot { get; }
    public byte[]? Bytes { get; }
    public string? AuthoringSha256 { get; }
    public CityDiagnostic? Error { get; }
    public bool Succeeded => Error is null && (Snapshot is not null || Bytes is not null);

    internal static CityAuthoringCodecResult FromSnapshot(AuthoringSnapshot snapshot, string sha256) => new(snapshot, null, sha256, null);
    internal static CityAuthoringCodecResult FromSnapshot(AuthoringSnapshot snapshot) => new(snapshot, null, null, null);
    internal static CityAuthoringCodecResult FromBytes(byte[] bytes, string sha256) => new(null, bytes, sha256, null);
    internal static CityAuthoringCodecResult Failure(string code, string pointer, string message) =>
        new(null, null, null, new CityDiagnostic(code, pointer, message));
}

/// <summary>Strict in-memory schema-1 companion codec. It performs no filesystem operations.</summary>
public static class CityAuthoringCodec
{
    public const string Format = "simulation.city.authoring";
    public const int SchemaVersion = 1;
    public const int MaximumFileBytes = 65_536;
    public const int MaximumJsonDepth = 8;
    private const string BaseFormat = "simulation.city.project";
    private const int BaseSchemaVersion = 1;
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private static readonly JsonWriterOptions WriterOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Indented = false,
        SkipValidation = false
    };
    private static readonly JsonDocumentOptions ParseOptions = new()
    {
        AllowTrailingCommas = false,
        CommentHandling = JsonCommentHandling.Disallow,
        MaxDepth = MaximumJsonDepth
    };

    public static CityAuthoringCodecResult TryCreateEmpty(CityDocument? baseSnapshot, AuthoringDocumentId authoringDocumentId)
    {
        if (baseSnapshot is null)
            return CityAuthoringCodecResult.Failure("city.authoring-base-invalid", "/base", "A City v1 base snapshot is required.");
        var city = CityProjectCodec.TryEncode(baseSnapshot);
        if (!city.Succeeded || city.ResultSha256 is null)
            return CityAuthoringCodecResult.Failure("city.authoring-base-invalid", city.Error?.Pointer ?? "/base", city.Error?.Message ?? "The City v1 base is invalid.");
        var created = AuthoringSnapshot.TryCreate(baseSnapshot, city.ResultSha256, authoringDocumentId);
        if (!created.Succeeded)
            return CityAuthoringCodecResult.Failure(created.Error!.Code, created.Error.Pointer, created.Error.Message);
        return CityAuthoringCodecResult.FromSnapshot(created.Snapshot!);
    }

    public static CityAuthoringCodecResult TryEncode(AuthoringSnapshot? snapshot)
    {
        if (snapshot is null)
            return CityAuthoringCodecResult.Failure("city.authoring-invalid-document", "/", "An authoring snapshot is required.");
        var valid = AuthoringSnapshot.TryCreateAtRevision(snapshot.BaseSnapshot, snapshot.BaseResultSha256,
            snapshot.AuthoringDocumentId, snapshot.Revision, snapshot.Districts, snapshot.DistrictMemberships,
            snapshot.BuildingDetails, snapshot.Uses, snapshot.Establishments, snapshot.OperatesAt, snapshot);
        if (!valid.Succeeded)
            return CityAuthoringCodecResult.Failure(valid.Error!.Code, valid.Error.Pointer, valid.Error.Message);

        var city = CityProjectCodec.TryEncode(snapshot.BaseSnapshot);
        if (!city.Succeeded || !StringComparer.Ordinal.Equals(city.ResultSha256, snapshot.BaseResultSha256))
            return CityAuthoringCodecResult.Failure("city.authoring-base-mismatch", "/baseResultSha256", "The authoring snapshot is not bound to this City v1 result.");

        try
        {
            var digestInput = WriteRoot(snapshot, null);
            var authoringSha256 = CityContract.Sha256Hex(digestInput);
            var bytes = WriteRoot(snapshot, authoringSha256).Concat(new[] { (byte)'\n' }).ToArray();
            if (bytes.Length > MaximumFileBytes)
                return CityAuthoringCodecResult.Failure("city.authoring-file-too-large", "/", "The authored companion exceeds the 65,536-byte limit.");
            return CityAuthoringCodecResult.FromBytes(bytes, authoringSha256);
        }
        catch (Exception exception) when (exception is JsonException or EncoderFallbackException or InvalidOperationException)
        {
            return CityAuthoringCodecResult.Failure("city.authoring-invalid-document", "/", "The authoring snapshot could not be encoded canonically.");
        }
    }

    public static CityAuthoringCodecResult TryDecode(ReadOnlySpan<byte> bytes, CityDocument? baseSnapshot)
    {
        if (bytes.Length > MaximumFileBytes)
            return CityAuthoringCodecResult.Failure("city.authoring-file-too-large", "/", "The authored companion exceeds the 65,536-byte limit.");
        if (baseSnapshot is null)
            return CityAuthoringCodecResult.Failure("city.authoring-base-invalid", "/base", "A City v1 base snapshot is required.");

        var city = CityProjectCodec.TryEncode(baseSnapshot);
        if (!city.Succeeded || city.ResultSha256 is null)
            return CityAuthoringCodecResult.Failure("city.authoring-base-invalid", city.Error?.Pointer ?? "/base", city.Error?.Message ?? "The City v1 base is invalid.");

        string json;
        try { json = StrictUtf8.GetString(bytes); }
        catch (DecoderFallbackException)
        {
            return CityAuthoringCodecResult.Failure("city.authoring-invalid-json", "/", "The authored companion is not valid UTF-8.");
        }

        try
        {
            using var parsed = JsonDocument.Parse(json, ParseOptions);
            var root = parsed.RootElement;
            if (HasDuplicateProperty(root))
                return CityAuthoringCodecResult.Failure("city.authoring-invalid-json", "/", "Duplicate JSON properties are not accepted.");
            if (root.ValueKind != JsonValueKind.Object)
                return Invalid("/", "The companion root must be an object.");
            var rootShape = ValidateProperties(root, new[]
            {
                "format", "schemaVersion", "baseFormat", "baseSchemaVersion", "baseDocumentId",
                "baseResultSha256", "authoringDocumentId", "authored", "authoringSha256"
            }, Array.Empty<string>(), "/");
            if (rootShape is not null) return rootShape;

            if (!ReadString(root, "format", "/format", out var format, out var readError)) return readError!;
            if (!StringComparer.Ordinal.Equals(format, Format))
                return CityAuthoringCodecResult.Failure("city.authoring-unsupported-schema", "/format", "The authored companion format is unsupported.");
            if (!ReadInt32(root, "schemaVersion", "/schemaVersion", out var schemaVersion, out readError)) return readError!;
            if (schemaVersion != SchemaVersion)
                return CityAuthoringCodecResult.Failure("city.authoring-unsupported-schema", "/schemaVersion", "The authored companion schema version is unsupported.");
            if (!ReadString(root, "baseFormat", "/baseFormat", out var baseFormat, out readError)) return readError!;
            if (!StringComparer.Ordinal.Equals(baseFormat, BaseFormat))
                return CityAuthoringCodecResult.Failure("city.authoring-unsupported-schema", "/baseFormat", "The bound City project format is unsupported.");
            if (!ReadInt32(root, "baseSchemaVersion", "/baseSchemaVersion", out var baseVersion, out readError)) return readError!;
            if (baseVersion != BaseSchemaVersion)
                return CityAuthoringCodecResult.Failure("city.authoring-unsupported-schema", "/baseSchemaVersion", "The bound City project schema version is unsupported.");
            if (!ReadString(root, "baseDocumentId", "/baseDocumentId", out var baseDocumentId, out readError)) return readError!;
            if (!ReadString(root, "baseResultSha256", "/baseResultSha256", out var baseResultSha256, out readError)) return readError!;
            if (!ReadString(root, "authoringDocumentId", "/authoringDocumentId", out var authoringIdText, out readError)) return readError!;
            if (!ReadString(root, "authoringSha256", "/authoringSha256", out var claimedAuthoringSha256, out readError)) return readError!;

            if (!StringComparer.Ordinal.Equals(baseDocumentId, baseSnapshot.DocumentId) ||
                !StringComparer.Ordinal.Equals(baseResultSha256, city.ResultSha256))
                return CityAuthoringCodecResult.Failure("city.authoring-base-mismatch", "/baseDocumentId", "The companion belongs to a different City v1 document or canonical result.");
            if (!AuthoringText.IsLowerSha256(baseResultSha256))
                return Invalid("/baseResultSha256", "The base result digest must be lowercase SHA-256 hexadecimal.");
            if (!AuthoringText.IsLowerSha256(claimedAuthoringSha256))
                return Invalid("/authoringSha256", "The authoring digest must be lowercase SHA-256 hexadecimal.");
            if (!AuthoringDocumentId.TryParse(authoringIdText, out var authoringId))
                return Invalid("/authoringDocumentId", "The authoring document ID must be a lowercase canonical UUID.");

            if (!TryGetObject(root, "authored", "/authored", out var authored, out readError)) return readError!;
            var authoredShape = ValidateProperties(authored, new[]
            {
                "districts", "districtMemberships", "buildingDetails", "uses", "establishments", "operatesAt"
            }, Array.Empty<string>(), "/authored");
            if (authoredShape is not null) return authoredShape;

            if (!TryReadDistricts(authored, out var districts, out readError)) return readError!;
            if (!TryReadMemberships(authored, out var memberships, out readError)) return readError!;
            if (!TryReadBuildingDetails(authored, out var buildingDetails, out readError)) return readError!;
            if (!TryReadUses(authored, out var uses, out readError)) return readError!;
            if (!TryReadEstablishments(authored, out var establishments, out readError)) return readError!;
            if (!TryReadOperatesAt(authored, out var operatesAt, out readError)) return readError!;

            var created = AuthoringSnapshot.TryCreate(baseSnapshot, baseResultSha256, authoringId,
                districts, memberships, buildingDetails, uses, establishments, operatesAt);
            if (!created.Succeeded)
                return CityAuthoringCodecResult.Failure(created.Error!.Code, created.Error.Pointer, created.Error.Message);
            var canonical = TryEncode(created.Snapshot);
            if (!canonical.Succeeded) return canonical;
            if (!StringComparer.Ordinal.Equals(canonical.AuthoringSha256, claimedAuthoringSha256))
                return CityAuthoringCodecResult.Failure("city.authoring-digest-mismatch", "/authoringSha256", "The authored companion digest does not match its canonical content.");
            if (!bytes.SequenceEqual(canonical.Bytes!))
                return CityAuthoringCodecResult.Failure("city.authoring-noncanonical", "/", "The authored companion bytes are valid but not canonical.");
            return CityAuthoringCodecResult.FromSnapshot(created.Snapshot!, canonical.AuthoringSha256!);
        }
        catch (JsonException)
        {
            return CityAuthoringCodecResult.Failure("city.authoring-invalid-json", "/", "The authored companion JSON is malformed or exceeds the nesting limit.");
        }
        catch (InvalidOperationException)
        {
            return CityAuthoringCodecResult.Failure("city.authoring-invalid-json", "/", "The authored companion contains a string that cannot be materialized as valid Unicode.");
        }
    }

    private static byte[] WriteRoot(AuthoringSnapshot snapshot, string? digest)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, WriterOptions))
        {
            writer.WriteStartObject();
            writer.WriteString("format", Format);
            writer.WriteNumber("schemaVersion", SchemaVersion);
            writer.WriteString("baseFormat", BaseFormat);
            writer.WriteNumber("baseSchemaVersion", BaseSchemaVersion);
            writer.WriteString("baseDocumentId", snapshot.BaseDocumentId);
            writer.WriteString("baseResultSha256", snapshot.BaseResultSha256);
            writer.WriteString("authoringDocumentId", snapshot.AuthoringDocumentId.Value);
            writer.WritePropertyName("authored");
            writer.WriteStartObject();
            writer.WritePropertyName("districts");
            writer.WriteStartArray();
            foreach (var item in snapshot.Districts)
            {
                writer.WriteStartObject();
                writer.WriteString("id", item.Id.Value);
                writer.WriteString("name", item.Name);
                writer.WritePropertyName("classifications");
                writer.WriteStartArray();
                foreach (var classification in item.Classifications.OrderBy(AuthoringText.ClassificationCode, StringComparer.Ordinal))
                    writer.WriteStringValue(AuthoringText.ClassificationCode(classification));
                writer.WriteEndArray();
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WritePropertyName("districtMemberships");
            writer.WriteStartArray();
            foreach (var item in snapshot.DistrictMemberships)
            {
                writer.WriteStartObject();
                writer.WriteString("id", item.Id.Value);
                writer.WriteString("districtId", item.DistrictId.Value);
                writer.WriteString("blockId", item.BlockId);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WritePropertyName("buildingDetails");
            writer.WriteStartArray();
            foreach (var item in snapshot.BuildingDetails)
            {
                writer.WriteStartObject();
                writer.WriteString("buildingId", item.BuildingId);
                if (item.Name is not null) writer.WriteString("name", item.Name);
                if (item.Description is not null) writer.WriteString("description", item.Description);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WritePropertyName("uses");
            writer.WriteStartArray();
            foreach (var item in snapshot.Uses)
            {
                writer.WriteStartObject();
                writer.WriteString("id", item.Id.Value);
                writer.WriteString("buildingId", item.BuildingId);
                writer.WriteString("purpose", item.Purpose);
                if (item.Description is not null) writer.WriteString("description", item.Description);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WritePropertyName("establishments");
            writer.WriteStartArray();
            foreach (var item in snapshot.Establishments)
            {
                writer.WriteStartObject();
                writer.WriteString("id", item.Id.Value);
                writer.WriteString("name", item.Name);
                writer.WriteString("kind", item.Kind == EstablishmentKind.Shop ? "shop" : "tavern");
                if (item.Description is not null) writer.WriteString("description", item.Description);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WritePropertyName("operatesAt");
            writer.WriteStartArray();
            foreach (var item in snapshot.OperatesAt)
            {
                writer.WriteStartObject();
                writer.WriteString("id", item.Id.Value);
                writer.WriteString("establishmentId", item.EstablishmentId.Value);
                writer.WriteString("buildingId", item.BuildingId);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WriteEndObject();
            if (digest is not null) writer.WriteString("authoringSha256", digest);
            writer.WriteEndObject();
        }
        return EmitCanonicalStringScalars(stream.ToArray());
    }

    // Utf8JsonWriter's relaxed encoder still applies a Unicode block list. The
    // schema instead requires valid non-ASCII scalars to be emitted as UTF-8.
    // Normalize only JSON string escapes written by Utf8JsonWriter, preserving
    // required quote, reverse-solidus, and control-character escapes.
    private static byte[] EmitCanonicalStringScalars(byte[] json)
    {
        using var canonical = new MemoryStream(json.Length);
        var inString = false;
        for (var index = 0; index < json.Length; index++)
        {
            var current = json[index];
            if (inString && current == (byte)'\\')
            {
                if (TryReadEscapedCodeUnit(json, index, out var codeUnit))
                {
                    var escapeStart = index;
                    int scalar;
                    if (char.IsHighSurrogate((char)codeUnit))
                    {
                        var lowEscapeStart = index + 6;
                        if (!TryReadEscapedCodeUnit(json, lowEscapeStart, out var lowCodeUnit) ||
                            !char.IsLowSurrogate((char)lowCodeUnit))
                            throw new EncoderFallbackException("An encoded high surrogate has no low surrogate.");
                        scalar = char.ConvertToUtf32((char)codeUnit, (char)lowCodeUnit);
                        index = lowEscapeStart + 5;
                    }
                    else
                    {
                        if (char.IsLowSurrogate((char)codeUnit))
                            throw new EncoderFallbackException("An encoded low surrogate has no high surrogate.");
                        scalar = codeUnit;
                        index += 5;
                    }

                    if (scalar < 0x20)
                    {
                        canonical.Write(json, escapeStart, index - escapeStart + 1);
                    }
                    else if (scalar == '"')
                    {
                        canonical.WriteByte((byte)'\\');
                        canonical.WriteByte((byte)'"');
                    }
                    else if (scalar == '\\')
                    {
                        canonical.WriteByte((byte)'\\');
                        canonical.WriteByte((byte)'\\');
                    }
                    else if (scalar <= 0x7f)
                    {
                        canonical.WriteByte((byte)scalar);
                    }
                    else
                    {
                        var encodedScalar = StrictUtf8.GetBytes(char.ConvertFromUtf32(scalar));
                        canonical.Write(encodedScalar, 0, encodedScalar.Length);
                    }
                    continue;
                }

                canonical.WriteByte(current);
                if (index + 1 < json.Length)
                    canonical.WriteByte(json[++index]);
                continue;
            }

            if (current == (byte)'"')
                inString = !inString;
            canonical.WriteByte(current);
        }
        return canonical.ToArray();
    }

    private static bool TryReadEscapedCodeUnit(byte[] json, int slashIndex, out int codeUnit)
    {
        codeUnit = 0;
        if (slashIndex < 0 || slashIndex + 5 >= json.Length ||
            json[slashIndex] != (byte)'\\' || json[slashIndex + 1] != (byte)'u')
            return false;

        for (var offset = 2; offset < 6; offset++)
        {
            var digit = json[slashIndex + offset];
            var value = digit switch
            {
                >= (byte)'0' and <= (byte)'9' => digit - (byte)'0',
                >= (byte)'a' and <= (byte)'f' => digit - (byte)'a' + 10,
                >= (byte)'A' and <= (byte)'F' => digit - (byte)'A' + 10,
                _ => -1
            };
            if (value < 0) return false;
            codeUnit = (codeUnit << 4) | value;
        }
        return true;
    }

    private static bool TryReadDistricts(JsonElement authored, out List<AuthoredDistrict> values, out CityAuthoringCodecResult? error)
    {
        values = new List<AuthoredDistrict>();
        if (!TryGetArray(authored, "districts", "/authored/districts", out var array, out error)) return false;
        var index = 0;
        foreach (var element in array.EnumerateArray())
        {
            var pointer = "/authored/districts/" + index.ToString(CultureInfo.InvariantCulture);
            if (!TryShape(element, new[] { "id", "name", "classifications" }, Array.Empty<string>(), pointer, out error) ||
                !ReadString(element, "id", pointer + "/id", out var idText, out error) ||
                !ReadString(element, "name", pointer + "/name", out var name, out error) ||
                !TryGetArray(element, "classifications", pointer + "/classifications", out var classes, out error)) return false;
            if (!DistrictId.TryParse(idText, out var id)) { error = Invalid(pointer + "/id", "The District ID has an invalid typed prefix or UUID."); return false; }
            var classifications = new List<DistrictClassification>();
            foreach (var classification in classes.EnumerateArray())
            {
                if (classification.ValueKind != JsonValueKind.String || !AuthoringText.TryParseClassification(classification.GetString(), out var parsed))
                { error = Invalid(pointer + "/classifications", "A classification code is unknown or has the wrong type."); return false; }
                classifications.Add(parsed);
            }
            values.Add(new AuthoredDistrict(id, name, classifications));
            index++;
        }
        error = null;
        return true;
    }

    private static bool TryReadMemberships(JsonElement authored, out List<AuthoredDistrictMembership> values, out CityAuthoringCodecResult? error)
    {
        values = new List<AuthoredDistrictMembership>();
        if (!TryGetArray(authored, "districtMemberships", "/authored/districtMemberships", out var array, out error)) return false;
        var index = 0;
        foreach (var element in array.EnumerateArray())
        {
            var pointer = "/authored/districtMemberships/" + index.ToString(CultureInfo.InvariantCulture);
            if (!TryShape(element, new[] { "id", "districtId", "blockId" }, Array.Empty<string>(), pointer, out error) ||
                !ReadString(element, "id", pointer + "/id", out var idText, out error) ||
                !ReadString(element, "districtId", pointer + "/districtId", out var districtText, out error) ||
                !ReadString(element, "blockId", pointer + "/blockId", out var blockId, out error)) return false;
            if (!DistrictMembershipId.TryParse(idText, out var id)) { error = Invalid(pointer + "/id", "The membership ID has an invalid typed prefix or UUID."); return false; }
            if (!DistrictId.TryParse(districtText, out var districtId)) { error = Invalid(pointer + "/districtId", "The District ID has an invalid typed prefix or UUID."); return false; }
            values.Add(new AuthoredDistrictMembership(id, districtId, blockId));
            index++;
        }
        error = null;
        return true;
    }

    private static bool TryReadBuildingDetails(JsonElement authored, out List<BuildingDetails> values, out CityAuthoringCodecResult? error)
    {
        values = new List<BuildingDetails>();
        if (!TryGetArray(authored, "buildingDetails", "/authored/buildingDetails", out var array, out error)) return false;
        var index = 0;
        foreach (var element in array.EnumerateArray())
        {
            var pointer = "/authored/buildingDetails/" + index.ToString(CultureInfo.InvariantCulture);
            if (element.ValueKind != JsonValueKind.Object) { error = Invalid(pointer, "BuildingDetails must be an object."); return false; }
            var shape = ValidateProperties(element, new[] { "buildingId" }, new[] { "name", "description" }, pointer);
            if (shape is not null) { error = shape; return false; }
            if (!ReadString(element, "buildingId", pointer + "/buildingId", out var buildingId, out error)) return false;
            if (!ReadOptionalString(element, "name", pointer + "/name", out var name, out error) ||
                !ReadOptionalString(element, "description", pointer + "/description", out var description, out error)) return false;
            values.Add(new BuildingDetails(buildingId, name, description));
            index++;
        }
        error = null;
        return true;
    }

    private static bool TryReadUses(JsonElement authored, out List<AuthoredUse> values, out CityAuthoringCodecResult? error)
    {
        values = new List<AuthoredUse>();
        if (!TryGetArray(authored, "uses", "/authored/uses", out var array, out error)) return false;
        var index = 0;
        foreach (var element in array.EnumerateArray())
        {
            var pointer = "/authored/uses/" + index.ToString(CultureInfo.InvariantCulture);
            if (element.ValueKind != JsonValueKind.Object) { error = Invalid(pointer, "A Use must be an object."); return false; }
            var shape = ValidateProperties(element, new[] { "id", "buildingId", "purpose" }, new[] { "description" }, pointer);
            if (shape is not null) { error = shape; return false; }
            if (!ReadString(element, "id", pointer + "/id", out var idText, out error) ||
                !ReadString(element, "buildingId", pointer + "/buildingId", out var buildingId, out error) ||
                !ReadString(element, "purpose", pointer + "/purpose", out var purpose, out error) ||
                !ReadOptionalString(element, "description", pointer + "/description", out var description, out error)) return false;
            if (!UseId.TryParse(idText, out var id)) { error = Invalid(pointer + "/id", "The Use ID has an invalid typed prefix or UUID."); return false; }
            values.Add(new AuthoredUse(id, buildingId, purpose, description));
            index++;
        }
        error = null;
        return true;
    }

    private static bool TryReadEstablishments(JsonElement authored, out List<AuthoredEstablishment> values, out CityAuthoringCodecResult? error)
    {
        values = new List<AuthoredEstablishment>();
        if (!TryGetArray(authored, "establishments", "/authored/establishments", out var array, out error)) return false;
        var index = 0;
        foreach (var element in array.EnumerateArray())
        {
            var pointer = "/authored/establishments/" + index.ToString(CultureInfo.InvariantCulture);
            if (element.ValueKind != JsonValueKind.Object) { error = Invalid(pointer, "An Establishment must be an object."); return false; }
            var shape = ValidateProperties(element, new[] { "id", "name", "kind" }, new[] { "description" }, pointer);
            if (shape is not null) { error = shape; return false; }
            if (!ReadString(element, "id", pointer + "/id", out var idText, out error) ||
                !ReadString(element, "name", pointer + "/name", out var name, out error) ||
                !ReadString(element, "kind", pointer + "/kind", out var kindText, out error) ||
                !ReadOptionalString(element, "description", pointer + "/description", out var description, out error)) return false;
            if (!EstablishmentId.TryParse(idText, out var id)) { error = Invalid(pointer + "/id", "The Establishment ID has an invalid typed prefix or UUID."); return false; }
            var kind = kindText switch
            {
                "shop" => EstablishmentKind.Shop,
                "tavern" => EstablishmentKind.Tavern,
                _ => (EstablishmentKind)(-1)
            };
            if ((int)kind < 0) { error = Invalid(pointer + "/kind", "Establishment kind must be shop or tavern."); return false; }
            values.Add(new AuthoredEstablishment(id, name, kind, description));
            index++;
        }
        error = null;
        return true;
    }

    private static bool TryReadOperatesAt(JsonElement authored, out List<AuthoredOperatesAt> values, out CityAuthoringCodecResult? error)
    {
        values = new List<AuthoredOperatesAt>();
        if (!TryGetArray(authored, "operatesAt", "/authored/operatesAt", out var array, out error)) return false;
        var index = 0;
        foreach (var element in array.EnumerateArray())
        {
            var pointer = "/authored/operatesAt/" + index.ToString(CultureInfo.InvariantCulture);
            if (!TryShape(element, new[] { "id", "establishmentId", "buildingId" }, Array.Empty<string>(), pointer, out error) ||
                !ReadString(element, "id", pointer + "/id", out var idText, out error) ||
                !ReadString(element, "establishmentId", pointer + "/establishmentId", out var establishmentText, out error) ||
                !ReadString(element, "buildingId", pointer + "/buildingId", out var buildingId, out error)) return false;
            if (!OperatesAtId.TryParse(idText, out var id)) { error = Invalid(pointer + "/id", "The OperatesAt ID has an invalid typed prefix or UUID."); return false; }
            if (!EstablishmentId.TryParse(establishmentText, out var establishmentId)) { error = Invalid(pointer + "/establishmentId", "The Establishment ID has an invalid typed prefix or UUID."); return false; }
            values.Add(new AuthoredOperatesAt(id, establishmentId, buildingId));
            index++;
        }
        error = null;
        return true;
    }

    private static bool TryShape(JsonElement element, string[] required, string[] optional, string pointer, out CityAuthoringCodecResult? error)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            error = Invalid(pointer, "A record must be an object.");
            return false;
        }
        error = ValidateProperties(element, required, optional, pointer);
        return error is null;
    }

    private static CityAuthoringCodecResult? ValidateProperties(JsonElement element, string[] required, string[] optional, string pointer)
    {
        var allowed = new HashSet<string>(required.Concat(optional), StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
            if (!allowed.Contains(property.Name))
                return Invalid(pointer + "/" + EscapePointer(property.Name), "Unknown properties are not allowed by the closed companion schema.");
        foreach (var name in required)
            if (!element.TryGetProperty(name, out _))
                return Invalid(pointer + "/" + name, "A required property is missing.");
        return null;
    }

    private static bool TryGetObject(JsonElement parent, string name, string pointer, out JsonElement value, out CityAuthoringCodecResult? error)
    {
        if (!parent.TryGetProperty(name, out value) || value.ValueKind != JsonValueKind.Object)
        {
            error = Invalid(pointer, "A required object is missing or has the wrong type.");
            return false;
        }
        error = null;
        return true;
    }

    private static bool TryGetArray(JsonElement parent, string name, string pointer, out JsonElement value, out CityAuthoringCodecResult? error)
    {
        if (!parent.TryGetProperty(name, out value) || value.ValueKind != JsonValueKind.Array)
        {
            error = Invalid(pointer, "A required array is missing or has the wrong type.");
            return false;
        }
        error = null;
        return true;
    }

    private static bool ReadString(JsonElement parent, string name, string pointer, out string value, out CityAuthoringCodecResult? error)
    {
        value = string.Empty;
        if (!parent.TryGetProperty(name, out var element) || element.ValueKind != JsonValueKind.String || element.GetString() is null)
        {
            error = Invalid(pointer, "A required string is missing or has the wrong type.");
            return false;
        }
        value = element.GetString()!;
        error = null;
        return true;
    }

    private static bool ReadOptionalString(JsonElement parent, string name, string pointer, out string? value, out CityAuthoringCodecResult? error)
    {
        value = null;
        if (!parent.TryGetProperty(name, out var element)) { error = null; return true; }
        if (element.ValueKind != JsonValueKind.String || element.GetString() is null)
        {
            error = Invalid(pointer, "An optional string must be omitted when absent and cannot be null.");
            return false;
        }
        value = element.GetString();
        error = null;
        return true;
    }

    private static bool ReadInt32(JsonElement parent, string name, string pointer, out int value, out CityAuthoringCodecResult? error)
    {
        value = 0;
        if (!parent.TryGetProperty(name, out var element) || element.ValueKind != JsonValueKind.Number || !element.TryGetInt32(out value))
        {
            error = Invalid(pointer, "A required 32-bit integer is missing or has the wrong type.");
            return false;
        }
        error = null;
        return true;
    }

    private static bool HasDuplicateProperty(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
                if (!names.Add(property.Name) || HasDuplicateProperty(property.Value)) return true;
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray()) if (HasDuplicateProperty(item)) return true;
        }
        return false;
    }

    private static string EscapePointer(string value) => value.Replace("~", "~0", StringComparison.Ordinal).Replace("/", "~1", StringComparison.Ordinal);
    private static CityAuthoringCodecResult Invalid(string pointer, string message) =>
        CityAuthoringCodecResult.Failure("city.authoring-invalid-document", pointer, message);
}
