using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using WorldAtlas.Observations.Models;
using WorldAtlas.Observations.Navigation;
using WorldAtlas.Desktop.Settings;
using WorldAtlas.Desktop.ViewModels;
using WorldAtlas.Desktop.Dungeon;
using WorldAtlas.Desktop.City;
using WorldAtlas.Desktop.Live;

namespace WorldAtlas.Desktop;

internal readonly record struct CityDocumentPickerResult(bool WasCancelled, string? LocalPath)
{
    public static CityDocumentPickerResult Cancelled => new(true, null);
    public static CityDocumentPickerResult Selected(string? localPath) => new(false, localPath);
}

public sealed partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private readonly DungeonDocumentReader _dungeonDocumentReader = new();
    private readonly DungeonPaneViewModel _dungeonPaneViewModel = new();
    private readonly CityDocumentReader _cityDocumentReader = new();
    private readonly CityPaneViewModel _cityPaneViewModel = new();
    private CancellationTokenSource? _standaloneOpenCancellation;
    private Control? _worldFocusBeforeStandalone;
    private bool _standaloneOpenPending;
    private bool _windowClosed;
    private bool _allowWindowClose;
    private bool _closeWorkflowPending;
    private readonly Func<string, string, Task<bool>> _confirm;
    private readonly Func<string, Task<CityDocumentPickerResult>> _cityDocumentPathPicker;
    private readonly Func<string, string, Task>? _showNotice;
    private Task _closedCleanupTask = Task.CompletedTask;
    private Task _cityBindingActionTask = Task.CompletedTask;

    internal Task ClosedCleanupTask => _closedCleanupTask;

    public MainWindow() : this(LoadBundledViewModel())
    {
    }

    public MainWindow(MainWindowViewModel viewModel) : this(viewModel, null, null, null)
    {
    }

    internal MainWindow(MainWindowViewModel viewModel, Func<string, string, Task<bool>>? confirm)
        : this(viewModel, confirm, null, null)
    {
    }

    internal MainWindow(
        MainWindowViewModel viewModel,
        Func<string, string, Task<bool>>? confirm,
        Func<string, Task<CityDocumentPickerResult>>? cityDocumentPathPicker,
        Func<string, string, Task>? showNotice = null)
    {
        _viewModel = viewModel;
        _confirm = confirm ?? ShowConfirmationAsync;
        _cityDocumentPathPicker = cityDocumentPathPicker ?? PickCityDocumentPathAsync;
        _showNotice = showNotice;
        InitializeComponent();
        DataContext = viewModel;
        DungeonPane.DataContext = _dungeonPaneViewModel;
        CityPane.DataContext = _cityPaneViewModel;
        ApplyUiScale();
        MapView.HexSelected += viewModel.SelectMapHex;
        DungeonCanvas.SelectionChanged += OnDungeonCanvasSelectionChanged;
        CityCanvas.SelectionChanged += OnCityCanvasSelectionChanged;
        Closing += OnWindowClosing;
        Closed += (_, _) =>
        {
            _windowClosed = true;
            _standaloneOpenCancellation?.Cancel();
            _closedCleanupTask = DisposeLiveAsync();
        };
        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainWindowViewModel.NavigationKind))
            {
                RefreshNavigationTabs();
            }
            else if (args.PropertyName == nameof(MainWindowViewModel.UiScalePercent))
            {
                ApplyUiScale();
            }
        };
        RefreshNavigationTabs();
    }

    private async Task DisposeLiveAsync() => await _viewModel.Live.DisposeAsync();

    private static MainWindowViewModel LoadBundledViewModel()
    {
        var fixtureDirectory = Path.Combine(AppContext.BaseDirectory, "fixtures", "demo");
        return MainWindowViewModel.LoadBundledDemo(fixtureDirectory);
    }

    private void OnWorldClick(object? sender, RoutedEventArgs e) => _viewModel.SetNavigationKind(AtlasEntityKind.World);

    private void OnHexesClick(object? sender, RoutedEventArgs e) => _viewModel.SetNavigationKind(AtlasEntityKind.Hex);

    private void OnLocationsClick(object? sender, RoutedEventArgs e) => _viewModel.SetNavigationKind(AtlasEntityKind.Location);

    private void OnCitiesClick(object? sender, RoutedEventArgs e) => _viewModel.SetNavigationKind(AtlasEntityKind.City);

    private void OnEntitySelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.OfType<NavigationItem>().FirstOrDefault() is { } item)
        {
            _viewModel.SelectEntity(item.Key);
        }
    }

    private void OnCompareClick(object? sender, RoutedEventArgs e) => _viewModel.CompareSelectedObservations();

    private void OnComparisonEntryClick(object? sender, RoutedEventArgs e)
    {
        if ((sender as Control)?.DataContext is ComparisonDifferenceViewModel row)
        {
            _viewModel.SelectComparisonEntity(row);
        }
    }

    private async void OnOpenClick(object? sender, RoutedEventArgs e)
    {
        if (_viewModel.Live.IsSessionActive)
        {
            await ShowNoticeAsync("Live Lab is active", "Stop the live run before replacing its current observation with an offline file.");
            return;
        }

        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Open a supported Atlas observation",
                AllowMultiple = false,
                FileTypeFilter =
                [
                    new FilePickerFileType("Atlas observation JSON")
                    {
                        Patterns = ["*.atlas-observation.json", "*.json"]
                    }
                ]
            });

            if (files.Count == 0)
            {
                return;
            }

            var path = files[0].TryGetLocalPath();
            if (path is not null)
            {
                await _viewModel.LoadObservationFileAsync(path);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            await ShowNoticeAsync("File open failed", exception.Message);
        }
    }

    private async void OnOpenDungeonClick(object? sender, RoutedEventArgs e) =>
        await OpenDungeonDocumentAsync();

    private async void OnOpenCityClick(object? sender, RoutedEventArgs e) =>
        await OpenCityDocumentAsync();

    private void OnLinkSelectedCityDocumentClick(object? sender, RoutedEventArgs e) =>
        StartCityBindingAction(CityBindingWriteMode.Link);

    private void OnOpenLinkedCityDocumentClick(object? sender, RoutedEventArgs e) =>
        StartCityBindingAction(null);

    private void OnRelinkSelectedCityDocumentClick(object? sender, RoutedEventArgs e) =>
        StartCityBindingAction(CityBindingWriteMode.Relink);

    internal Task CityBindingActionTaskForTests => _cityBindingActionTask;

    private void StartCityBindingAction(CityBindingWriteMode? writeMode)
    {
        if (_standaloneOpenPending || _windowClosed)
        {
            return;
        }

        _cityBindingActionTask = OpenSelectedCityBindingAsync(writeMode);
    }

    private async Task OpenSelectedCityBindingAsync(CityBindingWriteMode? writeMode)
    {
        if (_standaloneOpenPending || _windowClosed)
        {
            return;
        }

        _standaloneOpenPending = true;
        _viewModel.SetCityDocumentNavigationPending(true);
        var focusBeforeOpen = GetFocusedControl();
        SetStandaloneOpenButtonsEnabled(false);
        CancellationTokenSource? openCancellation = null;
        var switchedToDocument = false;
        CityBindingKey? attemptedKey = null;
        ObservationCutIdentity expectedCut = default;

        try
        {
            if (!await _viewModel.Live.EnsurePausedForNavigationAsync())
            {
                if (!_windowClosed)
                {
                    await ShowNoticeAsync("Live Lab is not paused", "Wait for the current Lab operation to settle before linking or opening a City document.");
                }

                return;
            }

            var expectedObservation = _viewModel.Live.CurrentObservation;
            if (_windowClosed || expectedObservation is null ||
                !_viewModel.TryGetSelectedLiveCityContext(out var expectedContext))
            {
                if (!_windowClosed)
                {
                    await ShowNoticeAsync("No live City selected", "Select a City from the current paused live observation before linking a City document.");
                }

                return;
            }

            attemptedKey = expectedContext.Key;
            expectedCut = ObservationCutIdentity.From(expectedObservation);
            CityLiveContext? GetContextForExpectedCut() =>
                expectedCut.Matches(_viewModel.Live.CurrentObservation)
                    ? GetCurrentSelectedCityContext()
                    : null;

            openCancellation = new CancellationTokenSource();
            _standaloneOpenCancellation = openCancellation;
            var service = new CitySessionBindingService(_cityDocumentReader, _viewModel.CityBindingStore);
            CityBindingOperationResult result;
            if (writeMode is null)
            {
                result = await service.OpenLinkedFileAsync(expectedContext.Key, GetContextForExpectedCut,
                    openCancellation.Token);
            }
            else
            {
                var pick = await _cityDocumentPathPicker(writeMode == CityBindingWriteMode.Link
                    ? "Link a validated City document to this live City"
                    : "Choose a replacement City document for this live City");

                if (pick.WasCancelled || _windowClosed || openCancellation.IsCancellationRequested)
                {
                    return;
                }

                var path = pick.LocalPath;
                if (string.IsNullOrWhiteSpace(path) || !CityDocumentReader.SupportsPath(path))
                {
                    await ShowNoticeAsync("City document unavailable", "Choose one local file with the .city.json suffix.");
                    return;
                }

                result = await service.LinkFileAsync(expectedContext.Key, path, writeMode.Value,
                    GetContextForExpectedCut, openCancellation.Token);
            }

            if (openCancellation.IsCancellationRequested || _windowClosed)
            {
                return;
            }

            _viewModel.ClearCityDocumentBindingStale(expectedContext.Key);
            _viewModel.RefreshCityBindingActions();
            ShowCitySnapshot(result.Snapshot, focusBeforeOpen, result.Association);
            switchedToDocument = true;
        }
        catch (OperationCanceledException) when (openCancellation?.IsCancellationRequested == true)
        {
            // Closing the window cancels a staged read and discards its result.
        }
        catch (CityViewerOpenException exception)
        {
            if (writeMode is null && attemptedKey is { } staleKey)
            {
                _viewModel.MarkCityDocumentBindingStale(staleKey);
            }

            if (!_windowClosed)
            {
                var location = string.IsNullOrWhiteSpace(exception.JsonPointer)
                    ? exception.Code
                    : $"{exception.Code} · {exception.JsonPointer}";
                await ShowNoticeAsync("City document rejected", $"{location}\n{exception.Message}");
            }
        }
        catch (CitySessionBindingException exception)
        {
            if (writeMode is null && exception.Code == "city.binding.document-changed" && attemptedKey is { } staleKey)
            {
                _viewModel.MarkCityDocumentBindingStale(staleKey);
            }

            if (!_windowClosed)
            {
                await ShowNoticeAsync("City document association unavailable", $"{exception.Code}\n{exception.Message}");
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
                                          or InvalidOperationException or ArgumentException)
        {
            if (!_windowClosed)
            {
                await ShowNoticeAsync("City document unavailable", "The selected City file could not be read or associated. Verify access and choose a stable local file.");
            }
        }
        catch (Exception)
        {
            if (!_windowClosed)
            {
                await ShowNoticeAsync("City document unavailable", "The selected City document could not be opened or prepared for display.");
            }
        }
        finally
        {
            if (ReferenceEquals(_standaloneOpenCancellation, openCancellation))
            {
                _standaloneOpenCancellation = null;
            }

            openCancellation?.Dispose();
            _standaloneOpenPending = false;
            _viewModel.SetCityDocumentNavigationPending(false);
            _viewModel.RefreshCityBindingActions();
            if (!_windowClosed)
            {
                SetStandaloneOpenButtonsEnabled(true);
                if (!switchedToDocument)
                {
                    focusBeforeOpen?.Focus();
                }
            }
        }
    }

    private CityLiveContext? GetCurrentSelectedCityContext() =>
        _viewModel.TryGetSelectedLiveCityContext(out var context) ? context : null;

    private async Task<CityDocumentPickerResult> PickCityDocumentPathAsync(string title)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("City project")
                {
                    Patterns = ["*.city.json"]
                }
            ]
        });

        return files.Count == 0
            ? CityDocumentPickerResult.Cancelled
            : CityDocumentPickerResult.Selected(files[0].TryGetLocalPath());
    }

    private async Task OpenDungeonDocumentAsync()
    {
        if (_standaloneOpenPending || _windowClosed)
        {
            return;
        }

        _standaloneOpenPending = true;
        var focusBeforeOpen = GetFocusedControl();
        SetStandaloneOpenButtonsEnabled(false);
        CancellationTokenSource? openCancellation = null;
        var switchedToDocument = false;

        try
        {
            if (!await _viewModel.Live.EnsurePausedForNavigationAsync())
            {
                if (!_windowClosed)
                {
                    await ShowNoticeAsync("Live Lab is not paused", "Wait for the current Lab operation to settle before opening a document.");
                }

                return;
            }

            if (_windowClosed)
            {
                return;
            }

            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Open a validated Dungeon Studio project",
                AllowMultiple = false,
                FileTypeFilter =
                [
                    new FilePickerFileType("Dungeon Studio project")
                    {
                        Patterns = ["*.dungeon.json"]
                    }
                ]
            });

            if (files.Count == 0 || _windowClosed)
            {
                return;
            }

            var path = files[0].TryGetLocalPath();
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            openCancellation = new CancellationTokenSource();
            _standaloneOpenCancellation = openCancellation;
            var stagedSnapshot = await _dungeonDocumentReader.ReadFileAsync(path, openCancellation.Token);
            if (openCancellation.IsCancellationRequested || _windowClosed)
            {
                return;
            }

            ShowDungeonSnapshot(stagedSnapshot, focusBeforeOpen);
            switchedToDocument = true;
        }
        catch (OperationCanceledException) when (openCancellation?.IsCancellationRequested == true)
        {
            // Closing the window cancels the staged read and discards its result.
        }
        catch (DungeonViewerOpenException exception)
        {
            if (!_windowClosed)
            {
                var location = string.IsNullOrWhiteSpace(exception.DiagnosticPath)
                    ? exception.Code
                    : $"{exception.Code} · {exception.DiagnosticPath}";
                await ShowNoticeAsync("Dungeon document rejected", $"{location}\n{exception.Message}");
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
                                          or InvalidOperationException or ArgumentException)
        {
            if (!_windowClosed)
            {
                await ShowNoticeAsync("Dungeon document unavailable", "The selected file could not be opened. Verify access and choose a stable local copy.");
            }
        }
        catch (Exception)
        {
            if (!_windowClosed)
            {
                await ShowNoticeAsync("Dungeon document unavailable", "The selected document could not be opened or rendered.");
            }
        }
        finally
        {
            if (ReferenceEquals(_standaloneOpenCancellation, openCancellation))
            {
                _standaloneOpenCancellation = null;
            }

            openCancellation?.Dispose();
            _standaloneOpenPending = false;
            if (!_windowClosed)
            {
                SetStandaloneOpenButtonsEnabled(true);
                if (!switchedToDocument)
                {
                    focusBeforeOpen?.Focus();
                }
            }
        }
    }

    private async Task OpenCityDocumentAsync()
    {
        if (_standaloneOpenPending || _windowClosed)
        {
            return;
        }

        _standaloneOpenPending = true;
        var focusBeforeOpen = GetFocusedControl();
        SetStandaloneOpenButtonsEnabled(false);
        CancellationTokenSource? openCancellation = null;
        var switchedToDocument = false;

        try
        {
            if (!await _viewModel.Live.EnsurePausedForNavigationAsync())
            {
                if (!_windowClosed)
                {
                    await ShowNoticeAsync("Live Lab is not paused", "Wait for the current Lab operation to settle before opening a document.");
                }

                return;
            }

            if (_windowClosed)
            {
                return;
            }

            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Open a standalone City document",
                AllowMultiple = false,
                FileTypeFilter =
                [
                    new FilePickerFileType("City project")
                    {
                        Patterns = ["*.city.json"]
                    }
                ]
            });

            if (files.Count == 0 || _windowClosed)
            {
                return;
            }

            var path = files[0].TryGetLocalPath();
            if (string.IsNullOrWhiteSpace(path) || !CityDocumentReader.SupportsPath(path))
            {
                await ShowNoticeAsync("City document unavailable", "Choose one local file with the .city.json suffix.");
                return;
            }

            openCancellation = new CancellationTokenSource();
            _standaloneOpenCancellation = openCancellation;
            var stagedSnapshot = await _cityDocumentReader.ReadFileAsync(path, openCancellation.Token);
            if (openCancellation.IsCancellationRequested || _windowClosed)
            {
                return;
            }

            ShowCitySnapshot(stagedSnapshot, focusBeforeOpen);
            switchedToDocument = true;
        }
        catch (OperationCanceledException) when (openCancellation?.IsCancellationRequested == true)
        {
            // Closing the window cancels the staged read and discards its result.
        }
        catch (CityViewerOpenException exception)
        {
            if (!_windowClosed)
            {
                var location = string.IsNullOrWhiteSpace(exception.JsonPointer)
                    ? exception.Code
                    : $"{exception.Code} · {exception.JsonPointer}";
                await ShowNoticeAsync("City document rejected", $"{location}\n{exception.Message}");
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
                                          or InvalidOperationException or ArgumentException)
        {
            if (!_windowClosed)
            {
                await ShowNoticeAsync("City document unavailable", "The selected City file could not be read. Verify access and choose a stable local file.");
            }
        }
        catch (Exception)
        {
            if (!_windowClosed)
            {
                await ShowNoticeAsync("City document unavailable", "The selected City document could not be opened or prepared for display.");
            }
        }
        finally
        {
            if (ReferenceEquals(_standaloneOpenCancellation, openCancellation))
            {
                _standaloneOpenCancellation = null;
            }

            openCancellation?.Dispose();
            _standaloneOpenPending = false;
            if (!_windowClosed)
            {
                SetStandaloneOpenButtonsEnabled(true);
                if (!switchedToDocument)
                {
                    focusBeforeOpen?.Focus();
                }
            }
        }
    }

    private void OnDungeonListSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (DungeonSelectionList.SelectedItem is DungeonSelectionItem item)
        {
            _dungeonPaneViewModel.SelectedItem = item;
            DungeonCanvas.SetSelection(item.Key);
        }
        else
        {
            _dungeonPaneViewModel.SelectedItem = null;
            DungeonCanvas.SetSelection(null);
        }
    }

    private void OnDungeonCanvasSelectionChanged(DungeonElementKey? key)
    {
        _dungeonPaneViewModel.SelectElement(key);
        DungeonSelectionList.SelectedItem = _dungeonPaneViewModel.SelectedItem;
    }

    private void OnCityListSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (CitySelectionList.SelectedItem is CitySelectionItem item)
        {
            _cityPaneViewModel.SelectedItem = item;
            CityCanvas.SetSelection(item.Key);
        }
        else
        {
            _cityPaneViewModel.SelectedItem = null;
            CityCanvas.SetSelection(null);
        }
    }

    private void OnCityCanvasSelectionChanged(CityElementKey? key)
    {
        _cityPaneViewModel.SelectElement(key);
        CitySelectionList.SelectedItem = _cityPaneViewModel.SelectedItem;
    }

    private void OnReturnToWorldClick(object? sender, RoutedEventArgs e)
        => ReturnToWorld();

    private async void OnLiveStartClick(object? sender, RoutedEventArgs e) =>
        await _viewModel.Live.StartAsync(_viewModel.LiveObservationProfileChoice.Profile);

    private async void OnLiveStepClick(object? sender, RoutedEventArgs e)
    {
        if (_standaloneOpenPending)
        {
            return;
        }

        await _viewModel.Live.StepAsync();
    }

    private async void OnLivePauseClick(object? sender, RoutedEventArgs e) =>
        await _viewModel.Live.PauseAsync();

    private void OnLiveResumeClick(object? sender, RoutedEventArgs e)
    {
        if (!_standaloneOpenPending)
        {
            _viewModel.Live.Resume();
        }
    }

    private async void OnLiveStopClick(object? sender, RoutedEventArgs e)
    {
        if (await _confirm("Stop live Lab run?", "The owned Lab process will receive a stop request. The last validated observation remains available in Atlas."))
        {
            await _viewModel.Live.StopAsync();
        }
    }

    private async void OnWindowClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_allowWindowClose || !_viewModel.Live.IsSessionActive)
        {
            return;
        }

        e.Cancel = true;
        if (_closeWorkflowPending)
        {
            return;
        }

        _closeWorkflowPending = true;
        try
        {
            if (!await _viewModel.Live.EnsurePausedForNavigationAsync())
            {
                await ShowNoticeAsync("Live Lab is still settling", "The live operation did not reach a safe paused state. Atlas remains open.");
                return;
            }

            if (!await _confirm("Stop live Lab and close Atlas?", "Atlas will wait for the owned Lab process to acknowledge stop and exit. Cancel leaves the run paused."))
            {
                return;
            }

            if (!await _viewModel.Live.StopAsync())
            {
                await ShowNoticeAsync("Lab stop was not confirmed", "The live run faulted. Atlas remains open with its last validated observation marked stale.");
                return;
            }

            _allowWindowClose = true;
            Close();
        }
        finally
        {
            _closeWorkflowPending = false;
        }
    }

    internal void ShowDungeonSnapshot(DungeonViewerSnapshot snapshot, Control? focusBeforeOpen = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (!IsStandalonePaneVisible)
        {
            _worldFocusBeforeStandalone = focusBeforeOpen ?? GetFocusedControl();
        }

        _dungeonPaneViewModel.SetSnapshot(snapshot);
        DungeonCanvas.SetSnapshot(snapshot);
        DungeonSelectionList.SelectedItem = null;
        MapView.SuppressAutoFit = true;
        WorldContent.IsEnabled = false;
        CityPane.IsVisible = false;
        DungeonPane.IsVisible = true;
        DungeonSelectionList.Focus();
    }

    internal void ShowCitySnapshot(
        CityViewerSnapshot snapshot,
        Control? focusBeforeOpen = null,
        CityDocumentAssociation? association = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (!IsStandalonePaneVisible)
        {
            var focusTarget = focusBeforeOpen ?? GetFocusedControl();
            if (ReferenceEquals(focusTarget, LinkSelectedCityButton) && !_viewModel.CanLinkSelectedCityDocument)
            {
                focusTarget = _viewModel.CanOpenLinkedCityDocument ? OpenLinkedCityButton : EntityList;
            }

            _worldFocusBeforeStandalone = focusTarget ?? EntityList;
        }

        _cityPaneViewModel.SetSnapshot(snapshot, association);
        CityCanvas.SetSnapshot(snapshot);
        CitySelectionList.SelectedItem = null;
        MapView.SuppressAutoFit = true;
        WorldContent.IsEnabled = false;
        DungeonPane.IsVisible = false;
        CityPane.IsVisible = true;
        CitySelectionList.Focus();
    }

    internal void ReturnToWorld()
    {
        DungeonPane.IsVisible = false;
        CityPane.IsVisible = false;
        WorldContent.IsEnabled = true;
        MapView.SuppressAutoFit = false;
        _worldFocusBeforeStandalone?.Focus();
        _worldFocusBeforeStandalone = null;
    }

    private void OnDungeonFitClick(object? sender, RoutedEventArgs e) => DungeonCanvas.FitToView();

    private void OnCityFitClick(object? sender, RoutedEventArgs e) => CityCanvas.FitToView();

    private void OnDungeonZoomInClick(object? sender, RoutedEventArgs e) => DungeonCanvas.ZoomFromCenter(1.12d);

    private void OnDungeonZoomOutClick(object? sender, RoutedEventArgs e) => DungeonCanvas.ZoomFromCenter(1d / 1.12d);

    private void OnCityZoomInClick(object? sender, RoutedEventArgs e) => CityCanvas.ZoomFromCenter(1.12d);

    private void OnCityZoomOutClick(object? sender, RoutedEventArgs e) => CityCanvas.ZoomFromCenter(1d / 1.12d);

    private void SetStandaloneOpenButtonsEnabled(bool enabled)
    {
        OpenCityButton.IsEnabled = enabled;
        OpenDungeonButton.IsEnabled = enabled;
        OpenAnotherDungeonButton.IsEnabled = enabled;
        OpenCityFromDungeonButton.IsEnabled = enabled;
        OpenAnotherCityButton.IsEnabled = enabled;
        OpenDungeonFromCityButton.IsEnabled = enabled;
        ReturnToWorldButton.IsEnabled = enabled && DungeonPane.IsVisible;
        ReturnToWorldFromCityButton.IsEnabled = enabled && CityPane.IsVisible;
    }

    private bool IsStandalonePaneVisible => DungeonPane.IsVisible || CityPane.IsVisible;

    private Control? GetFocusedControl() => TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Control;

    private void OnFitClick(object? sender, RoutedEventArgs e) => MapView.FitToView();

    private void ApplyUiScale()
    {
        AtlasTypography.Apply(_viewModel.UiScalePercent);
        RootLayoutGrid.RowDefinitions[0].Height = new GridLength(AtlasTypography.HeaderHeight(_viewModel.UiScalePercent));
        RootLayoutGrid.InvalidateMeasure();
    }

    private void OnZoomInClick(object? sender, RoutedEventArgs e) => MapView.ZoomFromCenter(1.2d);

    private void OnZoomOutClick(object? sender, RoutedEventArgs e) => MapView.ZoomFromCenter(1d / 1.2d);

    private async void OnAboutClick(object? sender, RoutedEventArgs e)
    {
        var dialog = new AboutDialogWindow(
            "Standalone viewer for bundled Demo and recorded Core-format observations, validated Dungeon Studio and City documents, and an optional pinned local Lab child. Live Lab is a read-only observation session; Atlas does not expose save or simulation authority. Observation and City origins are reported, not authenticated. Dungeon and City documents are read-only in this viewer.",
            _viewModel.UiScalePercent);
        await dialog.ShowDialog(this);
    }

    private async Task ShowNoticeAsync(string title, string message)
    {
        if (_showNotice is not null)
        {
            await _showNotice(title, message);
            return;
        }

        var dialog = new AboutDialogWindow(message, _viewModel.UiScalePercent) { Title = title };
        await dialog.ShowDialog(this);
    }

    private Task<bool> ShowConfirmationAsync(string title, string message)
    {
        var dialog = new Window
        {
            Title = title,
            Width = 500,
            Height = 230,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new StackPanel
            {
                Margin = new Thickness(20),
                Spacing = 16,
                Children =
                {
                    new TextBlock { Text = message, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                    new StackPanel
                    {
                        Orientation = Avalonia.Layout.Orientation.Horizontal,
                        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
                        Spacing = 10,
                        Children =
                        {
                            new Button { Name = "CancelStopButton", Content = "Cancel", MinWidth = 96 },
                            new Button { Name = "ConfirmStopButton", Content = "Stop", MinWidth = 96 }
                        }
                    }
                }
            }
        };
        var buttons = ((StackPanel)dialog.Content).Children.OfType<StackPanel>().Single().Children.OfType<Button>().ToArray();
        buttons[0].Click += (_, _) => dialog.Close(false);
        buttons[1].Click += (_, _) => dialog.Close(true);
        return dialog.ShowDialog<bool>(this);
    }

    private void RefreshNavigationTabs()
    {
        WorldNav.IsChecked = _viewModel.NavigationKind == AtlasEntityKind.World;
        HexNav.IsChecked = _viewModel.NavigationKind == AtlasEntityKind.Hex;
        LocationNav.IsChecked = _viewModel.NavigationKind == AtlasEntityKind.Location;
        CityNav.IsChecked = _viewModel.NavigationKind == AtlasEntityKind.City;
    }

    private readonly record struct ObservationCutIdentity(
        string WorldId,
        string RunId,
        string RawDigest,
        long AbsoluteDay,
        long CompletedSequence,
        long ObservationIndex)
    {
        public static ObservationCutIdentity From(ObservationDocument observation) => new(
            observation.WorldId,
            observation.RunId,
            observation.RawDigest,
            observation.Boundary.AbsoluteDay,
            observation.Boundary.CompletedSequence,
            observation.ObservationIndex);

        public bool Matches(ObservationDocument? observation) => observation is not null &&
            StringComparer.Ordinal.Equals(WorldId, observation.WorldId) &&
            StringComparer.Ordinal.Equals(RunId, observation.RunId) &&
            StringComparer.Ordinal.Equals(RawDigest, observation.RawDigest) &&
            AbsoluteDay == observation.Boundary.AbsoluteDay &&
            CompletedSequence == observation.Boundary.CompletedSequence &&
            ObservationIndex == observation.ObservationIndex;
    }
}
