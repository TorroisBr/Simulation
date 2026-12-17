using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Dungeon.Core;

namespace Dungeon.Studio;

/// <summary>Contextual document authoring. Choices carry IDs independently of their display labels.</summary>
internal sealed class RoomContentEditor : StackPanel
{
    private sealed record Choice<T>(T Value, string Label)
    {
        public override string ToString() => Label;
    }

    private readonly StudioViewModel _studio;
    private readonly TextBox _description = Text("Room description", true);
    private readonly TextBox _purpose = Text("Room purpose");
    private readonly ComboBox _items = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly TextBox _name = Text("Item name");
    private readonly TextBox _details = Text("Item description", true);
    private readonly ComboBox _owner = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ComboBox _reference = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly TextBlock _context = new() { TextWrapping = Avalonia.Media.TextWrapping.Wrap };
    private readonly ComboBox _mechanisms = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ComboBox _doors = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly TextBlock _mechanismContext = new() { TextWrapping = Avalonia.Media.TextWrapping.Wrap };
    private readonly TextBox _mechanismName = Text("Mechanism name");
    private readonly TextBox _mechanismDescription = Text("Mechanism description", true);
    private DungeonDocument? _lastDocument;
    private string? _lastRoom;
    private bool _refreshing;

    public RoomContentEditor(StudioViewModel studio)
    {
        _studio = studio;
        Spacing = 6;
        AddLabel("Description", _description);
        AddLabel("Purpose", _purpose);
        AddButton("Apply room description and purpose", () =>
        {
            if (_studio.SelectedRoomId is string id)
                _studio.ApplyContentCommand(new EditRoomAuthoringCommand(id, _description.Text ?? "", _purpose.Text ?? ""));
        });
        AddLabel("Contents in this room", _items);
        AddLabel("Name", _name);
        AddLabel("Description", _details);
        AddLabel("Owner", _owner);
        AddLabel("Door or mechanism reference", _reference);
        Children.Add(_context);
        AddButton("Add object", () => CreateItem(AuthoredContentKind.Object));
        AddButton("Add container", () => CreateItem(AuthoredContentKind.Container));
        AddButton("Apply selected item", EditItem);
        AddButton("Delete selected item", () =>
        {
            if (_items.SelectedItem is Choice<string> selected)
                _studio.ApplyContentCommand(new DeleteAuthoredContentCommand(selected.Value));
        });
        AddLabel("Door mechanisms", _mechanisms);
        AddLabel("Exact door (fixed after creation)", _doors);
        AddLabel("Mechanism name", _mechanismName);
        AddLabel("Mechanism description", _mechanismDescription);
        Children.Add(_mechanismContext);
        AddButton("Create mechanism", () =>
        {
            if (_doors.SelectedItem is Choice<string> door)
                _studio.ApplyContentCommand(new CreateDoorMechanismCommand(new DoorMechanism(
                    "mechanism-v1-" + Guid.NewGuid().ToString("D"), door.Value,
                    _mechanismName.Text ?? "", _mechanismDescription.Text ?? "")));
        });
        AddButton("Apply mechanism description", () =>
        {
            var current = Document?.DoorMechanisms.FirstOrDefault(x => x.Id == (_mechanisms.SelectedItem as Choice<string>)?.Value);
            if (current != null) _studio.ApplyContentCommand(new EditDoorMechanismDescriptionCommand(
                current with { Name = _mechanismName.Text ?? "", Description = _mechanismDescription.Text ?? "" }));
        });
        AddButton("Delete mechanism", () =>
        {
            if (_mechanisms.SelectedItem is Choice<string> selected)
                _studio.ApplyContentCommand(new DeleteDoorMechanismCommand(selected.Value));
        });
        _items.SelectionChanged += (_, _) => { if (!_refreshing) LoadItem(); };
        _mechanisms.SelectionChanged += (_, _) => { if (!_refreshing) LoadMechanism(); };
        _reference.SelectionChanged += (_, _) => { if (!_refreshing) UpdateContext(); };
        RefreshDocument();
    }

