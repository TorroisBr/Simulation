using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace WorldAtlas.Desktop.Live;

internal sealed record LiveHostReply(long Id, string Status, byte[] Body);

internal static class LiveHostProtocol
{
    internal const int MaximumHeaderBytes = 1024;
    internal const int MaximumBodyBytes = 4 * 1024 * 1024;

    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private static readonly HashSet<string> ReplyStatuses = new(StringComparer.Ordinal)
    {
        "captured", "start-rejected", "protocol-rejected", "rejected-before-advance",
        "advance-unsuccessful", "advanced-observation-unavailable", "stopped"
    };

    public static byte[] EncodeRequest(long id, string operation, string? runId = null,
        long? absoluteDay = null, long? completedSequence = null)
    {
        if (!IsCanonicalPositiveInt64(id.ToString(CultureInfo.InvariantCulture)) ||
            operation is not ("start" or "advance-one-day" or "stop"))
        {
            throw new ArgumentException("The live-host request identity or operation is invalid.");
        }

        if (operation == "start")
        {
            if (runId is not null || absoluteDay.HasValue || completedSequence.HasValue)
            {
                throw new ArgumentException("A start request must have null run and boundary fields.");
            }
        }
        else if (!IsCanonicalRunId(runId) || !absoluteDay.HasValue || absoluteDay <= 0 ||
                 !completedSequence.HasValue || completedSequence <= 0)
        {
            throw new ArgumentException("An active-run request requires a run and positive last boundary.");
        }

        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WriteNumber("version", 1);
            writer.WriteString("id", id.ToString(CultureInfo.InvariantCulture));
            writer.WriteString("operation", operation);
            if (runId is null) writer.WriteNull("runId"); else writer.WriteString("runId", runId);
            if (absoluteDay is null) writer.WriteNull("absoluteDay"); else writer.WriteString("absoluteDay", absoluteDay.Value.ToString(CultureInfo.InvariantCulture));
            if (completedSequence is null) writer.WriteNull("completedSequence"); else writer.WriteString("completedSequence", completedSequence.Value.ToString(CultureInfo.InvariantCulture));
            writer.WriteEndObject();
        }

        return EncodeFrame(stream.ToArray(), []);
    }

    public static async Task WriteRequestAsync(Stream destination, long id, string operation,
        string? runId = null, long? absoluteDay = null, long? completedSequence = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(destination);
        var frame = EncodeRequest(id, operation, runId, absoluteDay, completedSequence);
        await destination.WriteAsync(frame, cancellationToken).ConfigureAwait(false);
        await destination.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    public static async Task<LiveHostReply> ReadReplyAsync(Stream source, long expectedId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        var prefix = new byte[8];
        await ReadExactlyAsync(source, prefix, cancellationToken).ConfigureAwait(false);
        var headerLength = BinaryPrimitives.ReadUInt32BigEndian(prefix.AsSpan(0, 4));
        var bodyLength = BinaryPrimitives.ReadUInt32BigEndian(prefix.AsSpan(4, 4));
        if (headerLength is 0 or > MaximumHeaderBytes || bodyLength > MaximumBodyBytes)
        {
            throw new InvalidDataException("The live-host frame exceeds the v1 size bounds.");
        }

        var headerBytes = new byte[(int)headerLength];
        var body = new byte[(int)bodyLength];
        await ReadExactlyAsync(source, headerBytes, cancellationToken).ConfigureAwait(false);
        await ReadExactlyAsync(source, body, cancellationToken).ConfigureAwait(false);
        var header = ParseReplyHeader(headerBytes);
        if (header.Id != expectedId)
        {
            throw new InvalidDataException("The live-host reply ID is stale or out of order.");
        }

        if (header.Status == "captured" ? body.Length == 0 : body.Length != 0)
        {
            throw new InvalidDataException("The live-host reply body does not match its status.");
        }

        return new LiveHostReply(header.Id, header.Status, body);
    }

    internal static byte[] EncodeFrame(ReadOnlySpan<byte> header, ReadOnlySpan<byte> body)
    {
        if (header.Length is 0 or > MaximumHeaderBytes || body.Length > MaximumBodyBytes)
        {
            throw new InvalidDataException("The live-host frame exceeds the v1 size bounds.");
        }

        var frame = new byte[checked(8 + header.Length + body.Length)];
        BinaryPrimitives.WriteUInt32BigEndian(frame.AsSpan(0, 4), (uint)header.Length);
        BinaryPrimitives.WriteUInt32BigEndian(frame.AsSpan(4, 4), (uint)body.Length);
        header.CopyTo(frame.AsSpan(8));
        body.CopyTo(frame.AsSpan(8 + header.Length));
        return frame;
    }

    private static (long Id, string Status) ParseReplyHeader(byte[] bytes)
    {
        if (bytes.AsSpan().StartsWith(new byte[] { 0xef, 0xbb, 0xbf }) ||
            bytes.AsSpan().IndexOfAny((byte)'\r', (byte)'\n') >= 0)
        {
            throw new InvalidDataException("The live-host header contains a BOM or line break.");
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(StrictUtf8.GetString(bytes), new JsonDocumentOptions { MaxDepth = 4 });
        }
        catch (Exception exception) when (exception is JsonException or DecoderFallbackException)
        {
            throw new InvalidDataException("The live-host header is not strict UTF-8 JSON.", exception);
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException("The live-host header must be a JSON object.");
            }

            var values = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
            foreach (var property in root.EnumerateObject())
            {
                if (property.Name is not ("version" or "id" or "status") || !values.TryAdd(property.Name, property.Value))
                {
                    throw new InvalidDataException("The live-host header has duplicate or unexpected fields.");
                }
            }

            if (values.Count != 3 || !values["version"].TryGetInt32(out var version) || version != 1 ||
                values["id"].ValueKind != JsonValueKind.String ||
                !IsCanonicalPositiveInt64(values["id"].GetString()) ||
                values["status"].ValueKind != JsonValueKind.String)
            {
                throw new InvalidDataException("The live-host header has invalid v1 fields.");
            }

            var status = values["status"].GetString()!;
            if (!ReplyStatuses.Contains(status))
            {
                throw new InvalidDataException("The live-host reply status is not defined by v1.");
            }

            return (long.Parse(values["id"].GetString()!, CultureInfo.InvariantCulture), status);
        }
    }

    private static bool IsCanonicalPositiveInt64(string? value) =>
        !string.IsNullOrEmpty(value) && value[0] is >= '1' and <= '9' &&
        value.All(character => character is >= '0' and <= '9') &&
        long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) &&
        parsed > 0 && parsed.ToString(CultureInfo.InvariantCulture) == value;

    private static bool IsCanonicalRunId(string? value) =>
        value is { Length: 36 } && value.StartsWith("run:", StringComparison.Ordinal) &&
        Guid.TryParseExact(value[4..], "N", out var parsed) && parsed != Guid.Empty &&
        StringComparer.Ordinal.Equals(value, "run:" + parsed.ToString("N").ToLowerInvariant());

    private static async Task ReadExactlyAsync(Stream source, byte[] destination, CancellationToken cancellationToken)
    {
        var offset = 0;
        while (offset < destination.Length)
        {
            var read = await source.ReadAsync(destination.AsMemory(offset), cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                throw new EndOfStreamException("The live-host response ended inside a frame.");
            }

            offset += read;
        }
    }
}
