using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace City.Core;

public static class CityContract
{
    public const string Format = "simulation.city.project";
    public const int SchemaVersion = 1;
    public const string GeneratorId = "city.orthogonal-grid";
    public const int GeneratorVersion = 1;
    public const string RulesId = "city.orthogonal-grid/rules-v1";
    public const int MaximumFileBytes = 65_536;
    public const int MaximumJsonDepth = 8;
    public const string RulesManifest = "city.orthogonal-grid/rules-v1|cm|grid=2x2|road=800|width=6000,7000,8000|height=5000,6000,7000|frontage=45,50,55|setbacks=500,300,300|footprint-width=1200,1500,1800,2100|footprint-height=1000,1200,1400,1600|rng=48271,2147483647";
    public const string ExpectedRulesSha256 = "a9d265ce34be09f2de8322d0048b919ab01a22c9209b0adfb3e6f08830c25963";

    public static string DocumentId(long seed) => "city.orthogonal-grid/v1/" + seed.ToString(CultureInfo.InvariantCulture);

    public static string ComputeRequestSha256(long seed)
    {
        var text = "simulation.city.request/v1\n" +
                   GeneratorId + "\n" +
                   GeneratorVersion.ToString(CultureInfo.InvariantCulture) + "\n" +
                   ExpectedRulesSha256 + "\n" +
                   seed.ToString(CultureInfo.InvariantCulture) + "\n";
        return Sha256Hex(Encoding.UTF8.GetBytes(text));
    }

    public static string Sha256Hex(byte[] bytes)
    {
        using var sha = SHA256.Create();
        var hash = sha.ComputeHash(bytes);
        var chars = new char[hash.Length * 2];
        const string hex = "0123456789abcdef";
        for (var i = 0; i < hash.Length; i++)
        {
            chars[i * 2] = hex[hash[i] >> 4];
            chars[i * 2 + 1] = hex[hash[i] & 0x0f];
        }

        return new string(chars);
    }
}

public sealed class CityOrigin
{
    public CityOrigin(string? generatorId, int generatorVersion, string? rulesId, long seed, string? rulesSha256, string? requestSha256)
    {
        GeneratorId = generatorId;
        GeneratorVersion = generatorVersion;
        RulesId = rulesId;
        Seed = seed;
        RulesSha256 = rulesSha256;
        RequestSha256 = requestSha256;
    }

    public string? GeneratorId { get; }
    public int GeneratorVersion { get; }
    public string? RulesId { get; }
    public long Seed { get; }
    public string? RulesSha256 { get; }
    public string? RequestSha256 { get; }
}

public readonly struct CityRect : IEquatable<CityRect>
{
    public CityRect(long xMin, long yMin, long xMax, long yMax)
    {
        XMin = xMin;
        YMin = yMin;
        XMax = xMax;
        YMax = yMax;
    }

    public long XMin { get; }
    public long YMin { get; }
    public long XMax { get; }
    public long YMax { get; }

    public bool ContainsClosed(long x, long y) => x >= XMin && x <= XMax && y >= YMin && y <= YMax;

    public bool TryGetDimensions(out long width, out long height)
    {
        width = 0;
        height = 0;
        try
        {
            width = checked(XMax - XMin);
            height = checked(YMax - YMin);
            return width > 0 && height > 0;
        }
        catch (OverflowException)
        {
            width = 0;
            height = 0;
            return false;
        }
    }

    public bool Equals(CityRect other) => XMin == other.XMin && YMin == other.YMin && XMax == other.XMax && YMax == other.YMax;
    public override bool Equals(object? obj) => obj is CityRect other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(XMin, YMin, XMax, YMax);
    public static bool operator ==(CityRect left, CityRect right) => left.Equals(right);
    public static bool operator !=(CityRect left, CityRect right) => !left.Equals(right);
}

public sealed class CityIntersection
{
    public CityIntersection(string? id, long x, long y)
    {
        Id = id;
        X = x;
        Y = y;
    }

    public string? Id { get; }
    public long X { get; }
    public long Y { get; }
}

public sealed class CityStreet
{
    public CityStreet(string? id, string? fromId, string? toId)
    {
        Id = id;
        FromId = fromId;
        ToId = toId;
    }

    public string? Id { get; }
    public string? FromId { get; }
    public string? ToId { get; }
}

public sealed class CityBlock
{
    public CityBlock(string? id, CityRect rect, string? southStreetId, string? northStreetId, string? westStreetId, string? eastStreetId)
    {
        Id = id;
        Rect = rect;
        SouthStreetId = southStreetId;
        NorthStreetId = northStreetId;
        WestStreetId = westStreetId;
        EastStreetId = eastStreetId;
    }

