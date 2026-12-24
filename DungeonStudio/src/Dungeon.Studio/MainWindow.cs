using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Dungeon.Core;
using Dungeon.ProjectFiles;
using System.Windows.Input;

namespace Dungeon.Studio;

internal sealed class MainWindow : Window
{
    private static readonly EditorMapToolOption[] ToolOptions =
    {
        new(EditorMapTool.Select, "Select", "↖", "Select any room. Escape returns to this tool."),
        new(EditorMapTool.CreateRoom, "Create room", "＋", "Drag empty map space to create a room. Click an existing room to select it."),
        new(EditorMapTool.MoveRoom, "Move room", "✥", "Drag a room to move it. Click another room to select it."),
        new(EditorMapTool.ResizeRoom, "Resize room", "↘", "Drag a selected rectangular room corner. Click another room to select it."),
        new(EditorMapTool.EditVertices, "Edit shape / doors", "◇", "Drag room shape vertices or a selected passage door handle. Click another room to select it."),
        new(EditorMapTool.ConnectRooms, "Connect rooms", "⟷", "Click two rooms in sequence to create a physical passage; each click selects its room."),
        new(EditorMapTool.EditCorridor, "Edit corridor path", "⌁", "Drag an orthogonal route handle to reshape the corridor path."),
        new(EditorMapTool.EditSpline, "Edit Spline", "∿", "Select anchors and drag spline anchors or tangent handles. Portal endpoints stay fixed.")
    };

    private bool _allowClose;
    private bool _closePromptRunning;
    private bool _syncingSelections;
    private bool _syncingProfileSelector;
    private bool _syncingPassageModeSelector;
    private bool _syncingToolButtons;
    private bool _updatingSplineInspector;
    private readonly Dictionary<EditorMapTool, ToggleButton> _toolButtons = new();
    private readonly Dictionary<EditorMapTool, Border> _toolButtonFrames = new();
    private readonly Dictionary<(DungeonDirectoryEntityKind Kind, string Id), Button> _directoryButtons = new();
    private ComboBoxItem[] _generationProfileItems = Array.Empty<ComboBoxItem>();
    private CheckBox? _gridCheckBox;
    private DungeonDocument? _directoryDocument;
    private RoomContentEditor? _roomContentEditor;
    internal RoomContentEditor? ContentEditor => _roomContentEditor;

    internal StudioViewModel ViewModel { get; }
    internal TextBox SeedBox { get; } = new() { Name = "SeedInput", Text = "42", Width = 135, VerticalContentAlignment = VerticalAlignment.Center, PlaceholderText = "Signed 64-bit seed" };
    internal TextBox LabelBox { get; } = new() { Name = "RoomLabelInput", PlaceholderText = "Room label", MinHeight = 76, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap };
    internal TextBox RoomRectangleXBox { get; } = new() { Name = "RoomRectangleXInput", Width = 80, PlaceholderText = "cm" };
    internal TextBox RoomRectangleYBox { get; } = new() { Name = "RoomRectangleYInput", Width = 80, PlaceholderText = "cm" };
    internal TextBox RoomRectangleWidthBox { get; } = new() { Name = "RoomRectangleWidthInput", Width = 80, PlaceholderText = "cm" };
    internal TextBox RoomRectangleHeightBox { get; } = new() { Name = "RoomRectangleHeightInput", Width = 80, PlaceholderText = "cm" };
    internal TextBox CorridorVerticesBox { get; } = new() { Name = "CorridorVerticesInput", MinHeight = 66, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap };
    internal TextBox PassageRoomADoorBox { get; } = new() { Name = "PassageRoomADoorInput", PlaceholderText = "x,y; x,y" };
    internal TextBox PassageRoomBDoorBox { get; } = new() { Name = "PassageRoomBDoorInput", PlaceholderText = "x,y; x,y" };
    internal TextBox PassageRouteBendsBox { get; } = new() { Name = "PassageRouteBendsInput", MinHeight = 58, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, PlaceholderText = "x,y; x,y (interior path bends)" };
    internal TextBox SplineAnchorXBox { get; } = new() { Name = "SplineAnchorXInput", Width = 80, PlaceholderText = "X cm" };
    internal TextBox SplineAnchorYBox { get; } = new() { Name = "SplineAnchorYInput", Width = 80, PlaceholderText = "Y cm" };
    internal TextBox SplineIncomingTangentXBox { get; } = new() { Name = "SplineIncomingTangentXInput", Width = 80, PlaceholderText = "X cm" };
    internal TextBox SplineIncomingTangentYBox { get; } = new() { Name = "SplineIncomingTangentYInput", Width = 80, PlaceholderText = "Y cm" };
    internal TextBox SplineOutgoingTangentXBox { get; } = new() { Name = "SplineOutgoingTangentXInput", Width = 80, PlaceholderText = "X cm" };
    internal TextBox SplineOutgoingTangentYBox { get; } = new() { Name = "SplineOutgoingTangentYInput", Width = 80, PlaceholderText = "Y cm" };
    internal TextBlock RoomInspectorText { get; } = new() { Name = "RoomInspectorText", TextWrapping = TextWrapping.Wrap };
    internal TextBlock StatusText { get; } = new() { Name = "StatusText", TextWrapping = TextWrapping.Wrap };
    internal TextBlock ProjectText { get; } = new() { Name = "ProjectText", TextWrapping = TextWrapping.Wrap };
    internal TextBlock PassageInspectorText { get; } = new() { Name = "PassageInspectorText", TextWrapping = TextWrapping.Wrap };
    internal TextBlock PassageRoomADoorLabel { get; } = new() { Name = "PassageRoomADoorLabel", TextWrapping = TextWrapping.Wrap };
    internal TextBlock PassageRoomBDoorLabel { get; } = new() { Name = "PassageRoomBDoorLabel", TextWrapping = TextWrapping.Wrap };
    internal SelectableTextBlock RoomIdentityText { get; } = new() { Name = "RoomIdentityText", TextWrapping = TextWrapping.Wrap, FontSize = 11 };
    internal SelectableTextBlock ConnectionIdentityText { get; } = new() { Name = "ConnectionIdentityText", TextWrapping = TextWrapping.Wrap, FontSize = 11 };
    internal SelectableTextBlock CorridorIdentityText { get; } = new() { Name = "CorridorIdentityText", TextWrapping = TextWrapping.Wrap, FontSize = 11 };
    internal SelectableTextBlock EndpointADoorIdentityText { get; } = new() { Name = "EndpointADoorIdentityText", TextWrapping = TextWrapping.Wrap, FontSize = 11 };
    internal SelectableTextBlock EndpointBDoorIdentityText { get; } = new() { Name = "EndpointBDoorIdentityText", TextWrapping = TextWrapping.Wrap, FontSize = 11 };
    internal TextBlock RoomPolygonGeometryHint { get; } = new()
    {
        Name = "RoomPolygonGeometryHint",
        Text = "Edit polygon vertices on the map with Edit shape / doors.",
        TextWrapping = TextWrapping.Wrap
    };
    internal TextBlock EmptyInspectorState { get; } = new() { Name = "EmptyInspectorState", Text = "Select a room or passage on the map to inspect it.", TextWrapping = TextWrapping.Wrap };
    internal TextBlock RoomConnectionsEmptyText { get; } = new() { Name = "RoomConnectionsEmptyText", Text = "No connected passages.", TextWrapping = TextWrapping.Wrap };
    internal TextBlock MapHintText { get; } = new() { Name = "MapHintText", TextWrapping = TextWrapping.Wrap };
    private RouteQueryPanel? _routePanel;
    internal RouteQueryPanel? RoutePanel => _routePanel;
    internal MapCanvas Canvas { get; } = new() { Name = "MapCanvas" };
    internal ComboBox GenerationProfileSelector { get; } = new() { Name = "GenerationProfileSelector", Width = 125 };
    internal ComboBox PassageModeSelector { get; } = new() { Name = "PassageGeometryModeSelector", Width = 220 };
    internal TextBlock GenerationProfileDescriptionText { get; } = new()
    {
        Name = "GenerationProfileDescriptionText", Width = 300, TextWrapping = TextWrapping.Wrap,
        VerticalAlignment = VerticalAlignment.Center
    };
    internal StackPanel ToolToolbar { get; private set; } = null!;
    internal IReadOnlyDictionary<EditorMapTool, ToggleButton> ToolButtons => _toolButtons;
    internal IReadOnlyDictionary<EditorMapTool, Border> ToolButtonFrames => _toolButtonFrames;
    internal IReadOnlyDictionary<(DungeonDirectoryEntityKind Kind, string Id), Button> DirectoryButtons => _directoryButtons;
    internal StackPanel RoomDirectoryItems { get; private set; } = null!;
    internal StackPanel PassageDirectoryItems { get; private set; } = null!;
    internal Border DirectoryPanel { get; private set; } = null!;
    internal ComboBox EntryReplacementSelect { get; } = new() { Name = "EntryReplacementRoomSelect",  };
    internal ComboBox ExitReplacementSelect { get; } = new() { Name = "ExitReplacementRoomSelect",  };
    internal StackPanel RoomInspectorSection { get; private set; } = null!;
    internal StackPanel PassageInspectorSection { get; private set; } = null!;
    internal StackPanel PassageOrthogonalRoutePanel { get; private set; } = null!;
    internal StackPanel SplinePointEditingPanel { get; private set; } = null!;
    internal StackPanel SplineAnchorListPanel { get; private set; } = null!;
    internal StackPanel SplineIncomingTangentPanel { get; private set; } = null!;
    internal StackPanel SplineOutgoingTangentPanel { get; private set; } = null!;
    internal StackPanel RoomRectangleEditorPanel { get; private set; } = null!;
    internal StackPanel RoomConnectionsPanel { get; private set; } = null!;
    internal Border InspectorPanel { get; private set; } = null!;
    internal ScrollViewer InspectorScrollViewer { get; private set; } = null!;
    internal StackPanel InspectorHeader { get; private set; } = null!;
    internal Border ProjectStatusGroup { get; private set; } = null!;
    internal Border RoomIdentityGroup { get; private set; } = null!;
    internal Border RoomGeometryGroup { get; private set; } = null!;
    internal Border RoomConnectionsGroup { get; private set; } = null!;
    internal Border RoomPropertiesGroup { get; private set; } = null!;
    internal Border RoomActionsGroup { get; private set; } = null!;
    internal Border ConnectionIdentityGroup { get; private set; } = null!;
    internal Border PassageEndpointsGroup { get; private set; } = null!;
    internal Border CorridorGeometryGroup { get; private set; } = null!;
    internal Border PassageValidationGroup { get; private set; } = null!;
    internal Border PassageActionsGroup { get; private set; } = null!;
    internal Border MapToolsGroup { get; private set; } = null!;
    internal Button GenerateButton { get; private set; } = null!;
    internal Button RegenerateButton { get; private set; } = null!;
    internal Button ApplyLabelButton { get; private set; } = null!;
    internal Button ApplyRoomRectangleButton { get; private set; } = null!;
    internal Button UseContentLabelButton { get; private set; } = null!;
    internal Button DeleteRoomButton { get; private set; } = null!;
    internal Button DeletePassageButton { get; private set; } = null!;
    internal MenuItem DeletePassageMenuItem { get; private set; } = null!;
    internal Button AddParallelPassageButton { get; private set; } = null!;
    internal Button ApplyPassageGeometryButton { get; private set; } = null!;
    internal Button PreviewPassageRouteButton { get; private set; } = null!;
    internal Button ApplyPassageRouteButton { get; private set; } = null!;
    internal Button EditPassagePortalButton { get; private set; } = null!;
    internal Button EditPassagePathButton { get; private set; } = null!;
    internal Button AddSplinePointButton { get; private set; } = null!;
    internal Button RemoveSplinePointButton { get; private set; } = null!;
    internal TextBlock SplineAnchorDetailsText { get; private set; } = null!;
    internal TextBlock SplineActionAvailabilityText { get; private set; } = null!;
    internal TextBlock AuthoringGeometryStatusText { get; private set; } = null!;
    internal TextBlock AuthoringGeometryDetailsText { get; private set; } = null!;
    internal Button ValidateGeometryButton { get; private set; } = null!;
    internal Button SetEntranceButton { get; private set; } = null!;
    internal Button SetExitButton { get; private set; } = null!;
    internal Button ClearRoomRoleButton { get; private set; } = null!;
    internal Menu MainMenu { get; private set; } = null!;
    internal MenuItem DeleteRoomMenuItem { get; private set; } = null!;
    internal MenuItem ShowGridMenuItem { get; private set; } = null!;
    internal Border StatusBanner { get; private set; } = null!;
    internal Button StatusDetailsButton { get; private set; } = null!;
    internal Border WelcomeHub { get; private set; } = null!;
    internal Button NewGeneratedButton { get; private set; } = null!;
    internal Button NewBlankButton { get; private set; } = null!;
    internal Button OpenExistingButton { get; private set; } = null!;
    internal StackPanel RecentProjectsPanel { get; private set; } = null!;
    internal MenuItem RecentFilesMenuItem { get; private set; } = null!;
    private Control _editorSurface = null!;

