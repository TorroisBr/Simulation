using System.Globalization;
using City.Core;

namespace City.Studio;

public sealed class CitySelectionItem
{
    internal CitySelectionItem(string kind, string id, string displayText)
    {
        Kind = kind;
        Id = id;
        DisplayText = displayText;
    }

    public string Kind { get; }
    public string Id { get; }
    public string DisplayText { get; }
    public override string ToString() => DisplayText;
}

public static class CitySelection
{
    private static readonly string[] Priority = { "building", "lot", "block", "street", "intersection" };

    public static IReadOnlyList<CitySelectionItem> CreateList(CityDocument document)
    {
        var result = new List<CitySelectionItem>(document.Intersections.Count + document.Streets.Count + document.Blocks.Count + document.Lots.Count + document.Buildings.Count);
        result.AddRange(document.Buildings.Select(item => new CitySelectionItem("building", item.Id!, $"Building  {item.Id}")));
        result.AddRange(document.Lots.Select(item => new CitySelectionItem("lot", item.Id!, $"Lot  {item.Id}")));
        result.AddRange(document.Blocks.Select(item => new CitySelectionItem("block", item.Id!, $"Block  {item.Id}")));
        result.AddRange(document.Streets.Select(item => new CitySelectionItem("street", item.Id!, $"Street  {item.Id}")));
        result.AddRange(document.Intersections.Select(item => new CitySelectionItem("intersection", item.Id!, $"Intersection  {item.Id}")));
        return result.OrderBy(item => Array.IndexOf(Priority, item.Kind)).ThenBy(item => item.Id, StringComparer.Ordinal).ToArray();
    }

    public static CitySelectionItem? Find(CityDocument document, string id) =>
        CreateList(document).FirstOrDefault(item => StringComparer.Ordinal.Equals(item.Id, id));

    public static CitySelectionItem? Pick(CityDocument document, double x, double y)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y)) return null;
        var candidates = new List<CitySelectionItem>();
        foreach (var building in document.Buildings)
        {
            if (ContainsClosed(building.Rect, x, y)) candidates.Add(new CitySelectionItem("building", building.Id!, $"Building  {building.Id}"));
        }
        foreach (var lot in document.Lots)
        {
            if (ContainsClosed(lot.Rect, x, y)) candidates.Add(new CitySelectionItem("lot", lot.Id!, $"Lot  {lot.Id}"));
        }
        foreach (var block in document.Blocks)
        {
            if (ContainsClosed(block.Rect, x, y)) candidates.Add(new CitySelectionItem("block", block.Id!, $"Block  {block.Id}"));
        }

        var intersections = document.Intersections.ToDictionary(item => item.Id!, StringComparer.Ordinal);
        foreach (var street in document.Streets)
        {
            var from = intersections[street.FromId!];
            var to = intersections[street.ToId!];
            CityRect surface;
            if (street.Id!.StartsWith("h-", StringComparison.Ordinal))
            {
                surface = new CityRect(from.X + 400, from.Y - 400, to.X - 400, to.Y + 400);
            }
            else
            {
                surface = new CityRect(from.X - 400, from.Y + 400, to.X + 400, to.Y - 400);
            }

            if (ContainsClosed(surface, x, y)) candidates.Add(new CitySelectionItem("street", street.Id, $"Street  {street.Id}"));
        }
        foreach (var intersection in document.Intersections)
        {
            var surface = new CityRect(intersection.X - 400, intersection.Y - 400, intersection.X + 400, intersection.Y + 400);
            if (ContainsClosed(surface, x, y)) candidates.Add(new CitySelectionItem("intersection", intersection.Id!, $"Intersection  {intersection.Id}"));
        }

        return candidates
            .OrderBy(item => Array.IndexOf(Priority, item.Kind))
            .ThenBy(item => item.Id, StringComparer.Ordinal)
            .FirstOrDefault();
    }

    public static string BuildFacts(CityDocument document, CitySelectionItem? selected)
    {
        var origin = document.Origin!;
        var lines = new List<string>
        {
            $"Document: {document.DocumentId}",
            $"Seed: {origin.Seed.ToString(CultureInfo.InvariantCulture)}",
            $"Generator: {origin.GeneratorId} v{origin.GeneratorVersion}",
        };

        if (selected is null)
        {
            lines.Add("Select a map element or choose one from the list.");
            return string.Join(Environment.NewLine, lines);
        }

        lines.Add(string.Empty);
        lines.Add($"{selected.Kind}: {selected.Id}");
        switch (selected.Kind)
        {
            case "building":
            {
                var item = document.Buildings.Single(value => value.Id == selected.Id);
                var dimensions = Dimensions(item.Rect);
                lines.Add($"Footprint: {dimensions.width} × {dimensions.height} cm");
                lines.Add($"Lot: {item.LotId}");
                break;
            }
            case "lot":
            {
                var item = document.Lots.Single(value => value.Id == selected.Id);
                var dimensions = Dimensions(item.Rect);
                lines.Add($"Lot: {dimensions.width} × {dimensions.height} cm");
                lines.Add($"Block: {item.BlockId}");
                lines.Add($"Front street: {item.FrontStreetId}");
                break;
            }
            case "block":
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
            case "street":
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
            case "intersection":
            {
                var item = document.Intersections.Single(value => value.Id == selected.Id);
                lines.Add("Street surface: 800 × 800 cm");
                lines.Add($"Coordinates: ({item.X}, {item.Y}) cm");
                break;
            }
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static (long width, long height) Dimensions(CityRect rect) =>
        (rect.XMax - rect.XMin, rect.YMax - rect.YMin);

    private static bool ContainsClosed(CityRect rect, double x, double y) =>
        x >= rect.XMin && x <= rect.XMax && y >= rect.YMin && y <= rect.YMax;
}
