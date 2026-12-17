namespace City.Studio;

public sealed class CityNavigationLink
{
    internal CityNavigationLink(string relationship, CitySelectionItem target)
    {
        Relationship = relationship;
        Target = target;
        DisplayText = $"{relationship}: {target.FriendlyLabel} [{target.Id}]";
    }

    public string Relationship { get; }
    public CitySelectionItem Target { get; }
    public string DisplayText { get; }
    public override string ToString() => DisplayText;
}

/// <summary>Indexes only the forward and reverse relationships represented by one validated City v1 snapshot.</summary>
public sealed class CityNavigation
{
    private readonly CitySnapshot _snapshot;
    private readonly Dictionary<EntityKey, CitySelectionItem> _items;
    private readonly Dictionary<EntityKey, List<CityNavigationLink>> _links = new();

    public CityNavigation(CitySnapshot snapshot)
    {
        _snapshot = snapshot;
        _items = CitySelection.CreateList(snapshot).ToDictionary(item => new EntityKey(item.Kind, item.Id));
        BuildIndex();
    }

    public IReadOnlyList<CityNavigationLink> GetLinks(CitySelectionItem source)
    {
        if (!ReferenceEquals(_snapshot, source.Snapshot)) return Array.Empty<CityNavigationLink>();
        var key = new EntityKey(source.Kind, source.Id);
        if (!_items.ContainsKey(key)) return Array.Empty<CityNavigationLink>();
        return _links.TryGetValue(key, out var related) ? related.AsReadOnly() : Array.Empty<CityNavigationLink>();
    }

    private void BuildIndex()
    {
        var document = _snapshot.Document;
        foreach (var building in document.Buildings.OrderBy(item => item.Id, StringComparer.Ordinal))
            Add(CityEntityKind.Building, building.Id, "Lot", CityEntityKind.Lot, building.LotId);

        foreach (var lot in document.Lots.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            Add(CityEntityKind.Lot, lot.Id, "Block", CityEntityKind.Block, lot.BlockId);
            Add(CityEntityKind.Lot, lot.Id, "Front street", CityEntityKind.Street, lot.FrontStreetId);
        }

        foreach (var block in document.Blocks.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            Add(CityEntityKind.Block, block.Id, "South street", CityEntityKind.Street, block.SouthStreetId);
            Add(CityEntityKind.Block, block.Id, "North street", CityEntityKind.Street, block.NorthStreetId);
            Add(CityEntityKind.Block, block.Id, "West street", CityEntityKind.Street, block.WestStreetId);
            Add(CityEntityKind.Block, block.Id, "East street", CityEntityKind.Street, block.EastStreetId);
        }

        foreach (var street in document.Streets.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            Add(CityEntityKind.Street, street.Id, "From intersection", CityEntityKind.Intersection, street.FromId);
            Add(CityEntityKind.Street, street.Id, "To intersection", CityEntityKind.Intersection, street.ToId);
        }

        foreach (var building in document.Buildings.OrderBy(item => item.Id, StringComparer.Ordinal))
            Add(CityEntityKind.Lot, building.LotId, "Building", CityEntityKind.Building, building.Id);

        foreach (var lot in document.Lots.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            Add(CityEntityKind.Block, lot.BlockId, "Lot", CityEntityKind.Lot, lot.Id);
            Add(CityEntityKind.Street, lot.FrontStreetId, "Frontage lot", CityEntityKind.Lot, lot.Id);
        }

        foreach (var block in document.Blocks.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            Add(CityEntityKind.Street, block.SouthStreetId, "South side block", CityEntityKind.Block, block.Id);
            Add(CityEntityKind.Street, block.NorthStreetId, "North side block", CityEntityKind.Block, block.Id);
            Add(CityEntityKind.Street, block.WestStreetId, "West side block", CityEntityKind.Block, block.Id);
            Add(CityEntityKind.Street, block.EastStreetId, "East side block", CityEntityKind.Block, block.Id);
        }

        foreach (var street in document.Streets.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            Add(CityEntityKind.Intersection, street.FromId, "Incident street", CityEntityKind.Street, street.Id);
            Add(CityEntityKind.Intersection, street.ToId, "Incident street", CityEntityKind.Street, street.Id);
        }
    }

    private void Add(CityEntityKind sourceKind, string? sourceId, string relationship, CityEntityKind targetKind, string? targetId)
    {
        if (sourceId is null || targetId is null ||
            !_items.TryGetValue(new EntityKey(sourceKind, sourceId), out _) ||
            !_items.TryGetValue(new EntityKey(targetKind, targetId), out var target))
            return;

        var key = new EntityKey(sourceKind, sourceId);
        if (!_links.TryGetValue(key, out var existing))
        {
            existing = new List<CityNavigationLink>();
            _links.Add(key, existing);
        }

        if (existing.Any(link => link.Relationship == relationship && link.Target.Kind == targetKind && StringComparer.Ordinal.Equals(link.Target.Id, targetId)))
            return;
        existing.Add(new CityNavigationLink(relationship, target));
    }

    private readonly record struct EntityKey(CityEntityKind Kind, string Id);
}
