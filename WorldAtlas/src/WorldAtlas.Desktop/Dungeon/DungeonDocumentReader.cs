using System.Security.Cryptography;
using Dungeon.Core;
using Dungeon.ProjectFiles;

namespace WorldAtlas.Desktop.Dungeon;

public sealed class DungeonViewerOpenException : Exception
{
    public string Code { get; }
    public string DiagnosticPath { get; }

    public DungeonViewerOpenException(string code, string diagnosticPath, string message)
        : base(message)
    {
        Code = code;
        DiagnosticPath = diagnosticPath;
    }
}

public sealed class DungeonDocumentReader
{
    private readonly ProjectJsonCodec _codec = new();
    private readonly Func<DungeonDocument, MapScene> _sceneBuilder;

    public DungeonDocumentReader()
        : this(DungeonSceneBuilder.Build)
    {
    }

    internal DungeonDocumentReader(Func<DungeonDocument, MapScene> sceneBuilder)
    {
        ArgumentNullException.ThrowIfNull(sceneBuilder);
        _sceneBuilder = sceneBuilder;
    }

    public async Task<DungeonViewerSnapshot> ReadFileAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        byte[] bytes;
        await using (var stream = new FileStream(
                         path,
                         FileMode.Open,
                         FileAccess.Read,
                         FileShare.Read,
                         bufferSize: 64 * 1024,
                         FileOptions.Asynchronous | FileOptions.SequentialScan))
        {
            var initialLength = stream.Length;
            bytes = await ReadStableSnapshotAsync(stream, initialLength, () => stream.Length, cancellationToken)
                .ConfigureAwait(false);
        }

