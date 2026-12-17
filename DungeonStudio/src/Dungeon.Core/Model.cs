using System.Collections.ObjectModel;

namespace Dungeon.Core;

public readonly struct PointCm : IEquatable<PointCm>, IComparable<PointCm>
{
    public int X { get; }
    public int Y { get; }
    public PointCm(int x, int y) { X = x; Y = y; }
    public int CompareTo(PointCm other) { var x = X.CompareTo(other.X); return x != 0 ? x : Y.CompareTo(other.Y); }
    public bool Equals(PointCm other) => X == other.X && Y == other.Y;
    public override bool Equals(object? obj) => obj is PointCm point && Equals(point);
    public override int GetHashCode() => unchecked((X * 397) ^ Y);
    public static bool operator ==(PointCm left, PointCm right) => left.Equals(right);
    public static bool operator !=(PointCm left, PointCm right) => !left.Equals(right);
}

public sealed class PolygonCm
{
    public IReadOnlyList<PointCm> Vertices { get; }
    public PolygonCm(IEnumerable<PointCm> vertices) => Vertices = Array.AsReadOnly(vertices.ToArray());
}

public enum RoomRole { Entrance, Exit, Room }
public enum DungeonDocumentState { Draft, Validated }

public sealed class RoomContent
{
    public string Label { get; }
    public IReadOnlyList<string> Tags { get; }
    public RoomContent(string label, IEnumerable<string> tags)
    {
        Label = label;
        Tags = Array.AsReadOnly(tags.ToArray());
    }
}

public sealed class FloorModel
{
    public string Id { get; }
    public int ElevationCm { get; }
    public string Label { get; }
    public FloorModel(string id, int elevationCm, string label) { Id = id; ElevationCm = elevationCm; Label = label; }
}

public sealed class RoomModel
{
    public string Id { get; }
    public string FloorId { get; }
    public PolygonCm Polygon { get; }
    public RoomRole Role { get; }
    public string? ParentRoomId { get; }
    public string RoomDefinitionId { get; }
    public RoomContent ContentSnapshot { get; }
    public string? LabelOverride { get; }

    public RoomModel(string id, string floorId, PolygonCm polygon, RoomRole role, string? parentRoomId,
        string roomDefinitionId, RoomContent contentSnapshot, string? labelOverride)
    {
        Id = id; FloorId = floorId; Polygon = polygon; Role = role; ParentRoomId = parentRoomId;
        RoomDefinitionId = roomDefinitionId; ContentSnapshot = contentSnapshot; LabelOverride = labelOverride;
    }
    public string DisplayLabel => LabelOverride ?? ContentSnapshot.Label;
    public RoomModel WithLabelOverride(string? label) => new(Id, FloorId, Polygon, Role, ParentRoomId, RoomDefinitionId, ContentSnapshot, label);
    public RoomModel WithPolygon(PolygonCm polygon) => new(Id, FloorId, polygon, Role, ParentRoomId, RoomDefinitionId, ContentSnapshot, LabelOverride);
    public RoomModel WithRole(RoomRole role) => new(Id, FloorId, Polygon, role, ParentRoomId, RoomDefinitionId, ContentSnapshot, LabelOverride);
}

public sealed class ConnectionModel
{
    public string Id { get; }
    public string FromRoomId { get; }
    public string ToRoomId { get; }
    public ConnectionModel(string id, string fromRoomId, string toRoomId) { Id = id; FromRoomId = fromRoomId; ToRoomId = toRoomId; }
}

public sealed class CorridorModel
{
    public string Id { get; }
    public string ConnectionId { get; }
    public string FloorId { get; }
    public PolygonCm Polygon { get; }
    public CorridorRoute Route { get; }
    public CorridorModel(string id, string connectionId, string floorId, PolygonCm polygon, CorridorRoute? route = null)
    { Id = id; ConnectionId = connectionId; FloorId = floorId; Polygon = polygon; Route = route ?? CorridorRoute.Automatic(); }
    public CorridorModel WithGeometry(PolygonCm polygon, CorridorRoute route) => new(Id, ConnectionId, FloorId, polygon, route);
}

public enum CorridorRouteMode { Automatic, Manual, Fixed, Spline }

