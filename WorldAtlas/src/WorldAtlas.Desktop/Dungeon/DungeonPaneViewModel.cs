using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace WorldAtlas.Desktop.Dungeon;

public sealed class DungeonPaneViewModel : INotifyPropertyChanged
{
    private DungeonViewerSnapshot? _snapshot;
    private DungeonSelectionItem? _selectedItem;

    public event PropertyChangedEventHandler? PropertyChanged;

    public DungeonViewerSnapshot? Snapshot => _snapshot;

    public string ProjectTitle => _snapshot?.ProjectTitle ?? "Standalone Dungeon document";

    public string ProjectId => _snapshot?.Document.ProjectId ?? "No document loaded";

    public string SchemaProfile => _snapshot is null
        ? ""
        : $"Schema {_snapshot.Document.SchemaVersion} · {_snapshot.Document.GeometryProfile}";

    public string FloorSummary => _snapshot?.FloorSummary ?? "";

    public string DocumentState => _snapshot?.Document.DocumentState.ToString() ?? "";

    public string OriginSummary => _snapshot?.OriginSummary ?? "";

    public IReadOnlyList<DungeonSelectionItem> SelectionItems =>
        _snapshot?.SelectionItems ?? Array.Empty<DungeonSelectionItem>();

    public IReadOnlyList<DungeonInspectorFact> InspectorFacts =>
        _snapshot?.BuildInspectorFacts(_selectedItem?.Key)
        ?? [new DungeonInspectorFact("Selection", "Select a room or passage from the drawing or list.")];

    public DungeonSelectionItem? SelectedItem
    {
        get => _selectedItem;
        set => SetSelectedItem(value);
    }

    public void SetSnapshot(DungeonViewerSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _snapshot = snapshot;
        _selectedItem = null;
        RaiseDocumentProperties();
        RaiseSelectionProperties();
    }

    public void SelectElement(DungeonElementKey? key)
    {
        var item = key is null
            ? null
            : SelectionItems.FirstOrDefault(candidate => candidate.Key == key);
        SetSelectedItem(item);
    }

    private void SetSelectedItem(DungeonSelectionItem? value)
    {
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
        OnPropertyChanged(nameof(ProjectTitle));
        OnPropertyChanged(nameof(ProjectId));
        OnPropertyChanged(nameof(SchemaProfile));
        OnPropertyChanged(nameof(FloorSummary));
        OnPropertyChanged(nameof(DocumentState));
        OnPropertyChanged(nameof(OriginSummary));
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
