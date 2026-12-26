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
    private readonly Button _exportButton = new() { Content = "Export image", IsEnabled = false };
    private readonly Button _recoverButton = new() { Content = "Recover", IsEnabled = false };
    private readonly Button _authorButton = new() { Content = "Edit annotations", IsEnabled = false };
    private readonly Button _undoButton = new() { Content = "Undo" };
    private readonly Button _redoButton = new() { Content = "Redo" };
    private readonly Button _fitButton = new() { Content = "Fit", IsEnabled = false };
    private readonly TextBox _edgeCoordinate = new() { Width = 90, PlaceholderText = "Edge cm" };
    private readonly Button _previewEdge = new() { Content = "Preview left edge", IsEnabled = false };
    private CityParcelPreview? _parcelPreview;
    private readonly TextBlock _previewSummary = new() { TextWrapping = TextWrapping.Wrap };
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
    private bool _closeConfirmed;
    private EventHandler<RoutedEventArgs>? _backClickHandler;
    private bool _refreshingViews;

    internal CitySession Session => _session;
    internal ListBox ElementsList => _elements;
    internal ListBox PinnedSelectionList => _pinnedSelection;
    internal TextBox SearchInput => _searchInput;
    internal Button AuthorButton => _authorButton;
    internal StackPanel RelatedLinks => _relatedLinks;
    internal Button BackButton => _backButton;
    internal CityAuthoringDialog? ActiveAuthorDialog { get; private set; }
    internal TextBox SeedInput => _seedInput;
    internal string? CanvasSelectedId => _canvas.SelectedId;
    internal string InspectorText => _facts.Text ?? string.Empty;
    internal string StatusMessage => _status.Text ?? string.Empty;
    internal TextBox ParcelEdgeCoordinate => _edgeCoordinate;
    internal CityParcelPreview? ActiveParcelPreview => _parcelPreview;
    internal Button ParcelPreviewButton => _previewEdge;
    internal CityParcelPreview? CanvasParcelPreview => _canvas.ParcelPreview;
    internal string ParcelPreviewSummary => _previewSummary.Text ?? string.Empty;

    public MainWindow() : this(new CitySession())
    {
    }

    internal MainWindow(CitySession session)
    {
        _session = session;
        Closed += (_, _) => _session.Dispose();
        Closing += async (_, e) =>
        {
            if (_closeConfirmed || !_session.IsDirty) return;
            e.Cancel = true;
            if (await ResolveChangesAsync())
            {
                _closeConfirmed = true;
                Close();
            }
        };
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
        _seedInput.KeyDown += async (_, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter && await ResolveChangesAsync()) Generate();
        };
        _generateButton.Click += async (_, _) => { if (await ResolveChangesAsync()) Generate(); };
        _openButton.Click += async (_, _) => { if (await ResolveChangesAsync()) await OpenAsync(); };
        _saveButton.Click += async (_, _) => await SaveAsync();
        _exportButton.Click += async (_, _) => await ExportImageAsync();
        _authorButton.Click += async (_, _) =>
        {
            var expected = _session.AuthoringPublication;
            var selected = _session.Selection;
            if (expected is null || selected is null) return;
            var dialog = new CityAuthoringDialog(selected, expected.Snapshot);
            ActiveAuthorDialog = dialog;
            CityAuthoringDialog.Command? command;
            try { command = await dialog.ShowDialog<CityAuthoringDialog.Command?>(this); }
            finally { ActiveAuthorDialog = null; }
            if (command is null) return;
            var result = _session.Apply(expected, (city, snapshot) => command(city, snapshot));
            SetStatus(result.Succeeded ? "Annotations updated. Save to persist changes." : FormatError(result.Error!));
            UpdateInspector();
            UpdateAuthorControls();
        };
        _recoverButton.Click += (_, _) =>
        {
            var outcome = _session.RestoreAuthoring();
            SetStatus($"Recovery: {outcome}");
            _recoverButton.IsEnabled = _session.RecoveryRequired;
            UpdateInspector();
            UpdateAuthorControls();
        };
        _undoButton.Click += (_, _) => { _session.UndoAuthoring(); UpdateInspector(); };
        _redoButton.Click += (_, _) => { _session.RedoAuthoring(); UpdateInspector(); };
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
        toolbar.Children.Add(_exportButton);
        toolbar.Children.Add(_recoverButton);
        toolbar.Children.Add(_authorButton);
        toolbar.Children.Add(_undoButton);
        toolbar.Children.Add(_redoButton);
        toolbar.Children.Add(_fitButton);
        toolbar.Children.Add(_edgeCoordinate);
        toolbar.Children.Add(_previewEdge);
        _previewEdge.Click += (_, _) => PreviewSelectedLotEdge();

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
        inspectorContent.Children.Add(_previewSummary);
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
        _recoverButton.IsEnabled = _session.RecoveryRequired;
        PublishCurrentSnapshot();
        SetStatus(_session.RecoveryRequired
            ? "City opened. An interrupted annotation save requires recovery."
            : _session.CompanionError is { } error
                ? $"City opened read-only for annotations. {FormatError(error)}"
                : $"Opened {_session.Current!.Document.DocumentId} from {Path.GetFileName(path)}.");
    }

    private async Task SaveAsync()
    {
        if (_session.Current is null) return;
        if (_session.HasAuthoringFile)
        {
            var outcome = _session.SaveAuthoring();
            _recoverButton.IsEnabled = _session.RecoveryRequired;
            SetStatus(outcome switch
            {
                City.ProjectFiles.CityCompanionSaveOutcome.Saved => "City annotations saved.",
                City.ProjectFiles.CityCompanionSaveOutcome.CleanupPending => "Annotations saved. Recovery cleanup is required.",
                _ => $"City annotations could not be saved. {outcome}. Your edits remain in the session."
            });
            UpdateAuthorControls();
            return;
        }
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
        var opened = _session.Open(path);
        if (!opened.Succeeded)
        {
            SetStatus($"City saved. Could not open its annotation session: {FormatError(opened.Error!)}");
            return;
        }
        PublishCurrentSnapshot();
        _currentPath = path;
        _recoverButton.IsEnabled = _session.RecoveryRequired;
        SetStatus($"Saved {_session.Current!.Document.DocumentId} to {Path.GetFileName(path)}.");
    }

    private async Task ExportImageAsync()
    {
        if (_session.Current is not { } snapshot || _canvas.Transform is not { } transform) return;
        var size = _canvas.Bounds.Size;
        var scaling = RenderScaling;
        var choices = new CityLayerDialog();
        var layers = await choices.ShowDialog<CityMapLayers?>(this);
        if (layers is null) return;
        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Export City image",
                SuggestedFileName = "city-map.png",
                DefaultExtension = "png"
            });
            if (file is null) return;
            if (!ReferenceEquals(snapshot, _session.Current)) { SetStatus("City changed. Export cancelled."); return; }
            var png = CityImageExport.Render(snapshot, transform, size, scaling, layers.Value);
            _session.PublishImage(snapshot, file.Path.LocalPath, png);
            SetStatus("City image exported.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            SetStatus($"Image export failed: {error.Message}");
        }
    }

    private async Task<bool> ResolveChangesAsync()
    {
        if (!_session.IsDirty) return true;
        var dialog = new Window { Title = "Unsaved annotations", Width = 420, Height = 170,
            WindowStartupLocation = WindowStartupLocation.CenterOwner };
        var panel = new StackPanel { Margin = new Thickness(16), Spacing = 12 };
        panel.Children.Add(new TextBlock { Text = "Save annotations before leaving this City?" });
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        foreach (var choice in new[] { "Save", "Discard", "Cancel" })
        {
            var button = new Button { Content = choice };
            button.Click += (_, _) => dialog.Close(choice);
            buttons.Children.Add(button);
        }
        panel.Children.Add(buttons);
        dialog.Content = panel;
        var answer = await dialog.ShowDialog<string?>(this);
        if (answer == "Discard") return true;
        if (answer != "Save") return false;
        await SaveAsync();
        return !_session.IsDirty;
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
        _parcelPreview = null;
        _canvas.ParcelPreview = null;
        _previewSummary.Text = string.Empty;
        _canvas.SelectedId = null;
        _saveButton.IsEnabled = true;
        _exportButton.IsEnabled = _session.HasAuthoringFile && !_session.RecoveryRequired && _session.CompanionError is null;
        _fitButton.IsEnabled = true;
        RefreshSelectionViews();
        UpdateAuthorControls();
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
        if (_parcelPreview is not null && !StringComparer.Ordinal.Equals(_parcelPreview.Lot.Id, _session.Selection?.Id))
        {
            _parcelPreview = null;
            _canvas.ParcelPreview = null;
            _previewSummary.Text = string.Empty;
        }
        _previewEdge.IsEnabled = _session.Current is not null && _session.Selection?.Kind == CityEntityKind.Lot;
        _canvas.SelectedId = _session.Selection?.Id;
        RefreshElementLists();
        UpdateInspector();
        UpdateAuthorControls();
        _canvas.InvalidateVisual();
    }

    internal void PreviewSelectedLotEdge()
    {
        if (_session.Current is not { } snapshot || _session.Selection is not { Kind: CityEntityKind.Lot } selected ||
            !long.TryParse(_edgeCoordinate.Text, NumberStyles.None, CultureInfo.InvariantCulture, out var coordinate))
        {
            _parcelPreview = null;
            _canvas.ParcelPreview = null;
            _previewSummary.Text = string.Empty;
            _canvas.InvalidateVisual();
            return;
        }
        var lot = snapshot.Document.Lots.FirstOrDefault(x => x.Id == selected.Id);
        if (lot is null || !CityParcelPreviewFactory.TryCreate(snapshot, lot, CityParcelEdge.Left, coordinate, out var preview) || preview is null)
        {
            _parcelPreview = null;
            _canvas.ParcelPreview = null;
            _previewSummary.Text = string.Empty;
            _canvas.InvalidateVisual();
            SetStatus("Invalid parcel edge preview.");
            return;
        }
        _parcelPreview = preview;
        _canvas.ParcelPreview = preview;
        static string Describe(IReadOnlyList<string> values) => values.Count == 0 ? "none" : string.Join(", ", values);
        _previewSummary.Text = $"Frontage: {Describe(preview.SharedFrontage)}; crossings: {Describe(preview.Crossings)}; affected buildings: {Describe(preview.AffectedBuildings)}; affected lots: {Describe(preview.AffectedLots)}";
        _canvas.InvalidateVisual();
        SetStatus("Parcel edge preview updated. No document changes were made.");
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

    private void UpdateAuthorControls()
    {
        _authorButton.IsEnabled = _session.HasAuthoringFile && !_session.RecoveryRequired &&
            _session.CompanionError is null && _session.Selection?.Kind is CityEntityKind.Block or CityEntityKind.Building;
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
        var authored = _session.Authoring;
        _facts.Text = CitySelection.BuildFacts(snapshot, selection);
        if (authored is not null)
        {
            var id = _session.SelectionId;
            var notes = authored.BuildingDetails.Where(b => b.BuildingId == id).Select(b => $"Building name: {b.Name}")
                .Concat(authored.DistrictMemberships.Where(m => m.BlockId == id)
                    .Select(m => $"District: {authored.Districts.First(d => d.Id == m.DistrictId).Name}"))
                .Concat(authored.OperatesAt.Where(r => r.BuildingId == id)
                    .Select(r => $"Establishment: {authored.Establishments.First(e => e.Id == r.EstablishmentId).Name}"));
            _facts.Text += Environment.NewLine + $"Annotations: {(_session.IsDirty ? "unsaved" : "saved")}" +
                Environment.NewLine + string.Join(Environment.NewLine, notes);
        }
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