/// <summary>A map point in integer half-centimeter units, used for exact portal centers.</summary>
public readonly struct PointHalfCm : IEquatable<PointHalfCm>
{
    public int X2 { get; }
    public int Y2 { get; }
    public PointHalfCm(int x2, int y2) { X2 = x2; Y2 = y2; }
    public bool Equals(PointHalfCm other) => X2 == other.X2 && Y2 == other.Y2;
    public override bool Equals(object? obj) => obj is PointHalfCm point && Equals(point);
    public override int GetHashCode() => unchecked((X2 * 397) ^ Y2);
    public static bool operator ==(PointHalfCm left, PointHalfCm right) => left.Equals(right);
    public static bool operator !=(PointHalfCm left, PointHalfCm right) => !left.Equals(right);
}

/// <summary>One cubic Bézier span in half-centimeter map coordinates.</summary>
public readonly struct CubicBezierSegment
{
    public PointHalfCm Start { get; }
    public PointHalfCm Control1 { get; }
    public PointHalfCm Control2 { get; }
    public PointHalfCm End { get; }

    public CubicBezierSegment(PointHalfCm start, PointHalfCm control1, PointHalfCm control2, PointHalfCm end)
    { Start = start; Control1 = control1; Control2 = control2; End = end; }
}

/// <summary>Authoring state for a passage centerline. Automatic bends are runtime hints only.</summary>
public sealed class CorridorRoute
{
    public CorridorRouteMode Mode { get; }
    public IReadOnlyList<PointCm> Bends { get; }
    public IReadOnlyList<CubicBezierSegment> SplineSegments { get; }

    public CorridorRoute(CorridorRouteMode mode, IEnumerable<PointCm>? bends = null,
        IEnumerable<CubicBezierSegment>? splineSegments = null)
    {
        Mode = mode;
        Bends = Array.AsReadOnly((bends ?? Array.Empty<PointCm>()).ToArray());
        SplineSegments = Array.AsReadOnly((splineSegments ?? Array.Empty<CubicBezierSegment>())
            .Take(DocumentLimits.MaxSplineSpans + 1).ToArray());
    }

    public static CorridorRoute Automatic(IEnumerable<PointCm>? bends = null) => new(CorridorRouteMode.Automatic, bends);
    public static CorridorRoute Manual(IEnumerable<PointCm> bends) => new(CorridorRouteMode.Manual, bends);
    public static CorridorRoute Fixed() => new(CorridorRouteMode.Fixed);
    public static CorridorRoute Spline(IEnumerable<CubicBezierSegment> segments) =>
        new(CorridorRouteMode.Spline, splineSegments: segments);
}

public sealed class DoorModel
{
    public string Id { get; }
    public string RoomId { get; }
    public string CorridorId { get; }
    public string FloorId { get; }
    public PointCm A { get; }
    public PointCm B { get; }
    public string DoorDefinitionId { get; }
    public DoorModel(string id, string roomId, string corridorId, string floorId, PointCm a, PointCm b, string doorDefinitionId)
    { Id = id; RoomId = roomId; CorridorId = corridorId; FloorId = floorId; A = a; B = b; DoorDefinitionId = doorDefinitionId; }
}

public sealed class GenerationOrigin
{
    public string GeneratorId { get; }
    public int GeneratorVersion { get; }
    public string RulesRevision { get; }
    public string DungeonTypeId { get; }
    public long Seed { get; }
    public string RequestDigest { get; }
    public string PackLockFingerprint { get; }
    public string GenerationResultDigest { get; }
    public GenerationOrigin(string generatorId, int generatorVersion, string rulesRevision, string dungeonTypeId,
        long seed, string requestDigest, string packLockFingerprint, string generationResultDigest)
    {
        GeneratorId = generatorId; GeneratorVersion = generatorVersion; RulesRevision = rulesRevision;
        DungeonTypeId = dungeonTypeId; Seed = seed; RequestDigest = requestDigest;
        PackLockFingerprint = packLockFingerprint; GenerationResultDigest = generationResultDigest;
    }
    public GenerationOrigin WithResultDigest(string digest) => new(GeneratorId, GeneratorVersion, RulesRevision,
        DungeonTypeId, Seed, RequestDigest, PackLockFingerprint, digest);
}

