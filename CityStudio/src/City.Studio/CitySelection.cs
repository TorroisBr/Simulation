using System.Globalization;
using City.Core;

namespace City.Studio;

public enum CityEntityKind
{
    Building,
    Lot,
    Block,
    Street,
    Intersection,
}

public sealed class CitySelectionItem
{
    internal CitySelectionItem(CitySnapshot snapshot, CityEntityKind kind, string id, string friendlyLabel, string contextText, string searchContextText)
    {
        Snapshot = snapshot;
        Kind = kind;
        Id = id;
        FriendlyLabel = friendlyLabel;
        ContextText = contextText;
        DocumentId = snapshot.Document.DocumentId ?? string.Empty;
        ResultDiscriminator = snapshot.ResultSha256.Length >= 8 ? snapshot.ResultSha256[..8] : snapshot.ResultSha256;
        DisplayText = $"{FriendlyLabel}  [{Id}]  · {DocumentId} · {ResultDiscriminator}";
        SearchText = string.Join("\n", KindName, FriendlyLabel, Id, searchContextText);
    }

    public CitySnapshot Snapshot { get; }
    public CityEntityKind Kind { get; }
    public string KindName => CitySelection.KindName(Kind);
    public string Id { get; }
    public string FriendlyLabel { get; }
    public string ContextText { get; }
    public string DocumentId { get; }
    public string ResultDiscriminator { get; }
    public string DisplayText { get; }
    public string SearchText { get; }
    public override string ToString() => DisplayText;
}

public static class CitySelection
{
    private static readonly CityEntityKind[] Priority =
    {
        CityEntityKind.Building,
        CityEntityKind.Lot,
        CityEntityKind.Block,
        CityEntityKind.Street,
        CityEntityKind.Intersection,
    };

    public static IReadOnlyList<CitySelectionItem> CreateList(CitySnapshot snapshot)
    {
        var document = snapshot.Document;
        var result = new List<CitySelectionItem>(document.Intersections.Count + document.Streets.Count + document.Blocks.Count + document.Lots.Count + document.Buildings.Count);
        foreach (var item in document.Buildings) AddItem(CityEntityKind.Building, item.Id);
        foreach (var item in document.Lots) AddItem(CityEntityKind.Lot, item.Id);
        foreach (var item in document.Blocks) AddItem(CityEntityKind.Block, item.Id);
        foreach (var item in document.Streets) AddItem(CityEntityKind.Street, item.Id);
        foreach (var item in document.Intersections) AddItem(CityEntityKind.Intersection, item.Id);
        return result
            .OrderBy(item => Array.IndexOf(Priority, item.Kind))
            .ThenBy(item => item.Id, StringComparer.Ordinal)
            .ToArray();

        void AddItem(CityEntityKind kind, string? id)
        {
            if (id is null) return;
            var label = BuildLabel(kind, id);
            var record = ResolveRecord(document, kind, id);
            var (context, searchContext) = BuildContext(document, kind, record);
            result.Add(new CitySelectionItem(snapshot, kind, id, label, context, searchContext));
        }
    }

