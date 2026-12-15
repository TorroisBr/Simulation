using System.Security.Cryptography;
using City.Core;
using City.ProjectFiles;

namespace WorldAtlas.Desktop.City;

public sealed class CityDocumentReader
{
    public static bool SupportsPath(string? path) =>
        !string.IsNullOrWhiteSpace(path)
        && Path.GetFileName(path).EndsWith(".city.json", StringComparison.OrdinalIgnoreCase);

    public async Task<CityViewerSnapshot> ReadFileAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!SupportsPath(path))
        {
            throw new CityViewerOpenException("city.path-unsupported", "/", "Choose a local City document with the .city.json suffix.");
        }

        byte[] bytes;
        try
        {
            await using var stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 16 * 1024,
                FileOptions.Asynchronous | FileOptions.SequentialScan);
            var lengthBefore = stream.Length;
            bytes = await ReadStableSnapshotAsync(stream, lengthBefore, () => stream.Length, cancellationToken).ConfigureAwait(false);
        }
        catch (CityViewerOpenException)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            throw new CityViewerOpenException("city.io", "/", "The selected City file could not be read. Verify access and choose a stable local file.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        return DecodeSnapshot(bytes);
    }

    public CityViewerSnapshot ReadBytes(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length > CityContract.MaximumFileBytes)
        {
            throw new CityViewerOpenException("city.file-too-large", "/", "The City document exceeds the 65,536-byte read limit.");
        }

        return DecodeSnapshot(bytes.ToArray());
    }

    public static async Task<byte[]> ReadStableSnapshotAsync(
        Stream stream,
        long lengthBefore,
        Func<long> lengthAfter,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(lengthAfter);
        if (!stream.CanRead)
        {
            throw new ArgumentException("The selected City stream is not readable.", nameof(stream));
        }

        if (lengthBefore < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(lengthBefore));
        }

        var maximumRead = CityContract.MaximumFileBytes + 1;
        using var output = new MemoryStream((int)Math.Clamp(lengthBefore, 0, maximumRead));
        var buffer = new byte[Math.Min(16 * 1024, maximumRead)];
        while (output.Length < maximumRead)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var remaining = maximumRead - (int)output.Length;
            var read = await stream.ReadAsync(buffer.AsMemory(0, Math.Min(buffer.Length, remaining)), cancellationToken)
                .ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }

            output.Write(buffer, 0, read);
        }

        if (output.Length > CityContract.MaximumFileBytes)
        {
            throw new CityViewerOpenException("city.file-too-large", "/", "The City document exceeds the 65,536-byte read limit.");
        }

        var afterLength = lengthAfter();
        if (lengthBefore != afterLength || output.Length != afterLength)
        {
            throw new CityViewerOpenException("city.file-changed", "/", "The selected City file changed while it was being read. Choose a stable local copy.");
        }

        return output.ToArray();
    }

    private static CityViewerSnapshot DecodeSnapshot(byte[] bytes)
    {
        var result = CityProjectCodec.TryDecode(bytes);
        if (!result.Succeeded || result.Document is null || string.IsNullOrWhiteSpace(result.ResultSha256))
        {
            var error = result.Error;
            throw new CityViewerOpenException(
                error?.Code ?? "city.invalid-document",
                Clean(error?.Pointer, 180),
                Clean(error?.Message, 420) is { Length: > 0 } message
                    ? message
                    : "The City codec did not return a complete validated document and digest.");
        }

        var inputDigest = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        return CityViewerSnapshot.Create(result.Document, result.ResultSha256, inputDigest);
    }

    private static string Clean(string? value, int maximumLength)
    {
        var clean = new string((value ?? string.Empty)
            .Select(character => char.IsControl(character) ? ' ' : character)
            .ToArray()).Trim();
        return clean.Length > maximumLength ? clean[..maximumLength] : clean;
    }
}
