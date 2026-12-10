using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using City.Core;
using System.Globalization;

namespace City.Studio;

public sealed class MainWindow : Window
{
    private static readonly FilePickerFileType CityFileType = new("City project")
    {
        Patterns = new[] { "*.city.json" }
    };

    private readonly CitySession _session;
    private readonly TextBox _seedInput = new() { Text = "0", Width = 180 };
    private readonly Button _generateButton = new() { Content = "Generate" };
    private readonly Button _openButton = new() { Content = "Open" };
    private readonly Button _saveButton = new() { Content = "Save", IsEnabled = false };
    private readonly Button _fitButton = new() { Content = "Fit", IsEnabled = false };
    private readonly TextBlock _status = new() { Text = "Enter a seed and generate a City." };
    private readonly TextBlock _facts = new() { Text = "No City project is open.", TextWrapping = TextWrapping.Wrap };
    private readonly TextBox _searchInput = new() { PlaceholderText = "Search elements" };
    private readonly Button _backButton = new() { Content = "Back", IsEnabled = false };
    private readonly StackPanel _breadcrumbs = new() { Orientation = Orientation.Horizontal, Spacing = 4 };
    private readonly StackPanel _relatedLinks = new() { Spacing = 4 };
    private readonly ListBox _elements = new() { Name = "CityElements", SelectionMode = SelectionMode.Single };
    private readonly ListBox _pinnedSelection = new() { Name = "CitySelectedOutsideSearch", SelectionMode = SelectionMode.Single, IsVisible = false };
    private readonly TextBlock _pinnedLabel = new() { Text = "Selected (outside search)", FontWeight = FontWeight.SemiBold, IsVisible = false };
    private readonly CityCanvas _canvas = new();
    private string? _currentPath;
    private EventHandler<RoutedEventArgs>? _backClickHandler;
    private bool _refreshingViews;

    internal CitySession Session => _session;
    internal ListBox ElementsList => _elements;
    internal ListBox PinnedSelectionList => _pinnedSelection;
    internal TextBox SearchInput => _searchInput;
    internal TextBox SeedInput => _seedInput;
    internal string? CanvasSelectedId => _canvas.SelectedId;
    internal string InspectorText => _facts.Text ?? string.Empty;
    internal string StatusMessage => _status.Text ?? string.Empty;

    public MainWindow() : this(new CitySession())
    {
    }

    internal MainWindow(CitySession session)
    {
        _session = session;
        var selectionTemplate = new FuncDataTemplate<CitySelectionItem>((item, _) =>
        {
            if (item is null) return new TextBlock();
            var row = new StackPanel { Spacing = 1 };
            row.Children.Add(new TextBlock { Text = item.FriendlyLabel, TextWrapping = TextWrapping.Wrap });
            row.Children.Add(new TextBlock
            {
                Text = $"{item.Id} · {item.DocumentId} · {item.ResultDiscriminator}",
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
            });
            return row;
        });
        _elements.ItemTemplate = selectionTemplate;
        _pinnedSelection.ItemTemplate = selectionTemplate;
        Title = "City Studio";
        Width = 1180;
        Height = 760;
        MinWidth = 840;
        MinHeight = 560;

        _seedInput.PlaceholderText = "Signed Int64 seed";
        _seedInput.KeyDown += (_, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter) Generate();
        };
        _generateButton.Click += (_, _) => Generate();
        _openButton.Click += async (_, _) => await OpenAsync();
        _saveButton.Click += async (_, _) => await SaveAsync();
        _fitButton.Click += (_, _) =>
        {
            if (!_canvas.Fit()) SetStatus("Fit is waiting for a visible viewport size.");
        };
        _elements.SelectionChanged += (_, e) =>
        {
            if (_refreshingViews) return;
            var selected = _elements.SelectedItem as CitySelectionItem;
            var expectedSnapshot = selected?.Snapshot ?? e.RemovedItems.OfType<CitySelectionItem>().FirstOrDefault()?.Snapshot;
            if (expectedSnapshot is not null)
                ApplySelection(expectedSnapshot, selected, navigate: false, reveal: selected is not null);
        };
        _pinnedSelection.SelectionChanged += (_, e) =>
        {
            if (_refreshingViews) return;
            var selected = _pinnedSelection.SelectedItem as CitySelectionItem;
            var expectedSnapshot = selected?.Snapshot ?? e.RemovedItems.OfType<CitySelectionItem>().FirstOrDefault()?.Snapshot;
            if (expectedSnapshot is not null)
                ApplySelection(expectedSnapshot, selected, navigate: false, reveal: selected is not null);
        };
        _searchInput.TextChanged += (_, _) => RefreshElementLists();
        _canvas.TransformChanged += (snapshot, camera) => _session.SetCamera(snapshot, camera);
        _canvas.SelectionPicked += SelectById;
        _canvas.SizeChanged += (_, _) =>
        {
            if (_canvas.Transform is null && _session.Current is not null) _canvas.Fit();
        };

