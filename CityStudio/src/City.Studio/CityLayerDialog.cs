using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace City.Studio;

internal sealed class CityLayerDialog : Window
{
    internal CityLayerDialog()
    {
        Title = "Export image layers";
        Width = 300;
        Height = 290;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(16), Spacing = 8 };
        var options = new[] { CityMapLayers.Blocks, CityMapLayers.Lots, CityMapLayers.Streets, CityMapLayers.Buildings }
            .Select(layer => (Layer: layer, Box: new CheckBox { Content = layer.ToString(), IsChecked = true })).ToArray();
        foreach (var option in options) panel.Children.Add(option.Box);
        var export = new Button { Content = "Export" };
        export.Click += (_, _) => Close((CityMapLayers?)options.Where(o => o.Box.IsChecked == true)
            .Aggregate((CityMapLayers)0, (value, option) => value | option.Layer));
        var cancel = new Button { Content = "Cancel" };
        cancel.Click += (_, _) => Close();
        panel.Children.Add(export);
        panel.Children.Add(cancel);
        Content = panel;
    }
}
