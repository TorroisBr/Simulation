using System.Globalization;
using City.Core;

namespace WorldAtlas.Desktop.City;

public enum CityElementKind
{
    Building,
    Lot,
    Block,
    Street,
    Intersection
}

public readonly record struct CitySnapshotIdentity(string DocumentId, string ResultSha256);

public readonly record struct CityElementKey(CitySnapshotIdentity Snapshot, CityElementKind Kind, string Id);

public sealed record CitySelectionItem(CityElementKey Key, string Label, string Detail);

public sealed record CityInspectorFact(string Name, string Value);

public sealed record CitySceneShape(CityElementKind Kind, string Id, CityRect Bounds);

public sealed class CityViewerSnapshot
{
    private CityViewerSnapshot(
        CityDocument document,
        string resultSha256,
        string inputSha256,
        CityRect mapBounds,
        IReadOnlyList<CitySceneShape> sceneShapes,
        IReadOnlyList<CitySelectionItem> selectionItems)
    {
        Document = document;
        ResultSha256 = resultSha256;
        InputSha256 = inputSha256;
        Identity = new CitySnapshotIdentity(document.DocumentId!, resultSha256);
        MapBounds = mapBounds;
        SceneShapes = sceneShapes;
        SelectionItems = selectionItems;
    }

    public CityDocument Document { get; }
    public CitySnapshotIdentity Identity { get; }
    public string ResultSha256 { get; }
    public string InputSha256 { get; }
    public CityRect MapBounds { get; }
    public IReadOnlyList<CitySceneShape> SceneShapes { get; }
    public IReadOnlyList<CitySelectionItem> SelectionItems { get; }
    public string DocumentTitle => "Standalone City document";
    public string DocumentSummary => $"Document ID · {Document.DocumentId}";
    public string SchemaSummary => $"Schema {CityContract.SchemaVersion}";
    public string SeedSummary => $"Seed · {Document.Origin!.Seed.ToString(CultureInfo.InvariantCulture)}";
    public string RecordedOriginSummary =>
        $"Recorded origin · {Document.Origin!.GeneratorId} v{Document.Origin.GeneratorVersion}";
    public string RulesSummary => $"Rules · {Document.Origin!.RulesId}";
    public string ResultDigestSummary => $"Result SHA-256 · {ResultSha256}";
    public string InputFingerprintSummary => $"Input file SHA-256 · {InputSha256}";

    internal static CityViewerSnapshot Create(CityDocument document, string resultSha256, string inputSha256)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (string.IsNullOrWhiteSpace(document.DocumentId)
            || document.Origin is null
            || string.IsNullOrWhiteSpace(resultSha256)
            || string.IsNullOrWhiteSpace(inputSha256))
        {
            throw new CityViewerOpenException("city.presentation.invalid", "/city", "The validated City result is incomplete.");
        }

