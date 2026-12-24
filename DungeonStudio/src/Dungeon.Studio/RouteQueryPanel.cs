using Avalonia.Controls;
using Avalonia.Layout;
using Dungeon.Core;

namespace Dungeon.Studio;

internal sealed class RouteQueryPanel : StackPanel
{
    private sealed record RoomChoice(string Id, string FloorId, string Label)
    {
        public override string ToString() => Label;
    }
    private readonly StudioViewModel _studio;
    private readonly MapCanvas _canvas;
    private readonly ComboBox _from = new() { Width = 150 };
    private readonly ComboBox _to = new() { Width = 150 };
    private readonly TextBlock _result = new() { Text = "Select two rooms.", TextWrapping = Avalonia.Media.TextWrapping.Wrap };
    private DungeonDocument? _document;
    private readonly StackPanel _entries = new() { Spacing = 3 };
    internal ComboBox FromBox => _from;
    internal ComboBox ToBox => _to;
    internal StackPanel RouteEntries => _entries;

    public RouteQueryPanel(StudioViewModel studio, MapCanvas canvas)
    {
        _studio = studio;
        _canvas = canvas;
        var find = new Button { Content = "Find route" };
        var clear = new Button { Content = "Clear route" };
        find.Click += (_, _) => Query();
        clear.Click += (_, _) => Clear();
        _from.SelectionChanged += (_, _) => Clear();
        _to.SelectionChanged += (_, _) => Clear();
        var controls = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        foreach (var control in new Control[] { new TextBlock { Text = "From" }, _from,
                     new TextBlock { Text = "To" }, _to, find, clear }) controls.Children.Add(control);
        Children.Add(controls);
        Children.Add(_result);
        Children.Add(new ScrollViewer { MaxHeight = 110, Content = _entries });
    }
    public void RefreshDocument()
    {
        var doc = _studio.Document;
        if (ReferenceEquals(doc, _document)) return;
        _document = doc;
        Clear();
        var rooms = doc?.Rooms.OrderBy(r => r.Id, StringComparer.Ordinal)
            .Select(r => new RoomChoice(r.Id, r.FloorId, r.DisplayLabel + " · " + r.Id)).ToArray()
            ?? Array.Empty<RoomChoice>();
        _from.ItemsSource = rooms;
        _to.ItemsSource = rooms;
        _from.SelectedIndex = -1;
        _to.SelectedIndex = -1;
    }
    private void Clear()
    {
        _canvas.SetRouteConnections(Array.Empty<string>());
        _result.Text = "Select two rooms.";
        _entries.Children.Clear();
    }
    internal void Query()
    {
        Clear();
        if (_document == null || _from.SelectedItem is not RoomChoice from || _to.SelectedItem is not RoomChoice to) return;
        var route = DungeonRouteQuery.Find(_document, from.FloorId, from.Id, to.Id);
        if (!route.Found) { _result.Text = "sem rota"; return; }
        _canvas.SetRouteConnections(route.ConnectionIds);
        _result.Text = "Route · " + route.ConnectionIds.Count + " passages";
        for (var index = 0; index < route.RoomIds.Count; index++)
        {
            AddEntry(_studio.RoomDirectoryEntries.FirstOrDefault(e => e.Id == route.RoomIds[index]));
            if (index < route.ConnectionIds.Count)
                AddEntry(_studio.PassageDirectoryEntries.FirstOrDefault(e => e.Id == route.ConnectionIds[index]));
        }    }

    private void AddEntry(DungeonDirectoryEntry? entry)
    {
        if (entry == null) return;
        var button = new Button { Content = entry.Label };
        Avalonia.Automation.AutomationProperties.SetName(button, entry.AccessibleName);
        button.Click += (_, _) => _studio.SelectDirectoryEntry(entry);
        _entries.Children.Add(button);
    }
}