public sealed class PackLockEntry
{
    public string PackId { get; }
    public string Version { get; }
    public string Sha256 { get; }
    public PackLockEntry(string packId, string version, string sha256) { PackId = packId; Version = version; Sha256 = sha256; }
}

public sealed class MapAppearance
{
    public string StyleId { get; }
    public string Background { get; }
    public string RoomFill { get; }
    public string CorridorFill { get; }
    public string WallColor { get; }
    public string DoorColor { get; }
    public string LabelColor { get; }
    public string GridColor { get; }
    public MapAppearance(string styleId, string background, string roomFill, string corridorFill,
        string wallColor, string doorColor, string labelColor, string gridColor)
    {
        StyleId = styleId; Background = background; RoomFill = roomFill; CorridorFill = corridorFill;
        WallColor = wallColor; DoorColor = doorColor; LabelColor = labelColor; GridColor = gridColor;
    }
}

public sealed record RoomAuthoringText(string RoomId, string Description, string Purpose);
public enum AuthoredContentKind { Object, Container }
public enum ContentOwnerKind { Room, Container }
public enum ContentReferenceKind { Door, Mechanism }
public sealed record ContentOwner(ContentOwnerKind Kind, string Id);
public sealed record ContentReference(ContentReferenceKind Kind, string Id);
public sealed record AuthoredContent(string Id, AuthoredContentKind Kind, string Name, string Description,
    ContentOwner Owner, ContentReference? Reference);
public sealed record DoorMechanism(string Id, string DoorId, string Name, string Description);

public sealed class DungeonDocument
{
    public string Format { get; }
    public int SchemaVersion { get; }
    public string GeometryProfile { get; }
    public string ProjectId { get; }
    public string Title { get; }
    public GenerationOrigin Origin { get; }
    public IReadOnlyList<PackLockEntry> PackLock { get; }
    public MapAppearance Appearance { get; }
    public IReadOnlyList<FloorModel> Floors { get; }
    public IReadOnlyList<RoomModel> Rooms { get; }
    public string EntryRoomId { get; }
    public string ExitRoomId { get; }
    public DungeonDocumentState DocumentState { get; }
    public IReadOnlyList<ConnectionModel> Connections { get; }
    public IReadOnlyList<CorridorModel> Corridors { get; }
    public IReadOnlyList<DoorModel> Doors { get; }
    public IReadOnlyList<RoomAuthoringText> RoomTexts { get; }
    public IReadOnlyList<AuthoredContent> AuthoredContents { get; }
    public IReadOnlyList<DoorMechanism> DoorMechanisms { get; }

    public DungeonDocument(string projectId, string title, GenerationOrigin origin, IEnumerable<PackLockEntry> packLock,
        MapAppearance appearance, IEnumerable<FloorModel> floors, IEnumerable<RoomModel> rooms, string entryRoomId,
        string exitRoomId, IEnumerable<ConnectionModel> connections, IEnumerable<CorridorModel> corridors,
        IEnumerable<DoorModel> doors, string format = "dungeon.studio.project", int schemaVersion = 1,
        string geometryProfile = "rectangular-single-floor/v1", DungeonDocumentState documentState = DungeonDocumentState.Validated,
        IEnumerable<RoomAuthoringText>? roomTexts = null, IEnumerable<AuthoredContent>? authoredContents = null,
        IEnumerable<DoorMechanism>? doorMechanisms = null)
    {
        Format = format; SchemaVersion = schemaVersion; GeometryProfile = geometryProfile; ProjectId = projectId;
        Title = title; Origin = origin; PackLock = Array.AsReadOnly(packLock.ToArray()); Appearance = appearance;
        Floors = Array.AsReadOnly(floors.ToArray()); Rooms = Array.AsReadOnly(rooms.ToArray());
        EntryRoomId = entryRoomId; ExitRoomId = exitRoomId; DocumentState = documentState; Connections = Array.AsReadOnly(connections.ToArray());
        Corridors = Array.AsReadOnly(corridors.ToArray()); Doors = Array.AsReadOnly(doors.ToArray());
        RoomTexts = Array.AsReadOnly((roomTexts ?? Array.Empty<RoomAuthoringText>()).ToArray());
        AuthoredContents = Array.AsReadOnly((authoredContents ?? Array.Empty<AuthoredContent>()).ToArray());
        DoorMechanisms = Array.AsReadOnly((doorMechanisms ?? Array.Empty<DoorMechanism>()).ToArray());
    }