        Content = BuildLayout();
    }

    private Control BuildLayout()
    {
        var toolbar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Margin = new Thickness(12, 10)
        };
        toolbar.Children.Add(new TextBlock { Text = "Seed", VerticalAlignment = VerticalAlignment.Center });
        toolbar.Children.Add(_seedInput);
        toolbar.Children.Add(_generateButton);
        toolbar.Children.Add(_openButton);
        toolbar.Children.Add(_saveButton);
        toolbar.Children.Add(_fitButton);

        var layout = new Grid();
        layout.ColumnDefinitions.Add(new ColumnDefinition(3, GridUnitType.Star));
        layout.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
        layout.RowDefinitions.Add(new RowDefinition(3, GridUnitType.Star));
        layout.RowDefinitions.Add(new RowDefinition(2, GridUnitType.Star));

        _canvas.Margin = new Thickness(0, 0, 8, 0);
        Grid.SetRowSpan(_canvas, 2);
        layout.Children.Add(_canvas);

        var inspectorContent = new StackPanel { Spacing = 8 };
        var historyHeader = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        historyHeader.Children.Add(_backButton);
        historyHeader.Children.Add(_breadcrumbs);
        inspectorContent.Children.Add(historyHeader);
        inspectorContent.Children.Add(_facts);
        inspectorContent.Children.Add(new TextBlock { Text = "Related elements", FontWeight = FontWeight.SemiBold });
        inspectorContent.Children.Add(_relatedLinks);
        var inspector = new Border
        {
            Padding = new Thickness(12),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Color.Parse("#D0D4D8")),
            Child = new ScrollViewer { Content = inspectorContent }
        };
        Grid.SetColumn(inspector, 1);
        layout.Children.Add(inspector);

        var elementPanel = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 8, 0, 0) };
        var listTitle = new TextBlock { Text = "Elements", FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 4, 0, 6) };
        DockPanel.SetDock(listTitle, Dock.Top);
        elementPanel.Children.Add(listTitle);
        DockPanel.SetDock(_searchInput, Dock.Top);
        elementPanel.Children.Add(_searchInput);
        DockPanel.SetDock(_pinnedLabel, Dock.Top);
        elementPanel.Children.Add(_pinnedLabel);
        _pinnedSelection.Height = 58;
        DockPanel.SetDock(_pinnedSelection, Dock.Top);
        elementPanel.Children.Add(_pinnedSelection);
        elementPanel.Children.Add(_elements);
        Grid.SetColumn(elementPanel, 1);
        Grid.SetRow(elementPanel, 1);
        layout.Children.Add(elementPanel);

        var root = new DockPanel();
        DockPanel.SetDock(toolbar, Dock.Top);
        root.Children.Add(toolbar);
        var statusBar = new Border
        {
            Padding = new Thickness(12, 8),
            BorderThickness = new Thickness(0, 1, 0, 0),
            BorderBrush = new SolidColorBrush(Color.Parse("#D0D4D8")),
            Child = _status
        };
        DockPanel.SetDock(statusBar, Dock.Bottom);
        root.Children.Add(statusBar);
        var content = new Border { Padding = new Thickness(12, 0, 12, 12), Child = layout };
        root.Children.Add(content);
        return root;
    }

    internal void Generate()
    {
        var current = _session.Current;
        if (current is not null &&
            StringComparer.Ordinal.Equals(
                _seedInput.Text,
                current.Document.Origin!.Seed.ToString(CultureInfo.InvariantCulture)))
        {
            var regenerated = _session.Regenerate();
            if (!regenerated.Succeeded)
            {
                SetStatus(FormatError(regenerated.Error!));
                return;
            }

            SetStatus($"Regeneration verified for {current.Document.DocumentId}.");
            return;
        }

        var result = _session.Generate(_seedInput.Text);
        if (!result.Succeeded)
        {
            SetStatus(FormatError(result.Error!));
            return;
        }

        _currentPath = null;
        PublishCurrentSnapshot();
        SetStatus($"Generated {_session.Current!.Document.DocumentId}.");
    }

    private async Task OpenAsync()
    {
        IReadOnlyList<IStorageFile> files;
        try
        {
            files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Open City project",
                AllowMultiple = false,
                FileTypeFilter = new[] { CityFileType }
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            SetStatus($"city.io: {ex.Message}");
            return;
        }

        if (files.Count == 0) return;
        var path = files[0].Path.LocalPath;
        var result = _session.Open(path);
        if (!result.Succeeded)
        {
            SetStatus(FormatError(result.Error!));
            return;
        }

        _currentPath = path;
        PublishCurrentSnapshot();
        SetStatus($"Opened {_session.Current!.Document.DocumentId} from {Path.GetFileName(path)}.");
    }

    private async Task SaveAsync()
    {
        if (_session.Current is null) return;
        IStorageFile? file;
        try
        {
            file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Save City project",
                SuggestedFileName = _currentPath is null ? "city.city.json" : Path.GetFileName(_currentPath),
                FileTypeChoices = new[] { CityFileType }
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            SetStatus($"city.io: {ex.Message}");
            return;
        }

        if (file is null) return;
        var path = file.Path.LocalPath;
        var exists = File.Exists(path);
        if (exists && !await ConfirmReplaceAsync(Path.GetFileName(path))) return;

        var saved = _session.Save(path, replaceConfirmed: exists);
        if (saved.Committed) _currentPath = path;
        if (!saved.Succeeded)
        {
            var committedText = saved.Committed ? " The file was committed." : string.Empty;
            SetStatus(FormatError(saved.Error!) + committedText);
            return;
        }

        SetStatus($"Saved {_session.Current.Document.DocumentId} to {Path.GetFileName(path)}.");
    }

    private async Task<bool> ConfirmReplaceAsync(string fileName)
    {
        var dialog = new Window
        {
            Title = "Replace existing file?",
            Width = 420,
            Height = 170,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        var panel = new StackPanel { Margin = new Thickness(16), Spacing = 12 };
        panel.Children.Add(new TextBlock { Text = $"Replace the existing file '{fileName}'?", TextWrapping = TextWrapping.Wrap });
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        var cancel = new Button { Content = "Cancel", IsCancel = true };
        var replace = new Button { Content = "Replace", IsDefault = true };
        cancel.Click += (_, _) => dialog.Close(false);
        replace.Click += (_, _) => dialog.Close(true);
        buttons.Children.Add(cancel);
        buttons.Children.Add(replace);
        panel.Children.Add(buttons);
        dialog.Content = panel;
        return await dialog.ShowDialog<bool>(this);
    }

    internal void PublishCurrentSnapshot()
    {
        var snapshot = _session.Current!;
        _refreshingViews = true;
        try
        {
            _searchInput.Text = string.Empty;
        }
        finally
        {
            _refreshingViews = false;
        }

        _seedInput.Text = snapshot.Document.Origin!.Seed.ToString(CultureInfo.InvariantCulture);
        _canvas.Snapshot = snapshot;
        _canvas.SelectedId = null;
        _saveButton.IsEnabled = true;
        _fitButton.IsEnabled = true;
        RefreshSelectionViews();
        _canvas.Fit();
    }

    internal void SelectById(CitySnapshot snapshot, string? id)
    {
        if (id is null)
        {
            ApplySelection(snapshot, null, navigate: false, reveal: false);
            return;
        }

        var selected = CitySelection.FindById(snapshot, id);
        if (selected is null)
        {
            SetStatus("The map selection could not be resolved in the displayed City document.");
            return;
        }

        ApplySelection(snapshot, selected, navigate: false, reveal: false);
    }

    private void ApplySelection(CitySnapshot snapshot, CitySelectionItem? item, bool navigate, bool reveal)
    {
        var result = navigate
            ? item is null
                ? CityActionResult.Failure(new CityDiagnostic("city.invalid-input", "/navigation", "A related City element must be selected."))
                : _session.Navigate(snapshot, item)
            : _session.Select(snapshot, item);
        if (!result.Succeeded)
        {
            SetStatus(FormatError(result.Error!));
            return;
        }

        RefreshSelectionViews();
        if (reveal && _session.Selection is { } selected)
        {
            if (_canvas.Transform is { } transform &&
                CityViewport.TryReveal(snapshot, selected, transform, _canvas.Bounds.Width, _canvas.Bounds.Height, out var revealed))
            {
                _canvas.SetTransform(snapshot, revealed);
            }
            else
            {
                SetStatus($"Selected {selected.FriendlyLabel}; it could not be brought into view with the current canvas.");
                return;
            }
        }

        SetStatus(item is null
            ? "City element selection cleared."
            : $"Selected {item.FriendlyLabel} in {snapshot.Document.DocumentId}.");
    }

    private void GoBack(CitySnapshot expectedSnapshot)
    {
        var result = _session.Back(expectedSnapshot);
        if (!result.Succeeded)
        {
            SetStatus(FormatError(result.Error!));
            return;
        }

        RefreshSelectionViews();
        RevealCurrentSelection(expectedSnapshot);
    }

    private void GoToBreadcrumb(CitySnapshot expectedSnapshot, CitySelectionItem displayedEntry, int index)
    {
        var result = _session.NavigateToTrail(expectedSnapshot, index, displayedEntry);
        if (!result.Succeeded)
        {
            SetStatus(FormatError(result.Error!));
            return;
        }

        RefreshSelectionViews();
        RevealCurrentSelection(expectedSnapshot);
    }

    private void RevealCurrentSelection(CitySnapshot snapshot)
    {
        if (!ReferenceEquals(snapshot, _session.Current)) return;
        if (_session.Selection is not { } selected) return;
        if (_canvas.Transform is { } transform &&
            CityViewport.TryReveal(snapshot, selected, transform, _canvas.Bounds.Width, _canvas.Bounds.Height, out var revealed))
        {
            _canvas.SetTransform(snapshot, revealed);
            SetStatus($"Showing {selected.FriendlyLabel} from the navigation trail.");
        }
        else
        {
            SetStatus($"Selected {selected.FriendlyLabel}; it could not be brought into view with the current canvas.");
        }
    }

    private void RefreshSelectionViews()
    {
        _canvas.SelectedId = _session.Selection?.Id;
        RefreshElementLists();
        UpdateInspector();
        _canvas.InvalidateVisual();
    }

    private void RefreshElementLists()
    {
        var snapshot = _session.Current;
        _refreshingViews = true;
        try
        {
            if (snapshot is null)
            {
                _pinnedLabel.IsVisible = false;
                _pinnedSelection.IsVisible = false;
                _pinnedSelection.ItemsSource = Array.Empty<CitySelectionItem>();
                _elements.ItemsSource = Array.Empty<CitySelectionItem>();
                _elements.SelectedItem = null;
                return;
            }

            var elementItems = CitySelection.Search(snapshot, _searchInput.Text);
            var selection = _session.Selection is { } active && ReferenceEquals(active.Snapshot, snapshot) ? active : null;
            var selectedMatch = selection is null
                ? null
                : elementItems.FirstOrDefault(item => item.Kind == selection.Kind && StringComparer.Ordinal.Equals(item.Id, selection.Id));
            var pinned = selection is not null && !string.IsNullOrEmpty(_searchInput.Text) && selectedMatch is null;

            _elements.ItemsSource = elementItems;
            _elements.SelectedItem = selectedMatch;
            _pinnedSelection.ItemsSource = pinned ? new[] { selection! } : Array.Empty<CitySelectionItem>();
            _pinnedSelection.SelectedItem = pinned ? selection : null;
            _pinnedLabel.IsVisible = pinned;
            _pinnedSelection.IsVisible = pinned;
            UpdateHistoryControls();
        }
        finally
        {
            _refreshingViews = false;
        }
    }

    private void UpdateHistoryControls()
    {
        _backButton.IsEnabled = _session.NavigationTrail.Count > 1;
        if (_backClickHandler is not null) _backButton.Click -= _backClickHandler;
        _backClickHandler = _session.Current is { } expectedSnapshot
            ? (_, _) => GoBack(expectedSnapshot)
            : null;
        if (_backClickHandler is not null) _backButton.Click += _backClickHandler;
        _breadcrumbs.Children.Clear();
        var trail = _session.NavigationTrail;
        for (var index = 0; index < trail.Count; index++)
        {
            var capturedIndex = index;
            var capturedEntry = trail[index];
            var capturedSnapshot = capturedEntry.Snapshot;
            var button = new Button
            {
                Content = capturedEntry.FriendlyLabel,
                IsEnabled = index != trail.Count - 1,
                Padding = new Thickness(4, 2),
            };
            button.Click += (_, _) => GoToBreadcrumb(capturedSnapshot, capturedEntry, capturedIndex);
            _breadcrumbs.Children.Add(button);
        }
    }

    private void UpdateInspector()
    {
        var snapshot = _session.Current;
        _relatedLinks.Children.Clear();
        if (snapshot is null)
        {
            _facts.Text = "No City project is open.";
            return;
        }

        var selection = _session.Selection;
        _facts.Text = CitySelection.BuildFacts(snapshot, selection);
        if (selection is null || !ReferenceEquals(selection.Snapshot, snapshot)) return;

        foreach (var link in _session.GetRelatedLinks(snapshot, selection))
        {
            var button = new Button { Content = link.DisplayText, Tag = link, HorizontalAlignment = HorizontalAlignment.Stretch };
            button.Click += (_, _) => ApplySelection(snapshot, ((CityNavigationLink)button.Tag!).Target, navigate: true, reveal: true);
            _relatedLinks.Children.Add(button);
        }
    }

    private void SetStatus(string text) => _status.Text = text;

    private static string FormatError(CityDiagnostic error) =>
        $"{error.Message} ({error.Code}, {error.Pointer})";
}