    public MainWindow(string[] args, StudioViewModel? viewModel = null)
    {
        Width = 1440;
        Height = 900;
        MinWidth = 960;
        MinHeight = 620;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = UiTheme.Brush(UiTheme.WindowBackground);

        ViewModel = viewModel ?? CreateProductionViewModel(this);
        Title = ViewModel.WindowTitle;
        DataContext = ViewModel;
        PassageModeSelector.Items.Add("Spline");
        PassageModeSelector.Items.Add("Straight");
        PassageModeSelector.Items.Add("Orthogonal");
        PassageModeSelector.SelectionChanged += (_, _) =>
        {
            if (!_syncingPassageModeSelector && PassageModeSelector.SelectedItem is string mode)
            {
                ViewModel.SetSelectedPassageGeometryMode(mode);
                SyncPassageModeSelector();
            }
        };
        ToolTip.SetTip(PassageModeSelector,
            "Spline is directly editable. Straight joins the portals directly. Orthogonal preserves right-angle bends. Switching modes validates the physical corridor; leaving Spline replaces its controls, which Undo restores.");
        EntryReplacementSelect.SelectionChanged += (_, _) =>
        {
            if (!_syncingSelections) ViewModel.SelectedEntryReplacementRoomId = (EntryReplacementSelect.SelectedItem as SelectionOption)?.Id;
        };
        ExitReplacementSelect.SelectionChanged += (_, _) =>
        {
            if (!_syncingSelections) ViewModel.SelectedExitReplacementRoomId = (ExitReplacementSelect.SelectedItem as SelectionOption)?.Id;
        };
        SyncSelectionControls();
        StatusText.Foreground = UiTheme.Brush(ViewModel.StatusIsError ? UiTheme.ErrorText : UiTheme.SecondaryText);
        ViewModel.PropertyChanged += ViewModelPropertyChanged;
        ViewModel.SceneUpdated += ViewModelSceneUpdated;
        ViewModel.SelectionUpdated += ViewModelSelectionUpdated;
        Canvas.RoomSelected += ViewModel.HandleMapRoomClick;
        Canvas.PassageSelected += ViewModel.HandleMapPassageClick;
        Canvas.RoomCreateRequested += ViewModel.CreateRoomFromCanvas;
        Canvas.GeometryPreviewRequested += ViewModel.PreviewGeometryEditFromCanvas;
        Canvas.GeometryEditCommitted += ViewModel.CommitGeometryEditFromCanvas;
        Canvas.SplineAnchorInsertRequested += ViewModel.InsertSplineAnchorFromCanvas;
        Canvas.SplineAnchorDeleteRequested += ViewModel.DeleteSplineAnchorFromCanvas;
        Canvas.SplineAnchorSelectionChanged += UpdateSplineAnchorInspector;
        Canvas.GeometryPreviewChanged += () => UpdateSplineAnchorInspector(force: true);
        ViewModel.GeometryCommandPreviewChanged += Canvas.SetCommandPreview;
        Canvas.Tool = ViewModel.MapTool;

        Bind(SeedBox, TextBox.TextProperty, nameof(StudioViewModel.Seed), BindingMode.TwoWay, UpdateSourceTrigger.PropertyChanged);
        Bind(GenerationProfileSelector, ComboBox.IsEnabledProperty, nameof(StudioViewModel.CanGenerate));
        Bind(GenerationProfileDescriptionText, TextBlock.TextProperty, nameof(StudioViewModel.GenerationProfileDescription));
        Bind(LabelBox, TextBox.TextProperty, nameof(StudioViewModel.LabelText), BindingMode.TwoWay, UpdateSourceTrigger.PropertyChanged);
        Bind(LabelBox, TextBox.IsEnabledProperty, nameof(StudioViewModel.CanEditLabel));
        Bind(RoomRectangleXBox, TextBox.TextProperty, nameof(StudioViewModel.RoomRectangleX), BindingMode.TwoWay, UpdateSourceTrigger.PropertyChanged);
        Bind(RoomRectangleYBox, TextBox.TextProperty, nameof(StudioViewModel.RoomRectangleY), BindingMode.TwoWay, UpdateSourceTrigger.PropertyChanged);
        Bind(RoomRectangleWidthBox, TextBox.TextProperty, nameof(StudioViewModel.RoomRectangleWidth), BindingMode.TwoWay, UpdateSourceTrigger.PropertyChanged);
        Bind(RoomRectangleHeightBox, TextBox.TextProperty, nameof(StudioViewModel.RoomRectangleHeight), BindingMode.TwoWay, UpdateSourceTrigger.PropertyChanged);
        Bind(RoomRectangleXBox, TextBox.IsEnabledProperty, nameof(StudioViewModel.CanEditSelectedRoomRectangle));
        Bind(RoomRectangleYBox, TextBox.IsEnabledProperty, nameof(StudioViewModel.CanEditSelectedRoomRectangle));
        Bind(RoomRectangleWidthBox, TextBox.IsEnabledProperty, nameof(StudioViewModel.CanEditSelectedRoomRectangle));
        Bind(RoomRectangleHeightBox, TextBox.IsEnabledProperty, nameof(StudioViewModel.CanEditSelectedRoomRectangle));
        Bind(RoomInspectorText, TextBlock.TextProperty, nameof(StudioViewModel.RoomInspectorText));
        Bind(ProjectText, TextBlock.TextProperty, nameof(StudioViewModel.ProjectText));
        Bind(StatusText, TextBlock.TextProperty, nameof(StudioViewModel.StatusText));
        Bind(MapHintText, TextBlock.TextProperty, nameof(StudioViewModel.MapToolHint));
        Bind(PassageInspectorText, TextBlock.TextProperty, nameof(StudioViewModel.PassageInspectorText));
        Bind(PassageRoomADoorLabel, TextBlock.TextProperty, nameof(StudioViewModel.PassageRoomADoorLabel));
        Bind(PassageRoomBDoorLabel, TextBlock.TextProperty, nameof(StudioViewModel.PassageRoomBDoorLabel));
        Bind(CorridorVerticesBox, TextBox.TextProperty, nameof(StudioViewModel.PassageCorridorVertices), BindingMode.TwoWay, UpdateSourceTrigger.PropertyChanged);
        Bind(PassageRoomADoorBox, TextBox.TextProperty, nameof(StudioViewModel.PassageRoomADoor), BindingMode.TwoWay, UpdateSourceTrigger.PropertyChanged);
        Bind(PassageRoomBDoorBox, TextBox.TextProperty, nameof(StudioViewModel.PassageRoomBDoor), BindingMode.TwoWay, UpdateSourceTrigger.PropertyChanged);
        Bind(PassageRouteBendsBox, TextBox.TextProperty, nameof(StudioViewModel.PassageRouteBends), BindingMode.TwoWay, UpdateSourceTrigger.PropertyChanged);
        Bind(CorridorVerticesBox, TextBox.IsEnabledProperty, nameof(StudioViewModel.CanEditSelectedPassageGeometry));
        Bind(PassageRoomADoorBox, TextBox.IsEnabledProperty, nameof(StudioViewModel.CanEditSelectedPassageGeometry));
        Bind(PassageRoomBDoorBox, TextBox.IsEnabledProperty, nameof(StudioViewModel.CanEditSelectedPassageGeometry));
        Bind(PassageRouteBendsBox, TextBox.IsEnabledProperty, nameof(StudioViewModel.CanEditSelectedOrthogonalPath));

        Bind(EntryReplacementSelect, ComboBox.IsEnabledProperty, nameof(StudioViewModel.SelectedRoomIsEntrance));
        Bind(ExitReplacementSelect, ComboBox.IsEnabledProperty, nameof(StudioViewModel.SelectedRoomIsExit));

        _generationProfileItems = new[]
        {
            DungeonGenerationProfile.Comb,
            DungeonGenerationProfile.Branching,
            DungeonGenerationProfile.Looped,
            DungeonGenerationProfile.Crypt
        }.Select(profile =>
        {
            var item = new ComboBoxItem { Content = profile.ToString(), Tag = profile };
            ToolTip.SetTip(item, StudioViewModel.DescribeGenerationProfile(profile));
            return item;
        }).ToArray();
        GenerationProfileSelector.ItemsSource = _generationProfileItems;
        GenerationProfileSelector.SelectionChanged += (_, _) =>
        {
            if (_syncingProfileSelector || GenerationProfileSelector.SelectedItem is not ComboBoxItem { Tag: DungeonGenerationProfile profile }) return;
            ViewModel.GenerationProfile = profile;
        };
        SyncGenerationProfileSelector();

        GenerateButton = CommandButton("Generate", nameof(StudioViewModel.GenerateCommand));
        RegenerateButton = CommandButton("Regenerate", nameof(StudioViewModel.RegenerateCommand));
        ApplyLabelButton = CommandButton("Apply label", nameof(StudioViewModel.ApplyLabelCommand));
        UseContentLabelButton = CommandButton("Use content label", nameof(StudioViewModel.UseContentLabelCommand));
        ApplyRoomRectangleButton = CommandButton("Apply rectangle", nameof(StudioViewModel.ApplyRoomRectangleCommand));
        DeleteRoomButton = CommandButton("Delete room", nameof(StudioViewModel.DeleteSelectedRoomCommand));
        DeletePassageButton = CommandButton("Delete passage", nameof(StudioViewModel.DeleteSelectedPassageCommand));
        AddParallelPassageButton = CommandButton("Add parallel passage", nameof(StudioViewModel.AddParallelPassageCommand));
        ToolTip.SetTip(AddParallelPassageButton,
            "Create another physically separate passage between the selected passage's endpoint rooms.");
        ApplyPassageGeometryButton = CommandButton("Apply passage geometry", nameof(StudioViewModel.ApplyPassageGeometryCommand));
        PreviewPassageRouteButton = CommandButton("Preview path", nameof(StudioViewModel.PreviewPassageRouteCommand));
        ApplyPassageRouteButton = CommandButton("Apply path", nameof(StudioViewModel.ApplyPassageRouteCommand));
        EditPassagePortalButton = new Button { Name = "EditPassagePortalsButton", Content = "Edit portals on map", Padding = new Thickness(12, 7), MinWidth = 68 };
        EditPassagePathButton = new Button { Name = "EditPassagePathButton", Content = "Edit corridor path", Padding = new Thickness(12, 7), MinWidth = 68 };
        AddSplinePointButton = new Button { Name = "AddSplinePointButton", Content = "Add point after", Padding = new Thickness(12, 7), MinWidth = 132 };
        RemoveSplinePointButton = new Button { Name = "RemoveSplinePointButton", Content = "Remove point", Padding = new Thickness(12, 7), MinWidth = 132 };
        SplineAnchorDetailsText = new TextBlock
        {
            Name = "SplineAnchorDetailsText",
            TextWrapping = TextWrapping.Wrap,
            Foreground = UiTheme.Brush(UiTheme.SecondaryText)
        };
        SplineAnchorListPanel = new StackPanel { Name = "SplineAnchorListPanel", Spacing = 3 };
        SplineIncomingTangentPanel = new StackPanel { Name = "SplineIncomingTangentPanel", Spacing = 3 };
        SplineOutgoingTangentPanel = new StackPanel { Name = "SplineOutgoingTangentPanel", Spacing = 3 };
        SplineActionAvailabilityText = new TextBlock
        {
            Name = "SplineActionAvailabilityText", TextWrapping = TextWrapping.Wrap,
            Foreground = UiTheme.Brush(UiTheme.SecondaryText)
        };
        ConfigureSplineCoordinateBox(SplineAnchorXBox, incoming: false, outgoing: false, xAxis: true);
        ConfigureSplineCoordinateBox(SplineAnchorYBox, incoming: false, outgoing: false, xAxis: false);
        ConfigureSplineCoordinateBox(SplineIncomingTangentXBox, incoming: true, outgoing: false, xAxis: true);
        ConfigureSplineCoordinateBox(SplineIncomingTangentYBox, incoming: true, outgoing: false, xAxis: false);
        ConfigureSplineCoordinateBox(SplineOutgoingTangentXBox, incoming: false, outgoing: true, xAxis: true);
        ConfigureSplineCoordinateBox(SplineOutgoingTangentYBox, incoming: false, outgoing: true, xAxis: false);
        AuthoringGeometryStatusText = new TextBlock { Name = "AuthoringGeometryStatusText", TextWrapping = TextWrapping.Wrap };
        AuthoringGeometryDetailsText = new TextBlock
        {
            Name = "AuthoringGeometryDetailsText", TextWrapping = TextWrapping.Wrap,
            Foreground = UiTheme.Brush(UiTheme.SecondaryText)
        };
        ValidateGeometryButton = new Button { Name = "ValidateGeometryButton", Content = "Validate geometry", Padding = new Thickness(12, 7) };
        Bind(AuthoringGeometryStatusText, TextBlock.TextProperty, nameof(StudioViewModel.AuthoringGeometryStatus));
        Bind(AuthoringGeometryDetailsText, TextBlock.TextProperty, nameof(StudioViewModel.AuthoringGeometryDetails));
        Bind(ValidateGeometryButton, Control.IsVisibleProperty, nameof(StudioViewModel.CanPromoteAuthoringDraft));
        ValidateGeometryButton.Click += (_, _) => ViewModel.ValidateAndPromoteAuthoringDraft();
        Bind(EditPassagePortalButton, Button.IsEnabledProperty, nameof(StudioViewModel.CanEditSelectedPassage));
        Bind(EditPassagePathButton, Button.IsEnabledProperty, nameof(StudioViewModel.CanEditSelectedCorridorPath));
        Bind(EditPassagePathButton, Control.IsVisibleProperty, nameof(StudioViewModel.CanEditSelectedPassageGeometry));
        ToolTip.SetTip(EditPassagePortalButton, "Activate Edit shape / doors so this passage's portal handles can be moved on the map.");
        ToolTip.SetTip(EditPassagePathButton, "Activate Edit corridor path to drag an orthogonal route handle. Spline passages use the contextual Edit Spline tool.");
        ToolTip.SetTip(AddSplinePointButton, "Split the selected anchor's outgoing curve segment and select the new anchor. The midpoint is preferred; a nearby deterministic split is used when needed to preserve the curve on the half-centimeter grid.");
        ToolTip.SetTip(RemoveSplinePointButton, "Remove the selected intermediate anchor and locally refit its neighboring spans. Shape deviation and physical invalidity do not block removal. Portal endpoints cannot be removed.");
        EditPassagePortalButton.Click += (_, _) => ViewModel.MapTool = EditorMapTool.EditVertices;
        EditPassagePathButton.Click += (_, _) => ViewModel.MapTool = EditorMapTool.EditCorridor;
        AddSplinePointButton.Click += (_, _) => Canvas.InsertPointAfterSelectedSplineAnchor();
        RemoveSplinePointButton.Click += (_, _) => Canvas.RemoveSelectedSplineAnchor();
        SetEntranceButton = CommandButton("Set as entrance", nameof(StudioViewModel.SetRoomEntranceCommand));
        SetExitButton = CommandButton("Set as exit", nameof(StudioViewModel.SetRoomExitCommand));
        ClearRoomRoleButton = CommandButton("Clear access role", nameof(StudioViewModel.ClearRoomRoleCommand));
        var fitButton = new Button { Name = "FitMapButton", Content = "Fit map", Padding = new Thickness(12, 7), MinWidth = 68 };
        fitButton.Click += (_, _) => Canvas.FitToBounds();

        MainMenu = BuildMenu();
        var toolRail = BuildToolRail();

        var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        toolbar.Children.Add(new TextBlock { Text = "Layout", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) });
        toolbar.Children.Add(GenerationProfileSelector);
        ToolTip.SetTip(GenerationProfileSelector, ViewModel.GenerationProfileDescription);
        toolbar.Children.Add(GenerationProfileDescriptionText);
        toolbar.Children.Add(new TextBlock { Text = "Seed", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) });
        toolbar.Children.Add(SeedBox);
        toolbar.Children.Add(GenerateButton);
        toolbar.Children.Add(RegenerateButton);
        toolbar.Children.Add(fitButton);
        _gridCheckBox = new CheckBox { Content = "Grid", IsChecked = Canvas.GridVisible, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        _gridCheckBox.Click += (_, _) => SetGridVisible(_gridCheckBox.IsChecked == true);
        toolbar.Children.Add(_gridCheckBox);

        var toolbarBorder = new Border
        {
            Background = UiTheme.Brush(UiTheme.ToolbarBackground),
            BorderBrush = UiTheme.Brush(UiTheme.InputBorder),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(12, 9),
            Child = toolbar
        };
        var header = new StackPanel();
        header.Children.Add(MainMenu);
        header.Children.Add(toolbarBorder);
        StatusDetailsButton = new Button
        {
            Name = "StatusDetailsButton",
            Content = "Details…",
            Padding = new Thickness(10, 4),
            MinHeight = 28,
            IsVisible = ViewModel.HasTechnicalDetails,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 0, 0)
        };
        StatusDetailsButton.Click += async (_, _) => await ShowTechnicalDetailsAsync();
        var statusContent = new DockPanel();
        DockPanel.SetDock(StatusDetailsButton, Dock.Right);
        statusContent.Children.Add(StatusDetailsButton);
        statusContent.Children.Add(StatusText);
        StatusBanner = new Border
        {
            Name = "StatusBanner",
            BorderThickness = new Thickness(0, 1),
            BorderBrush = UiTheme.Brush(UiTheme.InputBorder),
            Padding = new Thickness(12, 6),
            Child = statusContent
        };
        UpdateStatusBanner();
        var root = new DockPanel();
        DockPanel.SetDock(header, Dock.Top);
        DockPanel.SetDock(StatusBanner, Dock.Bottom);
        root.Children.Add(header);
        var inspector = BuildInspector();
        DockPanel.SetDock(inspector, Dock.Right);
        var editor = new DockPanel();
        editor.Children.Add(inspector);
        DockPanel.SetDock(toolRail, Dock.Left);
        editor.Children.Add(toolRail);
        var directory = BuildDirectory();
        DockPanel.SetDock(directory, Dock.Left);
        editor.Children.Add(directory);
        _routePanel = new RouteQueryPanel(ViewModel, Canvas);
        DockPanel.SetDock(_routePanel, Dock.Top);
        editor.Children.Add(_routePanel);
        editor.Children.Add(Canvas);
        _editorSurface = editor;
        _editorSurface.IsVisible = ViewModel.HasDocument;
        WelcomeHub = BuildWelcomeHub();
        var workspace = new Grid();
        workspace.Children.Add(_editorSurface);
        workspace.Children.Add(WelcomeHub);
        root.Children.Add(StatusBanner);
        root.Children.Add(workspace);
        Content = root;

        ViewModelSceneUpdated(ViewModel.Scene, ViewModel.SelectedRoomId, ViewModel.SelectedPassageId, fit: false);
        SyncContextualInspector();
        Closing += OnClosing;
        var openPath = FindOpenPath(args);
        if (openPath != null)
            Opened += async (_, _) => await ViewModel.OpenPathAsync(openPath);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Delete
            && (IsWithinDirectory(e.Source as Control)
                || IsWithinDirectory(FocusManager?.GetFocusedElement() as Control)))
        {
            e.Handled = true;
            return;
        }
        var control = e.KeyModifiers.HasFlag(KeyModifiers.Control);
        var shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        if (e.Handled || ((IsTextEntry(e.Source) || IsTextEntry(FocusManager?.GetFocusedElement()))
            && !(control && e.Key == Key.S))) return;
        if (e.Key == Key.Escape && ViewModel.MapTool != EditorMapTool.Select)
        {
            Canvas.CancelCurrentGesture();
            ViewModel.MapTool = EditorMapTool.Select;
            e.Handled = true;
        }
        else if (control && e.Key == Key.Z)
        {
            if (shift) ViewModel.Redo(); else ViewModel.Undo();
            e.Handled = true;
        }
        else if (control && e.Key == Key.Y) { ViewModel.Redo(); e.Handled = true; }
        else if (control && e.Key == Key.S)
        {
            var command = shift ? ViewModel.SaveAsCommand : ViewModel.SaveCommand;
            if (command.CanExecute(null)) command.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Delete && ViewModel.DeleteSelectedPassageCommand.CanExecute(null))
        {
            ViewModel.DeleteSelectedPassageCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Delete && ViewModel.DeleteSelectedRoomCommand.CanExecute(null))
        {
            ViewModel.DeleteSelectedRoomCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.F) { Canvas.FitToBounds(); e.Handled = true; }
    }

    private async Task ExportMapPngAsync()
    {
        var doc = ViewModel.Document;
        if (doc == null || doc.Floors.Count != 1) { ViewModel.ReportExportStatus("Open a single-floor map first.", true); return; }
        try
        {
            var selected = await StorageProvider.SaveFilePickerAsync(new Avalonia.Platform.Storage.FilePickerSaveOptions
            {
                Title = "Export map as PNG",
                SuggestedFileName = "dungeon-map.png",
                DefaultExtension = "png",
                FileTypeChoices = new[] { new Avalonia.Platform.Storage.FilePickerFileType("PNG image") { Patterns = new[] { "*.png" } } }
            });
            if (selected == null) { ViewModel.ReportExportStatus("PNG export canceled.", false); return; }
            if (!selected.Path.IsFile) throw new IOException("Choose a local PNG destination.");
            if (!ReferenceEquals(doc, ViewModel.Document)) throw new IOException("The document changed during export.");
            using var image = Canvas.RenderMapPng(doc.Floors[0].Label, doc.DocumentState.ToString(), RenderScaling);
            PngPublication.WriteNew(selected.Path.LocalPath, stream => image.Save(stream, new Avalonia.Media.Imaging.PngBitmapEncoderOptions()));
            ViewModel.ReportExportStatus("Map PNG exported.", false);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or NotSupportedException or UnauthorizedAccessException)
        {
            var cleanup = ex.Data["TemporaryCleanupError"] as string;
            ViewModel.ReportExportStatus("PNG export failed: " + ex.Message + (cleanup == null ? "" : " · " + cleanup), true);
        }
    }
    private Menu BuildMenu()
    {
        var menu = new Menu { Name = "MainMenu" };
        var file = new MenuItem { Header = "File" };
        file.Items.Add(MenuCommand("Open...", ViewModel.OpenCommand));
        RecentFilesMenuItem = new MenuItem { Header = "Recent Files", Name = "RecentFilesMenuItem" };
        file.Items.Add(RecentFilesMenuItem);
        RefreshRecentFilesMenu();
        file.Items.Add(MenuCommand("Save     Ctrl+S", ViewModel.SaveCommand));
        file.Items.Add(MenuCommand("Save As...     Ctrl+Shift+S", ViewModel.SaveAsCommand));
        var exportPng = new MenuItem { Header = "Export map as PNG..." };
        exportPng.Click += async (_, _) => await ExportMapPngAsync();
        file.Items.Add(exportPng);
        file.Items.Add(MenuCommand("Close project", ViewModel.CloseDocumentCommand));
        file.Items.Add(new Separator());
        file.Items.Add(MenuCommand("Generate from seed", ViewModel.GenerateCommand));
        file.Items.Add(MenuCommand("Regenerate", ViewModel.RegenerateCommand));

        var edit = new MenuItem { Header = "Edit" };
        edit.Items.Add(MenuCommand("Undo     Ctrl+Z", ViewModel.UndoCommand));
        edit.Items.Add(MenuCommand("Redo     Ctrl+Shift+Z", ViewModel.RedoCommand));
        edit.Items.Add(new Separator());
        DeleteRoomMenuItem = MenuCommand("Delete selected room     Delete", ViewModel.DeleteSelectedRoomCommand);
        DeleteRoomMenuItem.Name = "DeleteSelectedRoomMenuItem";
        edit.Items.Add(DeleteRoomMenuItem);
        DeletePassageMenuItem = MenuCommand("Delete selected passage", ViewModel.DeleteSelectedPassageCommand);
        DeletePassageMenuItem.Name = "DeleteSelectedPassageMenuItem";
        edit.Items.Add(DeletePassageMenuItem);

        var view = new MenuItem { Header = "View" };
        var fit = new MenuItem { Header = "Fit map     F" };
        fit.Click += (_, _) => Canvas.FitToBounds();
        view.Items.Add(fit);

        var settings = new MenuItem { Header = "Settings" };
        ShowGridMenuItem = new MenuItem
        {
            Name = "ShowGridMenuItem",
            Header = "Show grid",
            ToggleType = MenuItemToggleType.CheckBox,
            IsChecked = Canvas.GridVisible,
            StaysOpenOnClick = true
        };
        ShowGridMenuItem.Click += (_, _) => SetGridVisible(ShowGridMenuItem.IsChecked);
        settings.Items.Add(ShowGridMenuItem);

        var about = new MenuItem { Header = "About Dungeon Studio" };
        about.Click += async (_, _) => await ShowAboutAsync();
        menu.Items.Add(file);
        menu.Items.Add(edit);
        menu.Items.Add(view);
        menu.Items.Add(settings);
        menu.Items.Add(about);
        return menu;
    }

    private Border BuildWelcomeHub()
    {
        NewGeneratedButton = CommandButton("New Generated Dungeon", nameof(StudioViewModel.GenerateCommand));
        NewGeneratedButton.Name = "NewGeneratedDungeonButton";
        NewBlankButton = CommandButton("New Blank Dungeon", nameof(StudioViewModel.NewBlankCommand));
        NewBlankButton.Name = "NewBlankDungeonButton";
        OpenExistingButton = CommandButton("Open Existing Project…", nameof(StudioViewModel.OpenCommand));
        OpenExistingButton.Name = "OpenExistingProjectButton";

        var recentHeading = SectionHeading("RECENT PROJECTS");
        RecentProjectsPanel = new StackPanel { Spacing = 6 };
        var content = new StackPanel
        {
            Width = 540,
            Spacing = 12,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        content.Children.Add(new TextBlock
        {
            Text = "Dungeon Studio",
            FontSize = 30,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.Brush(UiTheme.SectionHeading),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 6)
        });
        content.Children.Add(new TextBlock
        {
            Text = "Start a generated map, build a dungeon from scratch, or continue a recent project.",
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            Foreground = UiTheme.Brush(UiTheme.SecondaryText),
            Margin = new Thickness(12, 0, 12, 8)
        });
        content.Children.Add(NewGeneratedButton);
        content.Children.Add(NewBlankButton);
        content.Children.Add(OpenExistingButton);
        content.Children.Add(recentHeading);
        content.Children.Add(RecentProjectsPanel);
        RefreshRecentProjects();

        return new Border
        {
            Name = "WelcomeHub",
            Background = UiTheme.Brush(UiTheme.WindowBackground),
            IsVisible = !ViewModel.HasDocument,
            Child = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = content
            }
        };
    }

    private void RefreshRecentProjects()
    {
        if (RecentProjectsPanel == null) return;
        RecentProjectsPanel.Children.Clear();
        if (ViewModel.RecentProjects.Count == 0)
        {
            RecentProjectsPanel.Children.Add(new TextBlock
            {
                Text = "Projects you open or save will appear here.",
                Foreground = UiTheme.Brush(UiTheme.SecondaryText),
                Margin = new Thickness(4, 0)
            });
            return;
        }
        foreach (var project in ViewModel.RecentProjects)
        {
            var button = new Button
            {
                Name = "RecentProject_" + RecentProjectsPanel.Children.Count,
                Content = project.DisplayName,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(12, 8)
            };
            ToolTip.SetTip(button, project.Path);
            button.Click += async (_, _) => await ViewModel.OpenRecentPathAsync(project.Path);
            RecentProjectsPanel.Children.Add(button);
        }
    }

    private void RefreshRecentFilesMenu()
    {
        if (RecentFilesMenuItem == null) return;
        RecentFilesMenuItem.Items.Clear();
        if (ViewModel.RecentProjects.Count == 0)
        {
            RecentFilesMenuItem.Items.Add(new MenuItem { Header = "No recent files", IsEnabled = false });
            return;
        }

        foreach (var project in ViewModel.RecentProjects)
        {
            var fileName = Path.GetFileName(project.Path);
            if (fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) fileName = fileName[..^5];
            var item = new MenuItem { Header = fileName };
            ToolTip.SetTip(item, project.Path);
            item.Click += async (_, _) => await ViewModel.OpenRecentPathAsync(project.Path);
            RecentFilesMenuItem.Items.Add(item);
        }

        RecentFilesMenuItem.Items.Add(new Separator());
        var clear = new MenuItem { Header = "Clear Recent Files" };
        clear.Click += (_, _) => ViewModel.ClearRecentProjects();
        RecentFilesMenuItem.Items.Add(clear);
    }

    private static MenuItem MenuCommand(string header, ICommand command) => new()
    {
        Header = header,
        Command = command
    };

    private void SetGridVisible(bool visible)
    {
        Canvas.GridVisible = visible;
        if (ShowGridMenuItem != null) ShowGridMenuItem.IsChecked = visible;
        if (_gridCheckBox != null) _gridCheckBox.IsChecked = visible;
        Canvas.InvalidateVisual();
    }

    private Border BuildDirectory()
    {
        RoomDirectoryItems = new StackPanel { Name = "RoomDirectoryItems", Spacing = 3 };
        PassageDirectoryItems = new StackPanel { Name = "PassageDirectoryItems", Spacing = 3 };
        var content = new StackPanel
        {
            Spacing = 10,
            Children =
            {
                SectionHeading("ROOMS"),
                RoomDirectoryItems,
                SectionHeading("PASSAGES"),
                PassageDirectoryItems
            }
        };
        DirectoryPanel = new Border
        {
            Name = "EntityDirectoryPanel",
            Width = 236,
            Background = UiTheme.Brush(UiTheme.PanelBackground),
            BorderBrush = UiTheme.Brush(UiTheme.InputBorder),
            BorderThickness = new Thickness(0, 0, 1, 0),
            Padding = new Thickness(8),
            Child = new ScrollViewer
            {
                Name = "EntityDirectoryScrollViewer",
                Content = content,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            }
        };
        AutomationProperties.SetName(DirectoryPanel, "Room and passage directory");
        RefreshDirectory(force: true);
        return DirectoryPanel;
    }

    private void RefreshDirectory(bool force = false)
    {
        var document = ViewModel.Document;
        if (!force && ReferenceEquals(document, _directoryDocument))
        {
            UpdateDirectorySelection();
            return;
        }

        _directoryDocument = document;
        _directoryButtons.Clear();
        RoomDirectoryItems.Children.Clear();
        PassageDirectoryItems.Children.Clear();
        var rooms = ViewModel.RoomDirectoryEntries;
        var passages = ViewModel.PassageDirectoryEntries;
        if (rooms.Count == 0)
            RoomDirectoryItems.Children.Add(DirectoryEmptyText("No rooms in this document."));
        else
            foreach (var entry in rooms)
                RoomDirectoryItems.Children.Add(CreateDirectoryButton(entry, RoomDirectoryItems.Children.Count));
        if (passages.Count == 0)
            PassageDirectoryItems.Children.Add(DirectoryEmptyText("No passages in this document."));
        else
            foreach (var entry in passages)
                PassageDirectoryItems.Children.Add(CreateDirectoryButton(entry, PassageDirectoryItems.Children.Count));
        UpdateDirectorySelection();
    }

    private static TextBlock DirectoryEmptyText(string text) => new()
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(4, 2),
        Foreground = UiTheme.Brush(UiTheme.SecondaryText)
    };

    private Button CreateDirectoryButton(DungeonDirectoryEntry entry, int index)
    {
        var prefix = entry.Kind == DungeonDirectoryEntityKind.Room ? "Room" : "Passage";
        var button = new Button
        {
            Name = prefix + "DirectoryItem" + index.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Tag = entry,
            Content = new TextBlock { Text = entry.Label, TextWrapping = TextWrapping.Wrap },
            Padding = new Thickness(7, 5),
            MinHeight = 30,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            BorderThickness = new Thickness(1)
        };
        AutomationProperties.SetName(button, entry.AccessibleName);
        ToolTip.SetTip(button, entry.AccessibleName);
        button.Click += (_, _) => ViewModel.SelectDirectoryEntry(entry);
        button.KeyDown += (_, e) => MoveDirectoryFocus(entry, e);
        _directoryButtons.Add((entry.Kind, entry.Id), button);
        return button;
    }

    private void MoveDirectoryFocus(DungeonDirectoryEntry entry, KeyEventArgs e)
    {
        if (e.Key is not (Key.Up or Key.Down)) return;
        var entries = entry.Kind == DungeonDirectoryEntityKind.Room
            ? ViewModel.RoomDirectoryEntries
            : ViewModel.PassageDirectoryEntries;
        var index = -1;
        for (var candidate = 0; candidate < entries.Count; candidate++)
        {
            if (entries[candidate].Id == entry.Id)
            {
                index = candidate;
                break;
            }
        }
        if (index >= 0 && entries.Count > 0)
        {
            var next = Math.Clamp(index + (e.Key == Key.Down ? 1 : -1), 0, entries.Count - 1);
            var target = _directoryButtons[(entry.Kind, entries[next].Id)];
            target.BringIntoView();
            target.Focus(NavigationMethod.Directional);
        }
        e.Handled = true;
    }

    private void UpdateDirectorySelection()
    {
        foreach (var (key, button) in _directoryButtons)
        {
            var selected = key.Kind switch
            {
                DungeonDirectoryEntityKind.Room => key.Id == ViewModel.SelectedRoomId,
                DungeonDirectoryEntityKind.Passage => key.Id == ViewModel.SelectedPassageId,
                _ => false
            };
            button.Background = UiTheme.Brush(selected ? "#E8D9C2" : UiTheme.PanelBackground);
            button.BorderBrush = UiTheme.Brush(selected ? UiTheme.FocusAccent : UiTheme.InputBorder);
        }
    }

    private bool IsWithinDirectory(Control? control)
    {
        while (control != null)
        {
            if (ReferenceEquals(control, DirectoryPanel)) return true;
            control = control.Parent as Control;
        }
        return false;
    }

    private async Task ShowAboutAsync()
    {
        await CreateAboutDialog().ShowDialog(this);
    }

    internal static Window CreateAboutDialog()
    {
        var close = DialogAboutCloseButton();
        var body = new StackPanel
        {
            Spacing = 12,
            Children =
            {
                new TextBlock { Text = "Dungeon Studio", FontSize = 20, FontWeight = FontWeight.Bold },
                new TextBlock { Text = "A physical dungeon map editor.", TextWrapping = TextWrapping.Wrap }
            }
        };
        var scroll = new ScrollViewer
        {
            Name = "AboutContent",
            Content = body,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        var footer = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            Children = { close }
        };
        var layout = new Grid
        {
            Margin = new Thickness(20),
            RowSpacing = 12
        };
        layout.RowDefinitions.Add(new RowDefinition(GridLength.Star));
        layout.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        Grid.SetRow(scroll, 0);
        Grid.SetRow(footer, 1);
        layout.Children.Add(scroll);
        layout.Children.Add(footer);

        var dialog = new Window
        {
            Title = "About Dungeon Studio",
            Width = 420,
            Height = 240,
            MinWidth = 420,
            MaxWidth = 420,
            MinHeight = 240,
            MaxHeight = 240,
            SizeToContent = SizeToContent.Manual,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = UiTheme.Brush(UiTheme.PanelBackground),
            Content = layout
        };
        close.Click += (_, _) => dialog.Close();
        return dialog;
    }

    private static Button DialogAboutCloseButton()
    {
        var button = UiTheme.CreateDialogButton("Close");
        button.Name = "AboutCloseButton";
        button.IsDefault = true;
        button.IsCancel = true;
        button.HorizontalAlignment = HorizontalAlignment.Right;
        return button;
    }

    private async Task ShowTechnicalDetailsAsync()
    {
        if (ViewModel.HasTechnicalDetails)
            await CreateDiagnosticDetailsDialog(ViewModel.TechnicalDetailsText).ShowDialog(this);
    }

    internal static Window CreateDiagnosticDetailsDialog(string details)
    {
        var dialog = new Window
        {
            Title = "Technical validation details",
            Width = 700,
            Height = 420,
            MinWidth = 520,
            MinHeight = 300,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = UiTheme.Brush(UiTheme.PanelBackground)
        };
        var content = new DockPanel { Margin = new Thickness(18) };
        var close = new Button { Content = "Close", IsDefault = true, IsCancel = true, HorizontalAlignment = HorizontalAlignment.Right };
        close.Click += (_, _) => dialog.Close();
        DockPanel.SetDock(close, Dock.Bottom);
        content.Children.Add(close);
        content.Children.Add(new TextBox
        {
            Name = "TechnicalDetailsText",
            Text = details,
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 14)
        });
        dialog.Content = content;
        return dialog;
    }

    private static bool IsTextEntry(object? source) => source is TextBox or ComboBox;

    private static StudioViewModel CreateProductionViewModel(Window owner)
    {
        var packPath = Path.Combine(AppContext.BaseDirectory, "content", "core");
        var packResult = ContentPackLoader.LoadBuiltInDirectory(packPath);
        var pack = packResult.Success ? packResult.Value : null;
        var picker = new AvaloniaProjectFilePicker(owner);
        var prompt = new AvaloniaUnsavedChangesPrompt(owner);
        var actionPrompt = new AvaloniaEditorActionPrompt(owner);
        var packLoadError = packResult.Success ? null : string.Join("; ", packResult.Diagnostics.Select(diagnostic => diagnostic.Message));
        return new StudioViewModel(pack, picker, prompt, packLoadError: packLoadError, editorActionPrompt: actionPrompt);
    }

    private Control BuildInspector()
    {
        InspectorHeader = new StackPanel { Spacing = 9, Margin = new Thickness(12, 12, 12, 0) };
        ProjectStatusGroup = InspectorCard("ProjectStatusGroup", "PROJECT", ProjectText);
        InspectorHeader.Children.Add(ProjectStatusGroup);
        InspectorHeader.Children.Add(SectionHeading("INSPECTOR", new Thickness(0, 3, 0, 0)));
        InspectorHeader.Children.Add(EmptyInspectorState);

        RoomIdentityGroup = InspectorCard("RoomIdentityGroup", "ROOM", RoomInspectorText, RoomIdentityText);
        ConnectionIdentityGroup = InspectorCard("ConnectionIdentityGroup", "CONNECTION", PassageInspectorText, ConnectionIdentityText);
        InspectorHeader.Children.Add(RoomIdentityGroup);
        InspectorHeader.Children.Add(ConnectionIdentityGroup);

        var panel = new StackPanel { Spacing = 9, Margin = new Thickness(12, 8, 12, 12) };
        RoomInspectorSection = new StackPanel { Name = "RoomInspectorSection", Spacing = 9 };
        RoomRectangleEditorPanel = new StackPanel { Name = "RoomRectangleEditorPanel", Spacing = 6 };
        RoomRectangleEditorPanel.Children.Add(SectionHeading("RECTANGLE · CM", new Thickness(0, 4, 0, 0)));
        RoomRectangleEditorPanel.Children.Add(new TextBlock
        {
            Text = "Edit position and size together. Physical and passage constraints are validated before commit.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = UiTheme.Brush(UiTheme.SecondaryText)
        });
        RoomRectangleEditorPanel.Children.Add(RectangleInputRow("X", RoomRectangleXBox, "Y", RoomRectangleYBox));
        RoomRectangleEditorPanel.Children.Add(RectangleInputRow("Width", RoomRectangleWidthBox, "Height", RoomRectangleHeightBox));
        RoomRectangleEditorPanel.Children.Add(ApplyRoomRectangleButton);
        RoomPolygonGeometryHint.IsVisible = false;
        RoomGeometryGroup = InspectorCard("RoomGeometryGroup", "ROOM GEOMETRY", RoomPolygonGeometryHint, RoomRectangleEditorPanel);
        RoomInspectorSection.Children.Add(RoomGeometryGroup);
        RoomConnectionsPanel = new StackPanel { Name = "RoomConnectionsPanel", Spacing = 4 };
        RoomConnectionsGroup = InspectorCard("RoomConnectionsGroup", "CONNECTED PASSAGES", RoomConnectionsPanel, RoomConnectionsEmptyText);
        RoomInspectorSection.Children.Add(RoomConnectionsGroup);
        RoomPropertiesGroup = InspectorCard("RoomPropertiesGroup", "ROOM PROPERTIES",
            SectionHeading("ACCESS ROLE"), SetEntranceButton, SetExitButton, ClearRoomRoleButton,
            new TextBlock { Text = "Label override", Margin = new Thickness(0, 4, 0, 0) },
            LabelBox, ApplyLabelButton, UseContentLabelButton);
        RoomInspectorSection.Children.Add(RoomPropertiesGroup);
        _roomContentEditor = new RoomContentEditor(ViewModel);
        RoomInspectorSection.Children.Add(InspectorCard("RoomAuthoredContentGroup", "AUTHORED CONTENT", _roomContentEditor));
        RoomActionsGroup = InspectorCard("RoomActionsGroup", "ROOM ACTIONS", new TextBlock
        {
            Text = "Replacement entrance (required before deleting the current entrance)",
            TextWrapping = TextWrapping.Wrap,
            Foreground = UiTheme.Brush(UiTheme.SecondaryText)
        }, EntryReplacementSelect, new TextBlock
        {
            Text = "Replacement exit (required before deleting the current exit)",
            TextWrapping = TextWrapping.Wrap,
            Foreground = UiTheme.Brush(UiTheme.SecondaryText)
        }, ExitReplacementSelect, DeleteRoomButton);
        RoomInspectorSection.Children.Add(RoomActionsGroup);
        panel.Children.Add(RoomInspectorSection);

        PassageInspectorSection = new StackPanel { Name = "PassageInspectorSection", Spacing = 9 };
        PassageEndpointsGroup = InspectorCard("PassageEndpointsGroup", "ENDPOINT DOORS",
            SectionHeading("ENDPOINT A"), PassageRoomADoorLabel, EndpointADoorIdentityText, PassageRoomADoorBox,
            SectionHeading("ENDPOINT B", new Thickness(0, 5, 0, 0)), PassageRoomBDoorLabel, EndpointBDoorIdentityText, PassageRoomBDoorBox);
        PassageInspectorSection.Children.Add(PassageEndpointsGroup);

        var routeModeContent = new StackPanel { Spacing = 6 };
        routeModeContent.Children.Add(new TextBlock { Text = "Geometry mode" });
        routeModeContent.Children.Add(PassageModeSelector);
        routeModeContent.Children.Add(new TextBlock
        {
            Text = "Switching away from Spline replaces its control points; Undo restores the previous route.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = UiTheme.Brush(UiTheme.SecondaryText)
        });
        SplinePointEditingPanel = new StackPanel { Name = "SplinePointEditingPanel", Spacing = 6 };
        Bind(SplinePointEditingPanel, Control.IsVisibleProperty, nameof(StudioViewModel.CanEditSelectedSplineRoute));
        SplinePointEditingPanel.Children.Add(SectionHeading("SPLINE EDITOR"));
        SplinePointEditingPanel.Children.Add(new TextBlock { Text = "Ordered anchors", Foreground = UiTheme.Brush(UiTheme.SecondaryText) });
        SplinePointEditingPanel.Children.Add(SplineAnchorListPanel);
        SplinePointEditingPanel.Children.Add(SplineAnchorDetailsText);
        SplinePointEditingPanel.Children.Add(SplineActionAvailabilityText);
        SplinePointEditingPanel.Children.Add(new TextBlock { Text = "Anchor position (cm)" });
        SplinePointEditingPanel.Children.Add(CoordinatePair("X", SplineAnchorXBox, "Y", SplineAnchorYBox));
        SplineIncomingTangentPanel.Children.Add(new TextBlock { Text = "Incoming tangent (cm)" });
        SplineIncomingTangentPanel.Children.Add(CoordinatePair("X", SplineIncomingTangentXBox, "Y", SplineIncomingTangentYBox));
        SplineOutgoingTangentPanel.Children.Add(new TextBlock { Text = "Outgoing tangent (cm)" });
        SplineOutgoingTangentPanel.Children.Add(CoordinatePair("X", SplineOutgoingTangentXBox, "Y", SplineOutgoingTangentYBox));
        SplinePointEditingPanel.Children.Add(SplineIncomingTangentPanel);
        SplinePointEditingPanel.Children.Add(SplineOutgoingTangentPanel);
        SplinePointEditingPanel.Children.Add(AddSplinePointButton);
        SplinePointEditingPanel.Children.Add(RemoveSplinePointButton);
        SplinePointEditingPanel.Children.Add(new TextBlock
        {
            Text = "Choose any anchor here in normal mode or on the canvas in Edit Spline mode. Numeric anchor and tangent edits are available in either mode. Portal endpoints stay fixed; only intermediate anchors can move or be removed.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = UiTheme.Brush(UiTheme.SecondaryText)
        });
        var orthogonalRouteHelp = new TextBlock
        {
            Text = "Orthogonal centerline bends (x,y; x,y). Endpoints stay on their doors. Add or remove points, preview the validated minimum-width route, then apply.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = UiTheme.Brush(UiTheme.SecondaryText),
            Margin = new Thickness(0, 4, 0, 0)
        };
        PassageOrthogonalRoutePanel = new StackPanel { Name = "PassageOrthogonalRoutePanel", Spacing = 8 };
        PassageOrthogonalRoutePanel.Children.Add(orthogonalRouteHelp);
        PassageOrthogonalRoutePanel.Children.Add(PassageRouteBendsBox);
        PassageOrthogonalRoutePanel.Children.Add(PreviewPassageRouteButton);
        PassageOrthogonalRoutePanel.Children.Add(ApplyPassageRouteButton);
        Bind(PassageOrthogonalRoutePanel, Control.IsVisibleProperty, nameof(StudioViewModel.CanEditSelectedOrthogonalPath));
        CorridorGeometryGroup = InspectorCard("CorridorGeometryGroup", "CORRIDOR GEOMETRY",
            CorridorIdentityText, routeModeContent, EditPassagePortalButton, EditPassagePathButton, SplinePointEditingPanel,
            new TextBlock { Text = "Physical corridor footprint vertices (x,y; x,y; ...)", TextWrapping = TextWrapping.Wrap },
            CorridorVerticesBox, ApplyPassageGeometryButton, PassageOrthogonalRoutePanel);
        PassageInspectorSection.Children.Add(CorridorGeometryGroup);
        PassageValidationGroup = InspectorCard("PassageValidationGroup", "PHYSICAL VALIDATION",
            AuthoringGeometryStatusText, AuthoringGeometryDetailsText, ValidateGeometryButton);
        PassageInspectorSection.Children.Add(PassageValidationGroup);
        PassageActionsGroup = InspectorCard("PassageActionsGroup", "PASSAGE ACTIONS", AddParallelPassageButton, DeletePassageButton);
        PassageInspectorSection.Children.Add(PassageActionsGroup);
        panel.Children.Add(PassageInspectorSection);

        MapToolsGroup = InspectorCard("MapToolsGroup", "MAP TOOLS", MapHintText, new TextBlock
        {
            Text = "Create room: drag empty map space. Move room: drag a room. Resize: drag a rectangular room corner. Edit shape / doors: drag room vertices or move a selected passage portal toward another room wall; preview the validated route. Edit corridor path: select a spline anchor, then use Add point after or Remove point in the Inspector; drag interior anchors or tangent handles to reshape. Middle-drag pans; wheel zooms.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = UiTheme.Brush(UiTheme.SecondaryText)
        });
        panel.Children.Add(MapToolsGroup);

        InspectorScrollViewer = new ScrollViewer
        {
            Name = "InspectorScrollViewer",
            Content = panel,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        var layout = new Grid { RowSpacing = 8 };
        layout.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        layout.RowDefinitions.Add(new RowDefinition(GridLength.Star));
        Grid.SetRow(InspectorHeader, 0);
        Grid.SetRow(InspectorScrollViewer, 1);
        layout.Children.Add(InspectorHeader);
        layout.Children.Add(InspectorScrollViewer);
        InspectorPanel = new Border
        {
            Name = "InspectorPanel",
            Width = 312,
            Background = UiTheme.Brush(UiTheme.PanelBackground),
            BorderBrush = UiTheme.Brush(UiTheme.InputBorder),
            BorderThickness = new Thickness(1, 0, 0, 0),
            Child = layout
        };
        AutomationProperties.SetName(InspectorPanel, "Dungeon Inspector");
        return InspectorPanel;
    }

    private static Border InspectorCard(string name, string title, params Control[] content)
    {
        var panel = new StackPanel { Spacing = 6 };
        panel.Children.Add(SectionHeading(title));
        foreach (var control in content) panel.Children.Add(control);
        var card = new Border
        {
            Name = name,
            Padding = new Thickness(8),
            Background = UiTheme.Brush(UiTheme.WindowBackground),
            BorderBrush = UiTheme.Brush(UiTheme.InputBorder),
            BorderThickness = new Thickness(1),
            Child = panel
        };
        AutomationProperties.SetName(card, title);
        return card;
    }

    private static Control RectangleInputRow(string firstLabel, TextBox first, string secondLabel, TextBox second)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        row.Children.Add(new TextBlock { Text = firstLabel, Width = 42, VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(first);
        row.Children.Add(new TextBlock { Text = secondLabel, Width = 42, VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(second);
        return row;
    }

    private static Control CoordinatePair(string firstLabel, TextBox first, string secondLabel, TextBox second)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        row.Children.Add(new TextBlock { Text = firstLabel, Width = 16, VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(first);
        row.Children.Add(new TextBlock { Text = secondLabel, Width = 16, VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(second);
        return row;
    }

    private void ConfigureSplineCoordinateBox(TextBox box, bool incoming, bool outgoing, bool xAxis)
    {
        void Commit()
        {
            if (_updatingSplineInspector || Canvas.SelectedSplineAnchorIndex is not int anchorIndex) return;
            var anchors = Canvas.SelectedSplineAnchors;
            var controlPointIndex = incoming ? 2 : outgoing ? 1 : 0;
            int? spanIndex = incoming ? anchorIndex - 1 : outgoing ? anchorIndex : null;
            if (incoming && anchorIndex == 0 || outgoing && anchorIndex >= anchors.Count - 1) return;
            ViewModel.EditSplineCoordinate(anchorIndex, spanIndex, controlPointIndex, xAxis, box.Text ?? string.Empty);
            UpdateSplineAnchorInspector(force: true);
        }

        box.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            Commit();
            e.Handled = true;
        };
        box.LostFocus += (_, _) => Commit();
    }

    private static TextBlock SectionHeading(string text, Thickness? margin = null) => new()
    {
        Text = text,
        FontSize = 12,
        FontWeight = FontWeight.Bold,
        Foreground = UiTheme.Brush(UiTheme.SectionHeading),
        Margin = margin ?? default
    };

    private Button CommandButton(string text, string commandProperty)
    {
        var button = new Button { Content = text, Padding = new Thickness(12, 7), MinWidth = 68 };
        Bind(button, Button.CommandProperty, commandProperty);
        return button;
    }

    private static void Bind(Control control, AvaloniaProperty property, string path,
        BindingMode mode = BindingMode.OneWay, UpdateSourceTrigger trigger = UpdateSourceTrigger.Default) =>
        control.Bind(property, new Binding(path) { Mode = mode, UpdateSourceTrigger = trigger });

    private void SyncSelectionControls()
    {
        _syncingSelections = true;
        try
        {
            EntryReplacementSelect.ItemsSource = ViewModel.EntryReplacementOptions;
            EntryReplacementSelect.SelectedItem = ViewModel.EntryReplacementOptions.FirstOrDefault(option => option.Id == ViewModel.SelectedEntryReplacementRoomId);
            ExitReplacementSelect.ItemsSource = ViewModel.ExitReplacementOptions;
            ExitReplacementSelect.SelectedItem = ViewModel.ExitReplacementOptions.FirstOrDefault(option => option.Id == ViewModel.SelectedExitReplacementRoomId);
        }
        finally { _syncingSelections = false; }
    }

    private void SyncContextualInspector()
    {
        if (RoomInspectorSection == null || PassageInspectorSection == null || RoomRectangleEditorPanel == null || RoomConnectionsPanel == null) return;
        SyncInspectorIdentities();
        _roomContentEditor?.RefreshDocument();
        RoomInspectorSection.IsVisible = ViewModel.HasSelectedRoom;
        PassageInspectorSection.IsVisible = ViewModel.HasSelectedPassage;
        RoomIdentityGroup.IsVisible = ViewModel.HasSelectedRoom;
        ConnectionIdentityGroup.IsVisible = ViewModel.HasSelectedPassage;
        RoomRectangleEditorPanel.IsVisible = ViewModel.CanEditSelectedRoomRectangle;
        RoomPolygonGeometryHint.IsVisible = ViewModel.HasSelectedRoom && !ViewModel.CanEditSelectedRoomRectangle;
        EmptyInspectorState.IsVisible = !ViewModel.HasSelectedRoom && !ViewModel.HasSelectedPassage;
        RoomConnectionsPanel.Children.Clear();
        foreach (var (option, index) in ViewModel.RoomConnectionOptions.Select((option, index) => (option, index)))
        {
            var button = new Button
            {
                Name = "RoomConnectionOption" + index.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Tag = option.Id,
                Content = option.Label,
                Padding = new Thickness(8, 5),
                HorizontalContentAlignment = HorizontalAlignment.Left
            };
            AutomationProperties.SetName(button, "Select " + option.Label);
            ToolTip.SetTip(button, "Select " + option.Label + " and show its properties.");
            button.Click += (_, _) => ViewModel.SelectedPassageId = option.Id;
            RoomConnectionsPanel.Children.Add(button);
        }
        RoomConnectionsEmptyText.IsVisible = ViewModel.HasSelectedRoom && ViewModel.RoomConnectionOptions.Count == 0;
    }

    private void SyncInspectorIdentities()
    {
        if (RoomIdentityText == null || ConnectionIdentityText == null || CorridorIdentityText == null) return;
        var document = ViewModel.Document;
        var room = document?.Rooms.FirstOrDefault(item => item.Id == ViewModel.SelectedRoomId);
        RoomIdentityText.Text = room == null ? string.Empty : "Room ID · " + room.Id;

        var connection = document?.Connections.FirstOrDefault(item => item.Id == ViewModel.SelectedPassageId);
        var corridor = connection == null ? null : document?.Corridors.FirstOrDefault(item => item.ConnectionId == connection.Id);
        ConnectionIdentityText.Text = connection == null ? string.Empty : "Connection ID · " + connection.Id;
        CorridorIdentityText.Text = corridor == null ? string.Empty : "Corridor ID · " + corridor.Id;

        var fromDoor = connection == null || corridor == null
            ? null
            : document?.Doors.FirstOrDefault(door => door.CorridorId == corridor.Id && door.RoomId == connection.FromRoomId);
        var toDoor = connection == null || corridor == null
            ? null
            : document?.Doors.FirstOrDefault(door => door.CorridorId == corridor.Id && door.RoomId == connection.ToRoomId);
        EndpointADoorIdentityText.Text = fromDoor == null
            ? "Door identity unavailable."
            : $"Door ID · {fromDoor.Id}\nDefinition · {fromDoor.DoorDefinitionId}";
        EndpointBDoorIdentityText.Text = toDoor == null
            ? "Door identity unavailable."
            : $"Door ID · {toDoor.Id}\nDefinition · {toDoor.DoorDefinitionId}";
    }

    private void SyncPassageModeSelector()
    {
        _syncingPassageModeSelector = true;
        try
        {
            PassageModeSelector.SelectedItem = ViewModel.SelectedPassageGeometryMode;
            PassageModeSelector.IsEnabled = ViewModel.CanEditSelectedPassage;
        }
        finally { _syncingPassageModeSelector = false; }
    }

    private void ViewModelSceneUpdated(MapScene? scene, string? selectedRoomId, string? selectedPassageId, bool fit)
    {
        Canvas.Tool = ViewModel.MapTool;
        _roomContentEditor?.RefreshDocument();
        Canvas.SetScene(scene, selectedRoomId, selectedPassageId, fit);
        _routePanel?.RefreshDocument();
        RefreshDirectory();
        SyncInspectorIdentities();
        SyncPassageModeSelector();
        UpdateSplineAnchorInspector();
    }

    private void ViewModelSelectionUpdated(string? selectedRoomId, string? selectedPassageId, bool reveal)
    {
        _roomContentEditor?.RefreshDocument();
        Canvas.SetSelectionOnly(selectedRoomId, selectedPassageId, reveal);
        UpdateSplineAnchorInspector(force: true);
    }

    private void UpdateSplineAnchorInspector() => UpdateSplineAnchorInspector(force: false);

    private void UpdateSplineAnchorInspector(bool force)
    {
        if (SplineAnchorDetailsText == null || AddSplinePointButton == null || RemoveSplinePointButton == null) return;
        var anchors = Canvas.SelectedSplineAnchors;
        var selected = Canvas.SelectedSplineAnchorIndex;
        _updatingSplineInspector = true;
        try
        {
            UpdateSplineAnchorList(anchors, selected);
            SplineAnchorDetailsText.Text = Canvas.SelectedSplineAnchorDetails;
            var anchor = selected is int index && index >= 0 && index < anchors.Count ? anchors[index] : null;
            var canEditAnchor = anchor != null && selected is int anchorIndex
                && anchorIndex > 0 && anchorIndex < anchors.Count - 1;
            var incoming = selected is int incomingIndexForVisibility && incomingIndexForVisibility > 0;
            var outgoing = selected is int outgoingIndex && outgoingIndex < anchors.Count - 1;
            SplineAnchorXBox.IsEnabled = canEditAnchor;
            SplineAnchorYBox.IsEnabled = canEditAnchor;
            SplineIncomingTangentPanel.IsVisible = incoming;
            SplineOutgoingTangentPanel.IsVisible = outgoing;
            SplineIncomingTangentXBox.IsEnabled = incoming;
            SplineIncomingTangentYBox.IsEnabled = incoming;
            SplineOutgoingTangentXBox.IsEnabled = outgoing;
            SplineOutgoingTangentYBox.IsEnabled = outgoing;
            if (force || !SplineAnchorXBox.IsFocused) SplineAnchorXBox.Text = anchor == null ? string.Empty : FormatHalfCm(anchor.Position.X2);
            if (force || !SplineAnchorYBox.IsFocused) SplineAnchorYBox.Text = anchor == null ? string.Empty : FormatHalfCm(anchor.Position.Y2);

            var incomingHandle = selected is int incomingIndex && incomingIndex > 0
                ? Canvas.GetSelectedSplineControlHandle(incomingIndex - 1, 2) : null;
            var outgoingHandle = selected is int spanIndex && spanIndex < anchors.Count - 1
                ? Canvas.GetSelectedSplineControlHandle(spanIndex, 1) : null;
            if (force || !SplineIncomingTangentXBox.IsFocused) SplineIncomingTangentXBox.Text = incomingHandle == null ? string.Empty : FormatHalfCm(incomingHandle.Position.X2);
            if (force || !SplineIncomingTangentYBox.IsFocused) SplineIncomingTangentYBox.Text = incomingHandle == null ? string.Empty : FormatHalfCm(incomingHandle.Position.Y2);
            if (force || !SplineOutgoingTangentXBox.IsFocused) SplineOutgoingTangentXBox.Text = outgoingHandle == null ? string.Empty : FormatHalfCm(outgoingHandle.Position.X2);
            if (force || !SplineOutgoingTangentYBox.IsFocused) SplineOutgoingTangentYBox.Text = outgoingHandle == null ? string.Empty : FormatHalfCm(outgoingHandle.Position.Y2);
        }
        finally { _updatingSplineInspector = false; }

        AddSplinePointButton.IsEnabled = Canvas.CanAddPointAfterSelectedSplineAnchor;
        RemoveSplinePointButton.IsEnabled = Canvas.CanRemoveSelectedSplineAnchor;
        var addReason = !ViewModel.CanEditSelectedSplineRoute ? "Select a spline passage."
            : selected is not int addIndex ? "Select an anchor from the ordered list."
            : addIndex >= anchors.Count - 1 ? "The last portal endpoint has no outgoing segment."
            : anchors.Count - 1 >= DocumentLimits.MaxSplineSpans ? "The spline has reached the maximum number of spans."
            : "";
        var removeReason = !ViewModel.CanEditSelectedSplineRoute ? "Select a spline passage."
            : selected is not int removeIndex ? "Select an anchor from the ordered list."
            : removeIndex == 0 || removeIndex == anchors.Count - 1 ? "Portal endpoint anchors are fixed."
            : "";
        ToolTip.SetTip(AddSplinePointButton, Canvas.CanAddPointAfterSelectedSplineAnchor
            ? "Insert after the selected anchor and select the new point. Physical geometry diagnostics do not block authoring."
            : "Add point after unavailable: " + addReason);
        ToolTip.SetTip(RemoveSplinePointButton, Canvas.CanRemoveSelectedSplineAnchor
            ? "Remove the selected intermediate anchor and reconnect its neighboring spans. A noticeable shape change or physical invalidity does not block authoring."
            : "Remove point unavailable: " + removeReason);
        SplineActionAvailabilityText.Text = Canvas.CanAddPointAfterSelectedSplineAnchor
            ? Canvas.CanRemoveSelectedSplineAnchor ? "Add and remove are available for this intermediate anchor."
                : "Add is available. Portal endpoints cannot be removed."
            : Canvas.CanRemoveSelectedSplineAnchor ? "Remove is available for this intermediate anchor."
            : addReason + " " + removeReason;
    }

    private void UpdateSplineAnchorList(IReadOnlyList<SplineAnchorPoint> anchors, int? selectedIndex)
    {
        if (SplineAnchorListPanel.Children.Count != anchors.Count)
        {
            SplineAnchorListPanel.Children.Clear();
            for (var index = 0; index < anchors.Count; index++)
            {
                var anchorIndex = index;
                var button = new Button
                {
                    Name = "SplineAnchorItem" + index.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    Padding = new Thickness(8, 4),
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    BorderThickness = new Thickness(1)
                };
                button.Click += (_, _) => Canvas.SelectSplineAnchor(anchorIndex);
                SplineAnchorListPanel.Children.Add(button);
            }
        }

        for (var index = 0; index < anchors.Count; index++)
        {
            if (SplineAnchorListPanel.Children[index] is not Button button) continue;
            var anchor = anchors[index];
            var endpoint = index == 0 || index == anchors.Count - 1 ? " · portal endpoint" : "";
            var label = $"Point {index + 1}  ·  X {FormatHalfCm(anchor.Position.X2)}  ·  Y {FormatHalfCm(anchor.Position.Y2)}{endpoint}";
            button.Content = label;
            button.Background = UiTheme.Brush(selectedIndex == index ? "#E8D9C2" : UiTheme.PanelBackground);
            button.BorderBrush = UiTheme.Brush(selectedIndex == index ? UiTheme.FocusAccent : UiTheme.InputBorder);
            AutomationProperties.SetName(button, $"Select spline point {index + 1}{endpoint}");
            ToolTip.SetTip(button, index == 0 || index == anchors.Count - 1
                ? "Fixed portal endpoint. Select to inspect its adjacent tangent."
                : "Select this spline anchor to edit its position and adjacent tangents.");
        }
    }

    private static string FormatHalfCm(int value) => (value / 2d).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

    private void ViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(StudioViewModel.GenerationProfile)) SyncGenerationProfileSelector();
        if (e.PropertyName == nameof(StudioViewModel.SelectedPassageGeometryMode)
            || e.PropertyName == nameof(StudioViewModel.CanEditSelectedPassage)) SyncPassageModeSelector();
        if (e.PropertyName == nameof(StudioViewModel.GenerationProfileDescription))
            ToolTip.SetTip(GenerationProfileSelector, ViewModel.GenerationProfileDescription);
        if (e.PropertyName == nameof(StudioViewModel.HasDocument))
        {
            _editorSurface.IsVisible = ViewModel.HasDocument;
            WelcomeHub.IsVisible = !ViewModel.HasDocument;
        }
        if (e.PropertyName == nameof(StudioViewModel.RecentProjects)) RefreshRecentProjects();
        if (e.PropertyName == nameof(StudioViewModel.RecentProjects)) RefreshRecentFilesMenu();
        if (e.PropertyName == nameof(StudioViewModel.WindowTitle))
            Title = ViewModel.WindowTitle;
        if (e.PropertyName == nameof(StudioViewModel.StatusIsError))
        {
            StatusText.Foreground = UiTheme.Brush(ViewModel.StatusIsError ? UiTheme.ErrorText : UiTheme.SecondaryText);
            UpdateStatusBanner();
        }
        if (e.PropertyName == nameof(StudioViewModel.StatusText)) UpdateStatusBanner();
        if (e.PropertyName == nameof(StudioViewModel.HasTechnicalDetails))
        {
            StatusDetailsButton.IsVisible = ViewModel.HasTechnicalDetails;
            UpdateStatusBanner();
        }
        if (e.PropertyName == nameof(StudioViewModel.EntryReplacementOptions)
            || e.PropertyName == nameof(StudioViewModel.ExitReplacementOptions)
            || e.PropertyName == nameof(StudioViewModel.SelectedEntryReplacementRoomId)
            || e.PropertyName == nameof(StudioViewModel.SelectedExitReplacementRoomId)
            || e.PropertyName == nameof(StudioViewModel.SelectedPassageId))
            SyncSelectionControls();
        if (e.PropertyName == nameof(StudioViewModel.HasSelectedRoom)
            || e.PropertyName == nameof(StudioViewModel.HasSelectedPassage)
            || e.PropertyName == nameof(StudioViewModel.SelectedRoomId)
            || e.PropertyName == nameof(StudioViewModel.SelectedPassageId)
            || e.PropertyName == nameof(StudioViewModel.RoomConnectionOptions))
            SyncContextualInspector();
        if (e.PropertyName == nameof(StudioViewModel.SelectedRoomId)
            || e.PropertyName == nameof(StudioViewModel.SelectedPassageId))
            UpdateDirectorySelection();
        if (e.PropertyName == nameof(StudioViewModel.MapTool))
        {
            Canvas.Tool = ViewModel.MapTool;
            SyncToolButtons();
        }
        if (e.PropertyName == nameof(StudioViewModel.CanEditSelectedSplineRoute))
        {
            SyncToolButtons();
            UpdateSplineAnchorInspector(force: true);
        }
        if (e.PropertyName == nameof(StudioViewModel.AuthoringGeometryStatus)
            || e.PropertyName == nameof(StudioViewModel.AuthoringGeometryDetails))
        {
            if (e.PropertyName == nameof(StudioViewModel.AuthoringGeometryStatus))
                AuthoringGeometryStatusText.Foreground = UiTheme.Brush(ViewModel.AuthoringGeometryStatus.StartsWith("Invalid", StringComparison.Ordinal)
                    ? "#865B2A" : UiTheme.SecondaryText);
        }
    }

    private Control BuildToolRail()
    {
        ToolToolbar = new StackPanel
        {
            Name = "MapToolToolbar",
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Center,
            Spacing = 3
        };
        AutomationProperties.SetName(ToolToolbar, "Map editing tools");
        for (var index = 0; index < ToolOptions.Length; index++)
        {
            var option = ToolOptions[index];
            var button = new ToggleButton
            {
                Name = "MapTool_" + option.Tool,
                Width = 44,
                MinWidth = 44,
                MaxWidth = 44,
                Height = 44,
                MinHeight = 44,
                MaxHeight = 44,
                Padding = new Thickness(0),
                IsThreeState = false,
                Focusable = true,
                IsTabStop = true,
                Content = new TextBlock
                {
                    Text = option.Glyph,
                    FontFamily = new FontFamily("Segoe UI Symbol"),
                    FontSize = 23,
                    FontWeight = FontWeight.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            AutomationProperties.SetName(button, option.Label);
            AutomationProperties.SetHelpText(button, option.Description);
            AutomationProperties.SetPositionInSet(button, index + 1);
            AutomationProperties.SetSizeOfSet(button, ToolOptions.Length);
            ToolTip.SetTip(button, option.Description);
            button.IsCheckedChanged += (_, _) =>
            {
                if (_syncingToolButtons) return;
                if (button.IsChecked == true) ViewModel.MapTool = option.Tool;
                else if (ViewModel.MapTool == option.Tool) SyncToolButtons();
            };

            var frame = new Border
            {
                Name = "MapToolFrame_" + option.Tool,
                Width = 48,
                Height = 48,
                BorderThickness = new Thickness(2),
                Padding = new Thickness(0),
                Child = button
            };
            _toolButtons.Add(option.Tool, button);
            _toolButtonFrames.Add(option.Tool, frame);
            if (option.Tool == EditorMapTool.EditSpline)
                frame.IsVisible = ViewModel.CanEditSelectedSplineRoute;
            ToolToolbar.Children.Add(frame);
        }
        SyncToolButtons();
        return new Border
        {
            Name = "MapToolRail",
            Background = UiTheme.Brush(UiTheme.ToolbarBackground),
            BorderBrush = UiTheme.Brush(UiTheme.InputBorder),
            BorderThickness = new Thickness(0, 0, 1, 0),
            Padding = new Thickness(4, 6),
            VerticalAlignment = VerticalAlignment.Stretch,
            Child = ToolToolbar
        };
    }

    private void SyncToolButtons()
    {
        if (ToolToolbar == null) return;
        _syncingToolButtons = true;
        try
        {
            foreach (var option in ToolOptions)
            {
                var selected = option.Tool == ViewModel.MapTool;
                _toolButtons[option.Tool].IsChecked = selected;
                var frame = _toolButtonFrames[option.Tool];
                if (option.Tool == EditorMapTool.EditSpline)
                    frame.IsVisible = ViewModel.CanEditSelectedSplineRoute;
                frame.BorderBrush = UiTheme.Brush(selected ? UiTheme.FocusAccent : UiTheme.InputBorder);
                frame.Background = UiTheme.Brush(selected ? "#E8D9C2" : UiTheme.ToolbarBackground);
            }
        }
        finally { _syncingToolButtons = false; }
    }

    private void SyncGenerationProfileSelector()
    {
        _syncingProfileSelector = true;
        try
        {
            GenerationProfileSelector.SelectedItem = _generationProfileItems
                .FirstOrDefault(item => item.Tag is DungeonGenerationProfile profile && profile == ViewModel.GenerationProfile);
        }
        finally { _syncingProfileSelector = false; }
    }

    private void UpdateStatusBanner()
    {
        if (StatusBanner == null) return;
        StatusBanner.Background = UiTheme.Brush(ViewModel.StatusIsError ? "#F7E3DE" : UiTheme.PanelBackground);
        StatusBanner.BorderBrush = UiTheme.Brush(ViewModel.StatusIsError ? UiTheme.ErrorText : UiTheme.InputBorder);
    }

    private async void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_allowClose) return;
        e.Cancel = true;
        if (_closePromptRunning) return;
        _closePromptRunning = true;
        try
        {
            if (await ViewModel.ConfirmCloseAsync())
            {
                _allowClose = true;
                Close();
            }
        }
        finally { _closePromptRunning = false; }
    }

    private static string? FindOpenPath(string[] args)
    {
        for (var i = 0; i + 1 < args.Length; i++)
            if (args[i] == "--open") return args[i + 1];
        return null;
    }
}