        try
        {
            var intersections = document.Intersections.ToDictionary(item => item.Id!, StringComparer.Ordinal);
            var shapes = new List<CitySceneShape>(
                document.Intersections.Count + document.Streets.Count + document.Blocks.Count + document.Lots.Count + document.Buildings.Count);

            foreach (var intersection in document.Intersections.OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                shapes.Add(new CitySceneShape(
                    CityElementKind.Intersection,
                    RequiredId(intersection.Id, "intersections"),
                    new CityRect(
                        checked(intersection.X - 400L),
                        checked(intersection.Y - 400L),
                        checked(intersection.X + 400L),
                        checked(intersection.Y + 400L))));
            }

            foreach (var street in document.Streets.OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                var from = FindIntersection(intersections, street.FromId);
                var to = FindIntersection(intersections, street.ToId);
                CityRect surface;
                if (from.Y == to.Y && to.X > from.X)
                {
                    surface = new CityRect(
                        checked(from.X + 400L),
                        checked(from.Y - 400L),
                        checked(to.X - 400L),
                        checked(to.Y + 400L));
                }
                else if (from.X == to.X && to.Y > from.Y)
                {
                    surface = new CityRect(
                        checked(from.X - 400L),
                        checked(from.Y + 400L),
                        checked(to.X + 400L),
                        checked(to.Y - 400L));
                }
                else
                {
                    throw new CityViewerOpenException(
                        "city.presentation.street-reference",
                        "/city/streets/" + street.Id,
                        "A validated street could not be projected from its endpoint intersections.");
                }

                shapes.Add(new CitySceneShape(CityElementKind.Street, RequiredId(street.Id, "streets"), surface));
            }

            AddRectangles(shapes, document.Blocks.Select(item => (CityElementKind.Block, item.Id, item.Rect)), "blocks");
            AddRectangles(shapes, document.Lots.Select(item => (CityElementKind.Lot, item.Id, item.Rect)), "lots");
            AddRectangles(shapes, document.Buildings.Select(item => (CityElementKind.Building, item.Id, item.Rect)), "buildings");

            foreach (var shape in shapes)
            {
                if (!shape.Bounds.TryGetDimensions(out _, out _))
                {
                    throw new CityViewerOpenException(
                        "city.presentation.bounds",
                        $"/city/{shape.Kind.ToString().ToLowerInvariant()}/{shape.Id}",
                        "The validated City geometry produced an empty presentation surface.");
                }
            }

            var maximumX = checked(document.Intersections.Max(item => item.X) + 400L);
            var maximumY = checked(document.Intersections.Max(item => item.Y) + 400L);
            if (maximumX <= 0 || maximumY <= 0)
            {
                throw new CityViewerOpenException("city.presentation.bounds", "/city/intersections", "The City map bounds are empty.");
            }

            var orderedShapes = Array.AsReadOnly(shapes
                .OrderBy(shape => RenderOrder(shape.Kind))
                .ThenBy(shape => shape.Id, StringComparer.Ordinal)
                .ToArray());
            var selections = Array.AsReadOnly(shapes
                .Select(shape => new CitySelectionItem(
                    new CityElementKey(new CitySnapshotIdentity(document.DocumentId!, resultSha256), shape.Kind, shape.Id),
                    $"{KindLabel(shape.Kind)} · {shape.Id}",
                    DetailFor(document, shape)))
                .OrderBy(item => item.Key.Kind)
                .ThenBy(item => item.Key.Id, StringComparer.Ordinal)
                .ToArray());

            return new CityViewerSnapshot(
                document,
                resultSha256,
                inputSha256,
                new CityRect(0, 0, maximumX, maximumY),
                orderedShapes,
                selections);
        }
        catch (CityViewerOpenException)
        {
            throw;
        }
        catch (Exception exception) when (exception is OverflowException or ArgumentException or KeyNotFoundException)
        {
            throw new CityViewerOpenException(
                "city.presentation.invalid",
                "/city",
                "The validated City geometry could not be prepared for display.");
        }
    }

    public IReadOnlyList<CityInspectorFact> BuildInspectorFacts(CityElementKey? key)
    {
        var facts = new List<CityInspectorFact>
        {
            new("Document", Document.DocumentId!),
            new("Schema", CityContract.SchemaVersion.ToString(CultureInfo.InvariantCulture)),
            new("Seed", Document.Origin!.Seed.ToString(CultureInfo.InvariantCulture)),
            new("Recorded generator", $"{Document.Origin.GeneratorId} v{Document.Origin.GeneratorVersion.ToString(CultureInfo.InvariantCulture)}"),
            new("Recorded rules", Document.Origin.RulesId!),
            new("Result SHA-256", ResultSha256),
            new("Input file SHA-256", InputSha256)
        };

        if (key is null || key.Value.Snapshot != Identity)
        {
            facts.Add(new CityInspectorFact("Selection", "Select a map element or choose one from the list."));
            return facts.AsReadOnly();
        }

        var selected = key.Value;
        facts.Add(new CityInspectorFact("Kind", KindLabel(selected.Kind)));
        facts.Add(new CityInspectorFact("ID", selected.Id));

        switch (selected.Kind)
        {
            case CityElementKind.Building:
            {
                var item = FindById(Document.Buildings, selected.Id, value => value.Id);
                AddRectFacts(facts, "Footprint", item.Rect);
                facts.Add(new CityInspectorFact("Lot", item.LotId!));
                break;
            }
            case CityElementKind.Lot:
            {
                var item = FindById(Document.Lots, selected.Id, value => value.Id);
                AddRectFacts(facts, "Lot", item.Rect);
                facts.Add(new CityInspectorFact("Block", item.BlockId!));
                facts.Add(new CityInspectorFact("Front street", item.FrontStreetId!));
                break;
            }
            case CityElementKind.Block:
            {
                var item = FindById(Document.Blocks, selected.Id, value => value.Id);
                AddRectFacts(facts, "Block", item.Rect);
                facts.Add(new CityInspectorFact("South street", item.SouthStreetId!));
                facts.Add(new CityInspectorFact("North street", item.NorthStreetId!));
                facts.Add(new CityInspectorFact("West street", item.WestStreetId!));
                facts.Add(new CityInspectorFact("East street", item.EastStreetId!));
                break;
            }
            case CityElementKind.Street:
            {
                var item = FindById(Document.Streets, selected.Id, value => value.Id);
                var intersections = Document.Intersections.ToDictionary(value => value.Id!, StringComparer.Ordinal);
                var from = intersections[item.FromId!];
                var to = intersections[item.ToId!];
                var deltaX = checked(to.X - from.X);
                var deltaY = checked(to.Y - from.Y);
                var graphLength = checked(Math.Abs(deltaX) + Math.Abs(deltaY));
                var renderedLength = checked(graphLength - 800L);
                facts.Add(new CityInspectorFact("Graph segment", $"{graphLength.ToString(CultureInfo.InvariantCulture)} cm"));
                var surface = SceneShapes.Single(shape => shape.Kind == CityElementKind.Street && StringComparer.Ordinal.Equals(shape.Id, selected.Id)).Bounds;
                if (!surface.TryGetDimensions(out var surfaceWidth, out var surfaceHeight))
                {
                    throw new CityViewerOpenException("city.presentation.bounds", "/city/streets/" + selected.Id, "The rendered street surface has invalid dimensions.");
                }

                facts.Add(new CityInspectorFact("Rendered street surface", $"{surfaceWidth.ToString(CultureInfo.InvariantCulture)} × {surfaceHeight.ToString(CultureInfo.InvariantCulture)} cm (axis span {renderedLength.ToString(CultureInfo.InvariantCulture)} cm)"));
                facts.Add(new CityInspectorFact("From intersection", item.FromId!));
                facts.Add(new CityInspectorFact("To intersection", item.ToId!));
                break;
            }
            case CityElementKind.Intersection:
            {
                var item = FindById(Document.Intersections, selected.Id, value => value.Id);
                facts.Add(new CityInspectorFact("Local coordinates", $"({item.X.ToString(CultureInfo.InvariantCulture)}, {item.Y.ToString(CultureInfo.InvariantCulture)}) cm · Y up"));
                facts.Add(new CityInspectorFact("Street surface", "800 × 800 cm"));
                break;
            }
        }

        return facts.AsReadOnly();
    }

    public CityElementKey? Pick(double x, double y)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y))
        {
            return null;
        }

        var match = SceneShapes
            .Where(shape => x >= shape.Bounds.XMin && x <= shape.Bounds.XMax
                            && y >= shape.Bounds.YMin && y <= shape.Bounds.YMax)
            .OrderBy(shape => shape.Kind)
            .ThenBy(shape => shape.Id, StringComparer.Ordinal)
            .FirstOrDefault();
        return match is null ? null : new CityElementKey(Identity, match.Kind, match.Id);
    }

    private static void AddRectangles(
        ICollection<CitySceneShape> shapes,
        IEnumerable<(CityElementKind Kind, string? Id, CityRect Rect)> rectangles,
        string path)
    {
        foreach (var (kind, id, rect) in rectangles.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            shapes.Add(new CitySceneShape(kind, RequiredId(id, path), rect));
        }
    }

    private static CityIntersection FindIntersection(IReadOnlyDictionary<string, CityIntersection> intersections, string? id)
    {
        if (id is not null && intersections.TryGetValue(id, out var intersection))
        {
            return intersection;
        }

        throw new CityViewerOpenException("city.presentation.street-reference", "/city/streets", "A validated street references a missing endpoint intersection.");
    }

    private static string RequiredId(string? id, string path) =>
        !string.IsNullOrWhiteSpace(id)
            ? id
            : throw new CityViewerOpenException("city.presentation.identity", "/city/" + path, "A validated City entity has no display identity.");

    private static T FindById<T>(IReadOnlyList<T> values, string id, Func<T, string?> getId) =>
        values.FirstOrDefault(value => StringComparer.Ordinal.Equals(getId(value), id))
        ?? throw new CityViewerOpenException("city.presentation.selection", "/city", "The selected City identity is no longer present.");

    private static void AddRectFacts(List<CityInspectorFact> facts, string label, CityRect rect)
    {
        if (!rect.TryGetDimensions(out var width, out var height))
        {
            throw new CityViewerOpenException("city.presentation.bounds", "/city", "The selected City rectangle has invalid dimensions.");
        }

        facts.Add(new CityInspectorFact("Rectangle", $"[{rect.XMin}, {rect.YMin}, {rect.XMax}, {rect.YMax}] cm · Y up"));
        facts.Add(new CityInspectorFact(label + " dimensions", $"{width.ToString(CultureInfo.InvariantCulture)} × {height.ToString(CultureInfo.InvariantCulture)} cm"));
    }

    private static string DetailFor(CityDocument document, CitySceneShape shape) => shape.Kind switch
    {
        CityElementKind.Building => "Footprint · lot " + document.Buildings.Single(item => item.Id == shape.Id).LotId,
        CityElementKind.Lot => "Block " + document.Lots.Single(item => item.Id == shape.Id).BlockId + " · front " + document.Lots.Single(item => item.Id == shape.Id).FrontStreetId,
        CityElementKind.Block => "Street-bounded block",
        CityElementKind.Street => "Segment " + document.Streets.Single(item => item.Id == shape.Id).FromId + " → " + document.Streets.Single(item => item.Id == shape.Id).ToId,
        CityElementKind.Intersection => "Local point · Y up",
        _ => shape.Id
    };

    private static int RenderOrder(CityElementKind kind) => kind switch
    {
        CityElementKind.Intersection => 0,
        CityElementKind.Street => 1,
        CityElementKind.Block => 2,
        CityElementKind.Lot => 3,
        CityElementKind.Building => 4,
        _ => int.MaxValue
    };

    private static string KindLabel(CityElementKind kind) => kind switch
    {
        CityElementKind.Building => "Building",
        CityElementKind.Lot => "Lot",
        CityElementKind.Block => "Block",
        CityElementKind.Street => "Street",
        CityElementKind.Intersection => "Intersection",
        _ => kind.ToString()
    };
}
