using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using City.Core;

namespace City.Studio;

internal sealed class CityAuthoringDialog : Window
{
    internal delegate AuthoringResult Command(CityDocument city, AuthoringSnapshot snapshot);

    internal CityAuthoringDialog(CitySelectionItem selection, AuthoringSnapshot snapshot)
    {
        Title = $"Edit {selection.Kind} annotations";
        Width = 460;
        Height = 440;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(16), Spacing = 8 };
        Content = new ScrollViewer { Content = panel };
        panel.Children.Add(new TextBlock { Text = $"{selection.Kind}: {selection.Id}" });
        var name = new TextBox { PlaceholderText = "Name" };
        panel.Children.Add(name);

        void AddAction(string label, Func<Command?> getCommand)
        {
            var button = new Button { Content = label };
            button.Click += (_, _) =>
            {
                var command = getCommand();
                if (command is not null) Close(command);
            };
            panel.Children.Add(button);
        }

        if (selection.Kind == CityEntityKind.Block)
        {
            var classifications = Enum.GetValues<DistrictClassification>().Select(value =>
                (Value: value, Box: new CheckBox { Content = value.ToString() })).ToArray();
            foreach (var item in classifications) panel.Children.Add(item.Box);
            DistrictClassification[] SelectedClasses() => classifications.Where(item => item.Box.IsChecked == true).Select(item => item.Value).ToArray();
            AddAction("Create district on block", () =>
            {
                var text = name.Text;
                var classes = SelectedClasses();
                var id = DistrictId.FromGuid(Guid.NewGuid());
                var membership = new InitialDistrictMembership(DistrictMembershipId.FromGuid(Guid.NewGuid()), selection.Id);
                return (city, current) => CityAuthoringCommands.CreateDistrict(city, current, id, text, classes, new[] { membership });
            });
            var districts = snapshot.Districts.ToArray();
            var district = new ComboBox { ItemsSource = districts.Select(d => $"{d.Name} — {d.Id}").ToArray() };
            panel.Children.Add(district);
            district.SelectionChanged += (_, _) =>
            {
                if (district.SelectedIndex < 0) return;
                var selected = districts[district.SelectedIndex];
                name.Text = selected.Name;
                foreach (var item in classifications) item.Box.IsChecked = selected.Classifications.Contains(item.Value);
            };
            AddAction("Link block to selected district", () =>
            {
                if (district.SelectedIndex < 0) return null;
                var id = districts[district.SelectedIndex].Id;
                var membership = DistrictMembershipId.FromGuid(Guid.NewGuid());
                return (city, current) => CityAuthoringCommands.LinkBlockToDistrict(city, current, membership, id, selection.Id);
            });
            AddAction("Save selected district", () =>
            {
                if (district.SelectedIndex < 0) return null;
                var selected = districts[district.SelectedIndex];
                var text = name.Text;
                var classes = SelectedClasses();
                return (city, current) => CityAuthoringCommands.EditDistrict(city, current, selected.Id, text, classes);
            });
            var memberships = snapshot.DistrictMemberships.Where(m => m.BlockId == selection.Id).ToArray();
            var links = new ComboBox { ItemsSource = memberships.Select(m => m.DistrictId.Value).ToArray() };
            panel.Children.Add(links);
            AddAction("Unlink selected district", () =>
            {
                if (links.SelectedIndex < 0) return null;
                var id = memberships[links.SelectedIndex].Id;
                return (city, current) => CityAuthoringCommands.UnlinkBlockFromDistrict(city, current, id);
            });
        }
        else if (selection.Kind == CityEntityKind.Building)
        {
            name.Text = snapshot.BuildingDetails.FirstOrDefault(b => b.BuildingId == selection.Id)?.Name;
            AddAction("Save building name", () =>
            {
                var text = name.Text;
                var description = snapshot.BuildingDetails.FirstOrDefault(b => b.BuildingId == selection.Id)?.Description;
                return (city, current) => CityAuthoringCommands.SetBuildingDetails(city, current, selection.Id, text, description);
            });
            var kind = new ComboBox { ItemsSource = Enum.GetNames<EstablishmentKind>(), SelectedIndex = 0 };
            panel.Children.Add(kind);
            AddAction("Create and link establishment", () =>
            {
                var text = name.Text;
                var selectedKind = (EstablishmentKind)kind.SelectedIndex;
                var id = EstablishmentId.FromGuid(Guid.NewGuid());
                var link = OperatesAtId.FromGuid(Guid.NewGuid());
                return (city, current) =>
                {
                    var created = CityAuthoringCommands.CreateEstablishment(city, current, id, text, selectedKind);
                    return created.Succeeded
                        ? CityAuthoringCommands.LinkEstablishmentToBuilding(city, created.Snapshot!, link, id, selection.Id)
                        : created;
                };
            });
            var establishments = snapshot.Establishments.ToArray();
            var existing = new ComboBox { ItemsSource = establishments.Select(e => $"{e.Name} — {e.Id}").ToArray() };
            panel.Children.Add(existing);
            existing.SelectionChanged += (_, _) =>
            {
                if (existing.SelectedIndex < 0) return;
                var selected = establishments[existing.SelectedIndex];
                name.Text = selected.Name;
                kind.SelectedIndex = (int)selected.Kind;
            };
            AddAction("Save selected establishment", () =>
            {
                if (existing.SelectedIndex < 0) return null;
                var selected = establishments[existing.SelectedIndex];
                var text = name.Text;
                var selectedKind = (EstablishmentKind)kind.SelectedIndex;
                return (city, current) => CityAuthoringCommands.EditEstablishment(
                    city, current, selected.Id, text, selectedKind, selected.Description);
            });
            AddAction("Link selected establishment", () =>
            {
                if (existing.SelectedIndex < 0) return null;
                var id = establishments[existing.SelectedIndex].Id;
                var link = OperatesAtId.FromGuid(Guid.NewGuid());
                return (city, current) => CityAuthoringCommands.LinkEstablishmentToBuilding(city, current, link, id, selection.Id);
            });
            var relations = snapshot.OperatesAt.Where(r => r.BuildingId == selection.Id).ToArray();
            var links = new ComboBox { ItemsSource = relations.Select(r => r.EstablishmentId.Value).ToArray() };
            panel.Children.Add(links);
            AddAction("Unlink selected establishment", () =>
            {
                if (links.SelectedIndex < 0) return null;
                var id = relations[links.SelectedIndex].Id;
                return (city, current) => CityAuthoringCommands.UnlinkEstablishmentFromBuilding(city, current, id);
            });
        }
        var cancel = new Button { Content = "Cancel", HorizontalAlignment = HorizontalAlignment.Right };
        cancel.Click += (_, _) => Close();
        panel.Children.Add(cancel);
    }
}