        cancellationToken.ThrowIfCancellationRequested();
        return await Task.Run(() => BuildSnapshot(bytes), cancellationToken).ConfigureAwait(false);
    }

    public DungeonViewerSnapshot ReadBytes(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        return BuildSnapshot(bytes);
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
            throw new ArgumentException("The selected file stream is not readable.", nameof(stream));
        }

        if (lengthBefore < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(lengthBefore));
        }

        var maximumBytes = DocumentLimits.MaxProjectBytes;
        var maximumRead = maximumBytes + 1;
        using var output = new MemoryStream((int)Math.Clamp(lengthBefore, 0, maximumRead));
        var buffer = new byte[Math.Min(64 * 1024, maximumRead)];

        while (output.Length < maximumRead)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var remaining = maximumRead - (int)output.Length;
            var requested = Math.Min(buffer.Length, remaining);
            var count = await stream.ReadAsync(buffer.AsMemory(0, requested), cancellationToken).ConfigureAwait(false);
            if (count == 0)
            {
                break;
            }

            output.Write(buffer, 0, count);
        }

        if (output.Length > maximumBytes)
        {
            throw new DungeonViewerOpenException("project.size", "", "The selected document exceeds the 4 MiB read limit.");
        }

        var finalLength = lengthAfter();
        if (lengthBefore != finalLength || output.Length != finalLength)
        {
            throw new DungeonViewerOpenException("file.changed", "", "The selected document changed while it was being read. Open a stable copy.");
        }

        return output.ToArray();
    }

    private DungeonViewerSnapshot BuildSnapshot(byte[] bytes)
    {
        if (bytes.Length > DocumentLimits.MaxProjectBytes)
        {
            throw new DungeonViewerOpenException("project.size", "", "The selected document exceeds the 4 MiB read limit.");
        }

        var result = _codec.ReadAndValidate(bytes);
        if (!result.Success || result.Value is null)
        {
            var diagnostic = result.Diagnostics.FirstOrDefault();
            throw diagnostic is null
                ? new DungeonViewerOpenException("project.invalid", "", "Dungeon validation failed.")
                : new DungeonViewerOpenException(
                    Clean(diagnostic.Code, 96),
                    Clean(diagnostic.Path, 180),
                    Clean(diagnostic.Message, 420));
        }

        var document = result.Value ?? throw new DungeonViewerOpenException(
            "project.invalid", "", "Dungeon validation completed without a document.");
        ValidateViewerAdmission(document);
        var scene = _sceneBuilder(document);
        var bounds = ValidateSceneCoverage(document, scene);
        var canonical = _codec.WriteCanonical(document);
        return new DungeonViewerSnapshot(
            document,
            scene,
            Convert.ToHexString(SHA256.HashData(canonical)).ToLowerInvariant(),
            Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(),
            bounds);
    }

    private static void ValidateViewerAdmission(DungeonDocument document)
    {
        if (!StringComparer.Ordinal.Equals(document.Format, "dungeon.studio.project"))
        {
            throw new DungeonViewerOpenException("format.unsupported", "format", "Only native Dungeon Studio project documents are supported.");
        }

        if (document.SchemaVersion is < 1 or > 5)
        {
            throw new DungeonViewerOpenException("version.unsupported", "schemaVersion", "The document schema is outside the supported range 1 through 5.");
        }

        var expectedProfile = document.SchemaVersion == 1
            ? "rectangular-single-floor/v1"
            : "simple-polygon-single-floor/v1";
        if (!StringComparer.Ordinal.Equals(document.GeometryProfile, expectedProfile))
        {
            throw new DungeonViewerOpenException("geometry.unsupported", "geometryProfile", "The document geometry profile is not supported by this Viewer.");
        }

        if (document.DocumentState != DungeonDocumentState.Validated)
        {
            throw new DungeonViewerOpenException("document.state", "documentState", "Only a strictly validated Dungeon document can be viewed.");
        }

        if (document.Floors.Count != 1 || document.Floors[0].ElevationCm != 0)
        {
            throw new DungeonViewerOpenException("floor.unsupported", "floors", "The Viewer supports one floor at elevation zero.");
        }

        var origin = document.Origin;
        var supportedOrigin =
            (StringComparer.Ordinal.Equals(origin.GeneratorId, DungeonCombGenerator.GeneratorId)
             && origin.GeneratorVersion == DungeonCombGenerator.GeneratorVersion)
            || NetworkDungeonGenerator.TryGetProfile(origin.GeneratorId, origin.GeneratorVersion, out _)
            || SpatialNetworkDungeonGenerator.TryGetProfile(origin.GeneratorId, origin.GeneratorVersion, out _);
        if (!supportedOrigin)
        {
            throw new DungeonViewerOpenException("origin.unsupported", "origin", "The reported generator identity is outside the supported Viewer scope.");
        }
    }

    private static DungeonViewportBounds ValidateSceneCoverage(DungeonDocument document, MapScene scene)
    {
        var roomFills = scene.Fills.Where(fill => !fill.IsCorridor).ToArray();
        var corridorFills = scene.Fills.Where(fill => fill.IsCorridor).ToArray();

        RequireExactIds(
            roomFills.Select(fill => fill.OwnerId),
            document.Rooms.Select(room => room.Id),
            "scene.room-coverage",
            "rooms");
        RequireExactIds(
            corridorFills.Select(fill => fill.OwnerId),
            document.Corridors.Select(corridor => corridor.Id),
            "scene.passage-coverage",
            "corridors");

        if (document.Corridors.Count != document.Connections.Count
            || document.Corridors.GroupBy(corridor => corridor.ConnectionId, StringComparer.Ordinal).Any(group => group.Count() != 1))
        {
            throw new DungeonViewerOpenException("scene.passage-mapping", "corridors", "Each logical passage must have one visible corridor.");
        }

        var corridorConnections = corridorFills.Select(fill => fill.ConnectionId).ToArray();
        RequireExactIds(corridorConnections, document.Connections.Select(connection => connection.Id),
            "scene.passage-identity", "connections");

        var expectedLabels = document.Rooms.Select(room => room.Id);
        RequireExactIds(scene.Labels.Select(label => label.RoomId), expectedLabels,
            "scene.room-labels", "rooms");

        RequireExactIds(scene.Doors.Select(door => door.Id), document.Doors.Select(door => door.Id),
            "scene.door-coverage", "doors");

        var expectedSplineCount = document.Corridors.Count(corridor => corridor.Route.Mode == CorridorRouteMode.Spline);
        if (scene.SplineCenterlines.Count != expectedSplineCount || scene.SplineCenterlines.Any(path => !path.HasReliableFootprint))
        {
            throw new DungeonViewerOpenException("scene.spline-footprint", "corridors", "A spline passage has no reliable visible footprint.");
        }

        RequireOwnerCoverage(scene.Walls.Select(wall => wall.OwnerId),
            document.Rooms.Select(room => room.Id).Concat(document.Corridors.Select(corridor => corridor.Id)),
            "scene.wall-coverage", "rooms");

        var visiblePoints = scene.Fills.SelectMany(fill => fill.Points).ToArray();
        if (visiblePoints.Length == 0)
        {
            throw new DungeonViewerOpenException("scene.bounds", "rooms", "The validated document produced no visible geometry.");
        }

        var minX = visiblePoints.Min(point => (double)point.X);
        var minY = visiblePoints.Min(point => (double)point.Y);
        var maxX = visiblePoints.Max(point => (double)point.X);
        var maxY = visiblePoints.Max(point => (double)point.Y);
        if (!double.IsFinite(minX) || !double.IsFinite(minY) || !double.IsFinite(maxX) || !double.IsFinite(maxY)
            || maxX <= minX || maxY <= minY)
        {
            throw new DungeonViewerOpenException("scene.bounds", "rooms", "The validated document has empty or non-finite visible bounds.");
        }

        return new DungeonViewportBounds(minX, minY, maxX, maxY);
    }

    private static void RequireExactIds(IEnumerable<string?> actual, IEnumerable<string> expected, string code, string path)
    {
        var actualIds = actual.ToArray();
        var expectedIds = expected.ToArray();
        if (actualIds.Any(id => string.IsNullOrWhiteSpace(id))
            || actualIds.Length != actualIds.Distinct(StringComparer.Ordinal).Count()
            || actualIds.Length != expectedIds.Length
            || !actualIds.ToHashSet(StringComparer.Ordinal).SetEquals(expectedIds))
        {
            throw new DungeonViewerOpenException(code, path, "The validated document did not produce the exact expected scene identities.");
        }
    }

    private static void RequireOwnerCoverage(IEnumerable<string?> actual, IEnumerable<string> expected, string code, string path)
    {
        var actualOwners = actual.ToArray();
        var expectedOwners = expected.ToHashSet(StringComparer.Ordinal);
        var actualOwnerSet = actualOwners.Where(owner => owner is not null).Select(owner => owner!).ToHashSet(StringComparer.Ordinal);
        if (actualOwners.Length == 0
            || actualOwners.Any(owner => string.IsNullOrWhiteSpace(owner))
            || !actualOwnerSet.SetEquals(expectedOwners))
        {
            throw new DungeonViewerOpenException(code, path, "The validated document did not produce visible walls for every room and corridor.");
        }
    }

    private static string Clean(string? value, int maximumLength)
    {
        var safe = new string((value ?? "").Select(character => char.IsControl(character) ? ' ' : character).ToArray()).Trim();
        if (safe.Length > maximumLength)
        {
            safe = safe[..maximumLength];
        }

        return safe;
    }
}
