using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace WorldAtlas.Desktop.City;

public sealed class CityPaneViewModel : INotifyPropertyChanged
{
    private CityViewerSnapshot? _snapshot;
    private CitySelectionItem? _selectedItem;
    private CityDocumentAssociation? _association;

    public event PropertyChangedEventHandler? PropertyChanged;

    public CityViewerSnapshot? Snapshot => _snapshot;
    public string DocumentTitle => _association is null ? "Standalone City document" : "Linked live City document";
    public string DocumentSummary => _snapshot?.DocumentSummary ?? "No document loaded";
    public string BindingSummary => _association is null
        ? "Standalone document · no live City association"
        : _association.IsUnplaced
            ? $"Live City · World {_association.WorldId} · Run {_association.RunId} · City {_association.CityId} · unplaced"
            : $"Live City · World {_association.WorldId} · Run {_association.RunId} · City {_association.CityId}";
    public string SchemaSummary => _snapshot?.SchemaSummary ?? string.Empty;
    public string SeedSummary => _snapshot?.SeedSummary ?? string.Empty;
    public string RecordedOriginSummary => _snapshot?.RecordedOriginSummary ?? string.Empty;
    public string RulesSummary => _snapshot?.RulesSummary ?? string.Empty;
    public string ResultDigestSummary => _snapshot?.ResultDigestSummary ?? string.Empty;
    public string InputFingerprintSummary => _snapshot?.InputFingerprintSummary ?? string.Empty;
    public IReadOnlyList<CitySelectionItem> SelectionItems => _snapshot?.SelectionItems ?? Array.Empty<CitySelectionItem>();
    public IReadOnlyList<CityInspectorFact> InspectorFacts =>
        _snapshot?.BuildInspectorFacts(_selectedItem?.Key)
        ?? [new CityInspectorFact("Selection", "Open a validated City document to inspect its local geometry.")];

    public CitySelectionItem? SelectedItem
    {
        get => _selectedItem;
        set => SetSelectedItem(value);
    }

    public void SetSnapshot(CityViewerSnapshot snapshot) => SetSnapshot(snapshot, null);

    internal void SetSnapshot(CityViewerSnapshot snapshot, CityDocumentAssociation? association)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _snapshot = snapshot;
        _association = association;
        _selectedItem = null;
        RaiseDocumentProperties();
        RaiseSelectionProperties();
    }

    public void SelectElement(CityElementKey? key)
    {
        var item = key is null
            ? null
            : SelectionItems.FirstOrDefault(candidate => candidate.Key == key.Value);
        SetSelectedItem(item);
    }

    private void SetSelectedItem(CitySelectionItem? value)
    {
        if (value is not null && !SelectionItems.Any(item => item.Key == value.Key))
        {
            value = null;
        }

        if (_selectedItem == value)
        {
            return;
        }

        _selectedItem = value;
        RaiseSelectionProperties();
    }

    private void RaiseDocumentProperties()
    {
        OnPropertyChanged(nameof(Snapshot));
        OnPropertyChanged(nameof(DocumentTitle));
        OnPropertyChanged(nameof(DocumentSummary));
        OnPropertyChanged(nameof(BindingSummary));
        OnPropertyChanged(nameof(SchemaSummary));
        OnPropertyChanged(nameof(SeedSummary));
        OnPropertyChanged(nameof(RecordedOriginSummary));
        OnPropertyChanged(nameof(RulesSummary));
        OnPropertyChanged(nameof(ResultDigestSummary));
        OnPropertyChanged(nameof(InputFingerprintSummary));
        OnPropertyChanged(nameof(SelectionItems));
    }

    private void RaiseSelectionProperties()
    {
        OnPropertyChanged(nameof(SelectedItem));
        OnPropertyChanged(nameof(InspectorFacts));
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
