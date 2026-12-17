using Avalonia;
using Avalonia.Controls;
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
    private readonly Button _recoverButton = new() { Content = "Recover", IsEnabled = false };
    private readonly Button _authorButton = new() { Content = "Edit annotations", IsEnabled = false };
    private readonly Button _undoButton = new() { Content = "Undo" };
    private readonly Button _redoButton = new() { Content = "Redo" };
    private readonly Button _fitButton = new() { Content = "Fit", IsEnabled = false };
    private readonly TextBlock _status = new() { Text = "Enter a seed and generate a City." };
    private readonly TextBlock _facts = new() { Text = "No City project is open.", TextWrapping = TextWrapping.Wrap };
    private readonly ListBox _elements = new() { Name = "CityElements", SelectionMode = SelectionMode.Single };
    private readonly CityCanvas _canvas = new();
    private IReadOnlyList<CitySelectionItem> _elementItems = Array.Empty<CitySelectionItem>();
    private string? _currentPath;
    private bool _closeConfirmed;

    internal CitySession Session => _session;
    internal ListBox ElementsList => _elements;
    internal TextBox SeedInput => _seedInput;
    internal string StatusMessage => _status.Text ?? string.Empty;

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
        _authorButton.Click += async (_, _) =>
        {
            var expected = _session.Authoring;
            var selected = _elements.SelectedItem as CitySelectionItem;
            if (expected is null || selected is null) return;
            var dialog = new CityAuthoringDialog(selected, expected);
            var command = await dialog.ShowDialog<CityAuthoringDialog.Command?>(this);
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
        _elements.SelectionChanged += (_, _) =>
        {
            var selected = _elements.SelectedItem as CitySelectionItem;
            _session.Select(selected?.Id);
            _canvas.SelectedId = selected?.Id;
            _canvas.InvalidateVisual();
            UpdateInspector();
            UpdateAuthorControls();
        };
        _canvas.TransformChanged += _session.SetCamera;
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
        toolbar.Children.Add(_recoverButton);
        toolbar.Children.Add(_authorButton);
        toolbar.Children.Add(_undoButton);
        toolbar.Children.Add(_redoButton);
        toolbar.Children.Add(_fitButton);

        var layout = new Grid();
        layout.ColumnDefinitions.Add(new ColumnDefinition(3, GridUnitType.Star));
        layout.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
        layout.RowDefinitions.Add(new RowDefinition(3, GridUnitType.Star));
        layout.RowDefinitions.Add(new RowDefinition(2, GridUnitType.Star));

        _canvas.Margin = new Thickness(0, 0, 8, 0);
        Grid.SetRowSpan(_canvas, 2);
        layout.Children.Add(_canvas);

        var inspector = new Border
        {
            Padding = new Thickness(12),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Color.Parse("#D0D4D8")),
            Child = _facts
        };
        Grid.SetColumn(inspector, 1);
        layout.Children.Add(inspector);

        var elementPanel = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 8, 0, 0) };
        var listTitle = new TextBlock { Text = "Elements", FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 4, 0, 6) };
        DockPanel.SetDock(listTitle, Dock.Top);
        elementPanel.Children.Add(listTitle);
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
        _seedInput.Text = snapshot.Document.Origin!.Seed.ToString(CultureInfo.InvariantCulture);
        _canvas.Document = snapshot.Document;
        _canvas.SelectedId = null;
        _elementItems = CitySelection.CreateList(snapshot.Document);
        _elements.ItemsSource = _elementItems;
        _elements.SelectedItem = null;
        _saveButton.IsEnabled = true;
        _fitButton.IsEnabled = true;
        UpdateInspector();
        UpdateAuthorControls();
        _canvas.Fit();
    }

    internal void SelectById(string? id)
    {
        _session.Select(id);
        _canvas.SelectedId = _session.SelectionId;
        _elements.SelectedItem = _session.SelectionId is null
            ? null
            : _elementItems.FirstOrDefault(item => StringComparer.Ordinal.Equals(item.Id, _session.SelectionId));
        _canvas.InvalidateVisual();
        UpdateInspector();
        UpdateAuthorControls();
    }

    private void UpdateAuthorControls()
    {
        _authorButton.IsEnabled = _session.HasAuthoringFile && !_session.RecoveryRequired &&
            _session.CompanionError is null && _elements.SelectedItem is CitySelectionItem { Kind: "block" or "building" };
    }

    private void UpdateInspector()
    {
        if (_session.Current is null)
        {
            _facts.Text = "No City project is open.";
            return;
        }

        var snapshot = _session.Current;
        var authored = _session.Authoring;
        _facts.Text = CitySelection.BuildFacts(snapshot.Document, CitySelection.Find(snapshot.Document, _session.SelectionId ?? string.Empty)) +
                      Environment.NewLine + Environment.NewLine + $"Result SHA-256: {snapshot.ResultSha256}" +
                      (authored is null ? string.Empty : Environment.NewLine + $"Annotations: {(_session.IsDirty ? "unsaved" : "saved")}" +
                      Environment.NewLine + string.Join(Environment.NewLine,
                          authored.BuildingDetails.Where(b => b.BuildingId == _session.SelectionId).Select(b => $"Building name: {b.Name}")
                          .Concat(authored.DistrictMemberships.Where(m => m.BlockId == _session.SelectionId)
                              .Select(m => $"District: {authored.Districts.First(d => d.Id == m.DistrictId).Name}"))
                          .Concat(authored.OperatesAt.Where(r => r.BuildingId == _session.SelectionId)
                              .Select(r => $"Establishment: {authored.Establishments.First(e => e.Id == r.EstablishmentId).Name}"))));
    }

    private void SetStatus(string text) => _status.Text = text;

    private static string FormatError(CityDiagnostic error) =>
        $"{error.Code} ({error.Pointer}): {error.Message}";
}