    public string? Id { get; }
    public CityRect Rect { get; }
    public string? SouthStreetId { get; }
    public string? NorthStreetId { get; }
    public string? WestStreetId { get; }
    public string? EastStreetId { get; }
}

public sealed class CityLot
{
    public CityLot(string? id, string? blockId, string? frontStreetId, CityRect rect)
    {
        Id = id;
        BlockId = blockId;
        FrontStreetId = frontStreetId;
        Rect = rect;
    }

    public string? Id { get; }
    public string? BlockId { get; }
    public string? FrontStreetId { get; }
    public CityRect Rect { get; }
}

public sealed class CityBuilding
{
    public CityBuilding(string? id, string? lotId, CityRect rect)
    {
        Id = id;
        LotId = lotId;
        Rect = rect;
    }

    public string? Id { get; }
    public string? LotId { get; }
    public CityRect Rect { get; }
}

public sealed class CityDocument
{
    public CityDocument(
        string? documentId,
        CityOrigin? origin,
        IEnumerable<CityIntersection>? intersections,
        IEnumerable<CityStreet>? streets,
        IEnumerable<CityBlock>? blocks,
        IEnumerable<CityLot>? lots,
        IEnumerable<CityBuilding>? buildings)
    {
        DocumentId = documentId;
        Origin = origin;
        Intersections = Copy(intersections);
        Streets = Copy(streets);
        Blocks = Copy(blocks);
        Lots = Copy(lots);
        Buildings = Copy(buildings);
    }

    public string? DocumentId { get; }
    public CityOrigin? Origin { get; }
    public IReadOnlyList<CityIntersection> Intersections { get; }
    public IReadOnlyList<CityStreet> Streets { get; }
    public IReadOnlyList<CityBlock> Blocks { get; }
    public IReadOnlyList<CityLot> Lots { get; }
    public IReadOnlyList<CityBuilding> Buildings { get; }

    private static IReadOnlyList<T> Copy<T>(IEnumerable<T>? values) =>
        new ReadOnlyCollection<T>((values ?? Enumerable.Empty<T>()).ToArray());
}

public sealed class CityDiagnostic
{
    public CityDiagnostic(string code, string pointer, string message)
    {
        Code = code;
        Pointer = pointer;
        Message = message;
    }

    public string Code { get; }
    public string Pointer { get; }
    public string Message { get; }
}

public sealed class CityValidationResult
{
    private CityValidationResult(CityDiagnostic? error) => Error = error;

    public bool Succeeded => Error is null;
    public CityDiagnostic? Error { get; }

    internal static CityValidationResult Success() => new(null);
    internal static CityValidationResult Failure(string code, string pointer, string message) =>
        new(new CityDiagnostic(code, pointer, message));
}

public sealed class CityGenerationResult
{
    private CityGenerationResult(CityDocument? document, CityDiagnostic? error, int drawCount)
    {
        Document = document;
        Error = error;
        DrawCount = drawCount;
    }

    public bool Succeeded => Document is not null && Error is null;
    public CityDocument? Document { get; }
    public CityDiagnostic? Error { get; }
    internal int DrawCount { get; }

    internal static CityGenerationResult Success(CityDocument document, int drawCount) => new(document, null, drawCount);
    internal static CityGenerationResult Failure(string code, string pointer, string message, int drawCount = 0) =>
        new(null, new CityDiagnostic(code, pointer, message), drawCount);
}

internal static class CityIds
{
    public static string Intersection(int row, int column) => "n-" + row.ToString(CultureInfo.InvariantCulture) + "-" + column.ToString(CultureInfo.InvariantCulture);
    public static string Horizontal(int row, int column) => "h-" + row.ToString(CultureInfo.InvariantCulture) + "-" + column.ToString(CultureInfo.InvariantCulture);
    public static string Vertical(int row, int column) => "v-" + row.ToString(CultureInfo.InvariantCulture) + "-" + column.ToString(CultureInfo.InvariantCulture);
    public static string Block(int row, int column) => "b-" + row.ToString(CultureInfo.InvariantCulture) + "-" + column.ToString(CultureInfo.InvariantCulture);
    public static string Lot(int row, int column, int band, int lot) =>
        "l-" + row.ToString(CultureInfo.InvariantCulture) + "-" + column.ToString(CultureInfo.InvariantCulture) + "-" + band.ToString(CultureInfo.InvariantCulture) + "-" + lot.ToString(CultureInfo.InvariantCulture);
    public static string Building(int row, int column, int band, int lot) =>
        "f-" + row.ToString(CultureInfo.InvariantCulture) + "-" + column.ToString(CultureInfo.InvariantCulture) + "-" + band.ToString(CultureInfo.InvariantCulture) + "-" + lot.ToString(CultureInfo.InvariantCulture);
}