    public DungeonDocument WithOrigin(GenerationOrigin origin) => new(ProjectId, Title, origin, PackLock, Appearance,
        Floors, Rooms, EntryRoomId, ExitRoomId, Connections, Corridors, Doors, Format, SchemaVersion, GeometryProfile, DocumentState,
        RoomTexts, AuthoredContents, DoorMechanisms);

    public DungeonDocument WithEditingState(IEnumerable<RoomModel> rooms, string entryRoomId, string exitRoomId,
        IEnumerable<ConnectionModel> connections, IEnumerable<CorridorModel> corridors, IEnumerable<DoorModel> doors,
        int schemaVersion, string geometryProfile, DungeonDocumentState documentState) =>
        new(ProjectId, Title, Origin, PackLock, Appearance, Floors, rooms, entryRoomId, exitRoomId,
            connections, corridors, doors, Format, SchemaVersion == 6 ? 6 : schemaVersion, geometryProfile, documentState,
            RoomTexts, AuthoredContents, DoorMechanisms);

    public DungeonDocument WithAuthoring(IEnumerable<RoomAuthoringText> roomTexts,
        IEnumerable<AuthoredContent> contents, IEnumerable<DoorMechanism> mechanisms) =>
        new(ProjectId, Title, Origin, PackLock, Appearance, Floors, Rooms, EntryRoomId, ExitRoomId,
            Connections, Corridors, Doors, Format, 6, GeometryProfile, DocumentState, roomTexts, contents, mechanisms);

    public DungeonDocument WithRoomLabelOverride(string roomId, string? label)
    {
        var next = Rooms.Select(room => room.Id == roomId ? room.WithLabelOverride(label) : room).ToArray();
        return new DungeonDocument(ProjectId, Title, Origin, PackLock, Appearance, Floors, next, EntryRoomId,
            ExitRoomId, Connections, Corridors, Doors, Format, SchemaVersion, GeometryProfile, DocumentState,
            RoomTexts, AuthoredContents, DoorMechanisms);
    }
}

public sealed class Diagnostic
{
    public string Code { get; }
    public string Path { get; }
    public string Message { get; }
    public Diagnostic(string code, string path, string message) { Code = code; Path = path; Message = message; }
    public override string ToString() => string.IsNullOrEmpty(Path) ? $"{Code}: {Message}" : $"{Path}: {Code}: {Message}";
}

public sealed class OperationResult<T>
{
    public bool Success { get; }
    public T? Value { get; }
    public IReadOnlyList<Diagnostic> Diagnostics { get; }
    private OperationResult(bool success, T? value, IEnumerable<Diagnostic> diagnostics)
    { Success = success; Value = value; Diagnostics = Array.AsReadOnly(diagnostics.ToArray()); }
    public static OperationResult<T> Ok(T value) => new(true, value, Array.Empty<Diagnostic>());
    public static OperationResult<T> Fail(params Diagnostic[] diagnostics) => new(false, default, diagnostics);
    public static OperationResult<T> Fail(IEnumerable<Diagnostic> diagnostics) => new(false, default, diagnostics);
}

public interface IDocumentCanonicalizer
{
    byte[] WriteCanonical(DungeonDocument document);
    string ComputeGenerationResultDigest(DungeonDocument document);
}

/// <summary>Canonical bytes used only for editor dirty tracking and Undo/Redo snapshots.</summary>
public interface IEditorDocumentCanonicalizer : IDocumentCanonicalizer
{
    byte[] WriteForEditor(DungeonDocument document);
}

public static class DocumentLimits
{
    public const int MaxCoordinateCm = 1_000_000;
    public const int MaxRooms = 256;
    public const int MaxConnections = 512;
    public const int MaxCorridors = 512;
    public const int MaxDoors = 1_024;
    public const int MaxVerticesPerRing = 256;
    public const int MaxSplineSpans = 12;
    public const int MaxSplineCenterlinePoints = 120;
    public const int MaxStringCodeUnits = 256;
    public const int MaxProjectBytes = 4 * 1024 * 1024;
    public const int MinimumPassageWidthCm = 200;
}