    public static IReadOnlyList<CitySelectionItem> Search(CitySnapshot snapshot, string? query)
    {
        var items = CreateList(snapshot);
        if (string.IsNullOrEmpty(query)) return items;
        return items.Where(item => item.SearchText.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
    }

    public static CitySelectionItem? Find(CitySnapshot snapshot, CityEntityKind kind, string id) =>
        CreateList(snapshot).FirstOrDefault(item => item.Kind == kind && StringComparer.Ordinal.Equals(item.Id, id));

    public static CitySelectionItem? FindById(CitySnapshot snapshot, string? id) =>
        id is null ? null : CreateList(snapshot).FirstOrDefault(item => StringComparer.Ordinal.Equals(item.Id, id));

    public static CitySelectionItem? Pick(CitySnapshot snapshot, double x, double y)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y)) return null;
        var document = snapshot.Document;
        var candidates = new List<CitySelectionItem>();
        foreach (var building in document.Buildings)
        {
            if (ContainsClosed(building.Rect, x, y)) Add(CityEntityKind.Building, building.Id);
        }
        foreach (var lot in document.Lots)
        {
            if (ContainsClosed(lot.Rect, x, y)) Add(CityEntityKind.Lot, lot.Id);
        }
        foreach (var block in document.Blocks)
        {
            if (ContainsClosed(block.Rect, x, y)) Add(CityEntityKind.Block, block.Id);
        }

        var intersections = document.Intersections.ToDictionary(item => item.Id!, StringComparer.Ordinal);
        foreach (var street in document.Streets)
        {
            var from = intersections[street.FromId!];
            var to = intersections[street.ToId!];
            if (ContainsClosed(GetStreetSurface(street, from, to), x, y)) Add(CityEntityKind.Street, street.Id);
        }
        foreach (var intersection in document.Intersections)
        {
            var surface = new CityRect(intersection.X - 400, intersection.Y - 400, intersection.X + 400, intersection.Y + 400);
            if (ContainsClosed(surface, x, y)) Add(CityEntityKind.Intersection, intersection.Id);
        }

        return candidates
            .OrderBy(item => Array.IndexOf(Priority, item.Kind))
            .ThenBy(item => item.Id, StringComparer.Ordinal)
            .FirstOrDefault();

        void Add(CityEntityKind kind, string? id)
        {
            if (id is not null) candidates.Add(Find(snapshot, kind, id)!);
        }
    }

    public static string BuildFacts(CitySnapshot snapshot, CitySelectionItem? selected)
    {
        var document = snapshot.Document;
        var origin = document.Origin!;
        var lines = new List<string>
        {
            $"Document: {document.DocumentId}",
            $"Seed: {origin.Seed.ToString(CultureInfo.InvariantCulture)}",
            $"Generator: {origin.GeneratorId} v{origin.GeneratorVersion}",
            $"Result SHA-256: {snapshot.ResultSha256}",
        };

        if (selected is null || !ReferenceEquals(selected.Snapshot, snapshot))
        {
            lines.Add("Select a map element or choose one from the list.");
            return string.Join(Environment.NewLine, lines);
        }

        lines.Add(string.Empty);
        lines.Add($"{selected.KindName}: {selected.FriendlyLabel}");
        lines.Add($"Stable ID: {selected.Id}");
        if (selected.ContextText.Length > 0) lines.Add(selected.ContextText);
        switch (selected.Kind)
        {
            case CityEntityKind.Building:
            {
                var item = document.Buildings.Single(value => value.Id == selected.Id);
                var dimensions = Dimensions(item.Rect);
                lines.Add($"Footprint: {dimensions.width} × {dimensions.height} cm");
                lines.Add($"Lot: {item.LotId}");
                break;
            }
            case CityEntityKind.Lot:
            {
                var item = document.Lots.Single(value => value.Id == selected.Id);
                var dimensions = Dimensions(item.Rect);
                lines.Add($"Lot: {dimensions.width} × {dimensions.height} cm");
                lines.Add($"Block: {item.BlockId}");
                lines.Add($"Front street: {item.FrontStreetId}");
                break;
            }
            case CityEntityKind.Block:
            {
                var item = document.Blocks.Single(value => value.Id == selected.Id);
                var dimensions = Dimensions(item.Rect);
                lines.Add($"Block: {dimensions.width} × {dimensions.height} cm");
                lines.Add($"South street: {item.SouthStreetId}");
                lines.Add($"North street: {item.NorthStreetId}");
                lines.Add($"West street: {item.WestStreetId}");
                lines.Add($"East street: {item.EastStreetId}");
                break;
            }
            case CityEntityKind.Street:
            {
                var item = document.Streets.Single(value => value.Id == selected.Id);
                var intersections = document.Intersections.ToDictionary(value => value.Id!, StringComparer.Ordinal);
                var from = intersections[item.FromId!];
                var to = intersections[item.ToId!];
                var length = Math.Abs(from.X - to.X) + Math.Abs(from.Y - to.Y);
                lines.Add($"Segment: {length} × 800 cm");
                lines.Add($"From: {item.FromId}");
                lines.Add($"To: {item.ToId}");
                break;
            }
            case CityEntityKind.Intersection:
            {
                var item = document.Intersections.Single(value => value.Id == selected.Id);
                lines.Add("Street surface: 800 × 800 cm");
                lines.Add($"Coordinates: ({item.X}, {item.Y}) cm");
                break;
            }
        }

        return string.Join(Environment.NewLine, lines);
    }

    public static string KindName(CityEntityKind kind) => kind switch
    {
        CityEntityKind.Building => "Building",
        CityEntityKind.Lot => "Lot",
        CityEntityKind.Block => "Block",
        CityEntityKind.Street => "Street",
        CityEntityKind.Intersection => "Intersection",
        _ => "Unknown",
    };

    internal static CityRect GetStreetSurface(CityStreet street, CityIntersection from, CityIntersection to) =>
        street.Id!.StartsWith("h-", StringComparison.Ordinal)
            ? new CityRect(checked(from.X + 400), checked(from.Y - 400), checked(to.X - 400), checked(from.Y + 400))
            : new CityRect(checked(from.X - 400), checked(from.Y + 400), checked(from.X + 400), checked(to.Y - 400));

    private static string BuildLabel(CityEntityKind kind, string id)
    {
        var parts = id.Split('-');
        var prefix = parts[0];
        if (kind == CityEntityKind.Intersection && prefix == "n" && TryNumbers(parts, 3, out var intersection))
            return $"Intersection, row {Ordinal(intersection[0])}, column {Ordinal(intersection[1])}";
        if (kind == CityEntityKind.Street && prefix == "h" && TryNumbers(parts, 3, out var horizontal))
            return $"Horizontal street, row {Ordinal(horizontal[0])}, span {Ordinal(horizontal[1])}";
        if (kind == CityEntityKind.Street && prefix == "v" && TryNumbers(parts, 3, out var vertical))
            return $"Vertical street, column {Ordinal(vertical[1])}, span {Ordinal(vertical[0])}";
        if (kind == CityEntityKind.Block && prefix == "b" && TryNumbers(parts, 3, out var block))
            return $"Block, row {Ordinal(block[0])}, column {Ordinal(block[1])}";
        if ((kind is CityEntityKind.Lot or CityEntityKind.Building) &&
            prefix == (kind == CityEntityKind.Lot ? "l" : "f") && TryNumbers(parts, 5, out var parcel))
        {
            var side = parcel[2] == 0 ? "south" : "north";
            return $"{KindName(kind)} {Ordinal(parcel[3])}, {side} side of block row {Ordinal(parcel[0])}, column {Ordinal(parcel[1])}";
        }

        return $"{KindName(kind)} {id}";
    }

    private static bool TryNumbers(string[] parts, int expectedLength, out int[] values)
    {
        values = Array.Empty<int>();
        if (parts.Length != expectedLength) return false;
        var parsed = new int[expectedLength - 1];
        for (var index = 1; index < parts.Length; index++)
        {
            if (!int.TryParse(parts[index], NumberStyles.None, CultureInfo.InvariantCulture, out parsed[index - 1]) || parsed[index - 1] < 0)
                return false;
        }

        values = parsed;
        return true;
    }

    private static object? ResolveRecord(CityDocument document, CityEntityKind kind, string id) => kind switch
    {
        CityEntityKind.Building => document.Buildings.FirstOrDefault(item => item.Id == id),
        CityEntityKind.Lot => document.Lots.FirstOrDefault(item => item.Id == id),
        CityEntityKind.Block => document.Blocks.FirstOrDefault(item => item.Id == id),
        CityEntityKind.Street => document.Streets.FirstOrDefault(item => item.Id == id),
        CityEntityKind.Intersection => document.Intersections.FirstOrDefault(item => item.Id == id),
        _ => null,
    };

    private static (string Display, string Search) BuildContext(CityDocument document, CityEntityKind kind, object? record)
    {
        var displayParts = new List<string>();
        var searchParts = new List<string>();
        switch (kind, record)
        {
            case (CityEntityKind.Building, CityBuilding building):
            {
                AddRelationship($"Lot {building.LotId}");
                var lot = document.Lots.FirstOrDefault(item => item.Id == building.LotId);
                if (lot?.BlockId is not null) AddRelationship($"Block {lot.BlockId}");
                break;
            }
            case (CityEntityKind.Lot, CityLot lot):
                AddRelationship($"Block {lot.BlockId}");
                AddRelationship($"Front street {lot.FrontStreetId}");
                break;
            case (CityEntityKind.Block, CityBlock block):
                AddRelationship($"South street {block.SouthStreetId}");
                AddRelationship($"North street {block.NorthStreetId}");
                AddRelationship($"West street {block.WestStreetId}");
                AddRelationship($"East street {block.EastStreetId}");
                break;
            case (CityEntityKind.Street, CityStreet street):
                AddRelationship($"From intersection {street.FromId}");
                AddRelationship($"To intersection {street.ToId}");
                break;
            case (CityEntityKind.Intersection, CityIntersection intersection):
                displayParts.Add($"Coordinates ({intersection.X}, {intersection.Y}) cm");
                break;
        }

        return (string.Join(" · ", displayParts), string.Join(" · ", searchParts));

        void AddRelationship(string relationship)
        {
            displayParts.Add(relationship);
            searchParts.Add(relationship);
        }
    }

    private static string Ordinal(int value) => ((long)value + 1).ToString(CultureInfo.InvariantCulture);
    private static (long width, long height) Dimensions(CityRect rect) => (rect.XMax - rect.XMin, rect.YMax - rect.YMin);
    private static bool ContainsClosed(CityRect rect, double x, double y) =>
        x >= rect.XMin && x <= rect.XMax && y >= rect.YMin && y <= rect.YMax;
}