    private DungeonDocument? Document => _studio.Document;
    private static TextBox Text(string hint, bool multiline = false)
    {
        var box = new TextBox { PlaceholderText = hint, AcceptsReturn = multiline, MinHeight = multiline ? 60 : 0,
            TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        AutomationProperties.SetName(box, hint);
        return box;
    }
    private void AddLabel(string label, Control control)
    {
        Children.Add(new TextBlock { Text = label });
        Children.Add(control);
    }
    private void AddButton(string label, Action action)
    {
        var button = new Button { Content = label, HorizontalAlignment = HorizontalAlignment.Stretch };
        button.Click += (_, _) => action();
        Children.Add(button);
    }
    private static void Choices<T>(ComboBox box, IEnumerable<Choice<T>> values, Func<T, bool>? select = null)
    {
        var list = values.ToArray();
        box.ItemsSource = list;
        box.SelectedItem = select == null ? null : list.FirstOrDefault(x => select(x.Value));
    }
    public void RefreshDocument()
    {
        var doc = Document;
        var room = _studio.SelectedRoomId;
        if (ReferenceEquals(doc, _lastDocument) && room == _lastRoom) return;
        var selectedItem = room == _lastRoom ? (_items.SelectedItem as Choice<string>)?.Value : null;
        var selectedMechanism = (_mechanisms.SelectedItem as Choice<string>)?.Value;
        _lastDocument = doc; _lastRoom = room;
        _refreshing = true;
        try
        {
            var text = doc?.RoomTexts.FirstOrDefault(x => x.RoomId == room);
            _description.Text = text?.Description ?? "";
            _purpose.Text = text?.Purpose ?? "";
            if (doc == null || room == null) return;
            var containers = doc.AuthoredContents.Where(x => x.Kind == AuthoredContentKind.Container &&
                x.Owner.Kind == ContentOwnerKind.Room && x.Owner.Id == room).Select(x => x.Id).ToHashSet();
            Choices(_items, doc.AuthoredContents.Where(x => x.Owner.Kind == ContentOwnerKind.Room && x.Owner.Id == room ||
                x.Owner.Kind == ContentOwnerKind.Container && containers.Contains(x.Owner.Id))
                .OrderBy(x => x.Name, StringComparer.Ordinal).ThenBy(x => x.Id, StringComparer.Ordinal)
                .Select(x => new Choice<string>(x.Id, x.Kind + " · " + x.Name + " · " + x.Id)), x => x == selectedItem);
            Choices(_mechanisms, doc.DoorMechanisms.OrderBy(x => x.Id, StringComparer.Ordinal)
                .Select(x => new Choice<string>(x.Id, x.Name + " · " + x.DoorId)), x => x == selectedMechanism);
            LoadMechanism();
            LoadItem();
        }
        finally { _refreshing = false; }
    }
    private string DoorLabel(DoorModel door)
    {
        var doc = Document!;
        var room = doc.Rooms.FirstOrDefault(x => x.Id == door.RoomId)?.DisplayLabel ?? door.RoomId;
        return room + " · " + door.Id;
    }
    private void LoadItem()
    {
        var doc = Document;
        if (doc == null) return;
        var item = doc.AuthoredContents.FirstOrDefault(x => x.Id == (_items.SelectedItem as Choice<string>)?.Value);
        _name.Text = item?.Name ?? "";
        _details.Text = item?.Description ?? "";
        var owners = doc.Rooms.OrderBy(x => x.Id, StringComparer.Ordinal)
            .Select(x => new Choice<ContentOwner>(new ContentOwner(ContentOwnerKind.Room, x.Id), "Room · " + x.DisplayLabel + " · " + x.Id))
            .Concat(doc.AuthoredContents.Where(x => x.Kind == AuthoredContentKind.Container)
                .OrderBy(x => x.Id, StringComparer.Ordinal)
                .Select(x => new Choice<ContentOwner>(new ContentOwner(ContentOwnerKind.Container, x.Id), "Container · " + x.Name + " · " + x.Id)));
        Choices(_owner, owners, x => x == (item?.Owner ?? new ContentOwner(ContentOwnerKind.Room, _studio.SelectedRoomId ?? "")));
        var refs = new List<Choice<ContentReference?>> { new(null, "None") };
        refs.AddRange(doc.Doors.OrderBy(x => x.Id, StringComparer.Ordinal)
            .Select(x => new Choice<ContentReference?>(new(ContentReferenceKind.Door, x.Id), "Door · " + DoorLabel(x))));
        refs.AddRange(doc.DoorMechanisms.OrderBy(x => x.Id, StringComparer.Ordinal)
            .Select(x => new Choice<ContentReference?>(new(ContentReferenceKind.Mechanism, x.Id), "Mechanism · " + x.Name + " · " + x.Id)));
        if (item?.Reference != null && !refs.Any(x => x.Value == item.Reference))
            refs.Add(new(item.Reference, "Unresolved · " + item.Reference.Id));
        Choices(_reference, refs, x => x == item?.Reference);
        UpdateContext();
    }
    private void LoadMechanism()
    {
        var doc = Document;
        if (doc == null) return;
        var mechanism = doc.DoorMechanisms.FirstOrDefault(x => x.Id == (_mechanisms.SelectedItem as Choice<string>)?.Value);
        _mechanismName.Text = mechanism?.Name ?? "";
        _mechanismDescription.Text = mechanism?.Description ?? "";
        _mechanismContext.Text = mechanism == null ? "" : ContentNavigation.Describe(doc, new(ContentReferenceKind.Mechanism, mechanism.Id));
        Choices(_doors, doc.Doors.OrderBy(x => x.Id, StringComparer.Ordinal).Select(x => new Choice<string>(x.Id, DoorLabel(x))),
            x => x == mechanism?.DoorId);
    }
    private void UpdateContext()
    {
        var reference = (_reference.SelectedItem as Choice<ContentReference?>)?.Value;
        _context.Text = Document == null || reference == null ? "" : ContentNavigation.Describe(Document, reference);
    }
    private AuthoredContent? Item(AuthoredContentKind kind, string id)
    {
        if (_owner.SelectedItem is not Choice<ContentOwner> owner) return null;
        var reference = (_reference.SelectedItem as Choice<ContentReference?>)?.Value;
        return new AuthoredContent(id, kind, _name.Text ?? "", _details.Text ?? "", owner.Value, reference);
    }
    private void CreateItem(AuthoredContentKind kind)
    {
        var item = Item(kind, "authored-item-v1-" + Guid.NewGuid().ToString("D"));
        if (item != null) _studio.ApplyContentCommand(new CreateAuthoredContentCommand(item));
    }
    private void EditItem()
    {
        var current = Document?.AuthoredContents.FirstOrDefault(x => x.Id == (_items.SelectedItem as Choice<string>)?.Value);
        if (current == null) return;
        var item = Item(current.Kind, current.Id);
        if (item != null) _studio.ApplyContentCommand(new EditAuthoredContentCommand(item));
    }
}
