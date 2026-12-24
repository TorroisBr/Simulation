using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Dungeon.Core;
using Dungeon.ProjectFiles;

namespace Dungeon.Studio;

internal enum ReplaceProjectChoice
{
    Save,
    Discard,
    Cancel
}

internal interface IProjectFilePicker
{
    Task<string?> PickOpenPathAsync();
    Task<string?> PickSavePathAsync(string suggestedFileName);
}

internal interface IUnsavedChangesPrompt
{
    Task<ReplaceProjectChoice> ConfirmReplaceAsync();
}

internal interface IEditorActionPrompt
{
    Task<bool> ConfirmDeleteRoomAsync(string roomLabel, int incidentConnectionCount);
}

internal enum EditorMapTool
{
    Select,
    CreateRoom,
    MoveRoom,
    ResizeRoom,
    EditVertices,
    ConnectRooms,
    EditCorridor,
    EditSpline
}

internal sealed record SelectionOption(string Id, string Label)
{
    public override string ToString() => Label;
}

internal enum DungeonDirectoryEntityKind
{
    Room,
    Passage
}

internal sealed record DungeonDirectoryEntry(
    DungeonDirectoryEntityKind Kind,
    string Id,
    string Label,
    string AccessibleName);

internal sealed record EditorMapToolOption(EditorMapTool Tool, string Label, string Glyph, string Description)
{
    public override string ToString() => Label;
}

internal sealed class StudioViewModel : INotifyPropertyChanged
{
    private readonly ProjectJsonCodec _codec;
    private readonly StudioProjectService _projects;
    private readonly EditorSession _session;
    private readonly LoadedCorePack? _pack;
    private readonly IProjectFilePicker _filePicker;
    private readonly IUnsavedChangesPrompt _unsavedChangesPrompt;
    private readonly IEditorActionPrompt _editorActionPrompt;
    private readonly IRecentProjectsStore _recentProjectsStore;
    private string _seed = "42";
    private DungeonGenerationProfile _generationProfile = DungeonGenerationProfile.Branching;
    private string _labelText = string.Empty;
    private string _statusText = "Enter a seed and choose Generate.";
    private string _authoringGeometryStatus = "Validation unavailable until a dungeon is open.";
    private string _authoringGeometryDetails = string.Empty;
    private bool _statusIsError;
    private IReadOnlyList<Diagnostic> _statusDiagnostics = Array.Empty<Diagnostic>();
    private string _projectText = "No project open";
    private string _roomInspectorText = "Select a room on the map.";
    private string? _projectPath;
    private string? _diskBaselineDigest;
    private string? _selectedRoomId;
    private string? _selectedPassageId;
    private string? _selectedPassageGeometryModeOverride;
    private string? _selectedEntryReplacementRoomId;
    private string? _selectedExitReplacementRoomId;
    private string? _connectionStartRoomId;
    private string _passageCorridorVertices = string.Empty;
    private string _passageRoomADoor = string.Empty;
    private string _passageRoomBDoor = string.Empty;
    private string _passageRouteBends = string.Empty;
    private string _roomRectangleX = string.Empty;
    private string _roomRectangleY = string.Empty;
    private string _roomRectangleWidth = string.Empty;
    private string _roomRectangleHeight = string.Empty;
    private EditorMapTool _mapTool;
    private IReadOnlyList<SelectionOption> _roomConnectionOptions = Array.Empty<SelectionOption>();
    private IReadOnlyList<SelectionOption> _entryReplacementOptions = Array.Empty<SelectionOption>();
    private IReadOnlyList<SelectionOption> _exitReplacementOptions = Array.Empty<SelectionOption>();
    private IReadOnlyList<RecentProjectEntry> _recentProjects = Array.Empty<RecentProjectEntry>();
    private ProjectCompatibility? _compatibility;
    private DungeonDocument? _document;
    private MapScene? _scene;

    public StudioViewModel(LoadedCorePack? pack, IProjectFilePicker filePicker,
        IUnsavedChangesPrompt unsavedChangesPrompt, ProjectJsonCodec? codec = null, string? packLoadError = null,
        IEditorActionPrompt? editorActionPrompt = null, IRecentProjectsStore? recentProjectsStore = null)
    {
        _pack = pack;
        _filePicker = filePicker ?? throw new ArgumentNullException(nameof(filePicker));
        _unsavedChangesPrompt = unsavedChangesPrompt ?? throw new ArgumentNullException(nameof(unsavedChangesPrompt));
        _editorActionPrompt = editorActionPrompt ?? new CancelingEditorActionPrompt();
        _recentProjectsStore = recentProjectsStore ?? new JsonRecentProjectsStore();
        _recentProjects = _recentProjectsStore.Load();
        _codec = codec ?? new ProjectJsonCodec();
        _projects = new StudioProjectService(_codec);
        _session = new EditorSession(_codec);

        OpenCommand = new AsyncCommand(OpenAsync);
        NewBlankCommand = new AsyncCommand(NewBlankAsync);
        CloseDocumentCommand = new AsyncCommand(CloseDocumentAsync, () => HasDocument);
        SaveCommand = new AsyncCommand(() => SaveAsync(saveAs: false), () => HasDocument);
        SaveAsCommand = new AsyncCommand(() => SaveAsync(saveAs: true), () => HasDocument);
        GenerateCommand = new AsyncCommand(GenerateAsync, () => CanGenerate);
        RegenerateCommand = new AsyncCommand(RegenerateAsync, () => CanRegenerate);
        UndoCommand = new Command(Undo, () => CanUndo);
        RedoCommand = new Command(Redo, () => CanRedo);
        ApplyLabelCommand = new Command(() => ApplyLabel(clear: false), () => CanEditLabel);
        UseContentLabelCommand = new Command(() => ApplyLabel(clear: true), () => CanEditLabel);
        ApplyRoomRectangleCommand = new Command(ApplySelectedRoomRectangle, () => CanEditSelectedRoomRectangle);
        DeleteSelectedRoomCommand = new AsyncCommand(DeleteSelectedRoomAsync, () => CanDeleteSelectedRoom);
        DeleteSelectedPassageCommand = new Command(DeleteSelectedPassage, () => CanDeleteSelectedPassage);
        AddParallelPassageCommand = new Command(AddParallelPassage, () => CanAddParallelPassage);
        ApplyPassageGeometryCommand = new Command(ApplySelectedPassageGeometry, () => CanEditSelectedPassageGeometry);
        ApplyPassageRouteCommand = new Command(ApplySelectedPassageRoute, () => CanEditSelectedOrthogonalPath);
        PreviewPassageRouteCommand = new Command(PreviewSelectedPassageRoute, () => CanEditSelectedOrthogonalPath);
        SetRoomEntranceCommand = new Command(() => SetSelectedRoomRole(RoomRole.Entrance), () => CanEditLabel);
        SetRoomExitCommand = new Command(() => SetSelectedRoomRole(RoomRole.Exit), () => CanEditLabel);
        ClearRoomRoleCommand = new Command(() => SetSelectedRoomRole(RoomRole.Room), () => CanEditLabel);

        if (_pack == null)
        {
            var details = string.IsNullOrWhiteSpace(packLoadError) ? string.Empty : " " + packLoadError;
            SetStatus("The bundled content pack could not be loaded. Opened projects remain available, but generation is disabled." + details, error: true);
        }
        RefreshState();
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action<MapScene?, string?, string?, bool>? SceneUpdated;
    public event Action<string?, string?, bool>? SelectionUpdated;
    public event Action<GeometryDragPreview?>? GeometryCommandPreviewChanged;

    public ICommand OpenCommand { get; }
    public ICommand NewBlankCommand { get; }
    public ICommand CloseDocumentCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand SaveAsCommand { get; }
    public ICommand GenerateCommand { get; }
    public ICommand RegenerateCommand { get; }
    public ICommand UndoCommand { get; }
    public ICommand RedoCommand { get; }
    public ICommand ApplyLabelCommand { get; }
    public ICommand UseContentLabelCommand { get; }
    public ICommand ApplyRoomRectangleCommand { get; }
    public ICommand DeleteSelectedRoomCommand { get; }
    public ICommand DeleteSelectedPassageCommand { get; }
    public ICommand AddParallelPassageCommand { get; }
    public ICommand ApplyPassageGeometryCommand { get; }
    public ICommand ApplyPassageRouteCommand { get; }
    public ICommand PreviewPassageRouteCommand { get; }
    public ICommand SetRoomEntranceCommand { get; }
    public ICommand SetRoomExitCommand { get; }
    public ICommand ClearRoomRoleCommand { get; }

    public string Seed
    {
        get => _seed;
        set
        {
            if (_seed == value) return;
            _seed = value;
            OnPropertyChanged();
        }
    }

    public DungeonGenerationProfile GenerationProfile
    {
        get => _generationProfile;
        set
        {
            if (_generationProfile == value) return;
            if (value is not DungeonGenerationProfile.Comb and not DungeonGenerationProfile.Branching
                and not DungeonGenerationProfile.Looped and not DungeonGenerationProfile.Crypt)
                throw new ArgumentOutOfRangeException(nameof(value));
            _generationProfile = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(GenerationProfileDescription));
        }
    }
    public string GenerationProfileDescription => DescribeGenerationProfile(GenerationProfile);
    internal static string DescribeGenerationProfile(DungeonGenerationProfile profile) => profile switch
    {
        DungeonGenerationProfile.Comb => "An original comb-like layout with a main route and side branches.",
        DungeonGenerationProfile.Branching => "A connected branching layout with multiple paths and no graph cycles.",
        DungeonGenerationProfile.Looped => "A branching layout with one extra connection for an alternative route.",
        DungeonGenerationProfile.Crypt => "A purpose-driven crypt with a processional route through its mandatory Burial Chamber and optional side vaults.",
        _ => string.Empty
    };

    public string LabelText
    {
        get => _labelText;
        set
        {
            if (_labelText == value) return;
            _labelText = value;
            OnPropertyChanged();
        }
    }

    public string StatusText => _statusText;
    public bool StatusIsError => _statusIsError;
    public bool HasTechnicalDetails => _statusDiagnostics.Count > 0;
    public IReadOnlyList<Diagnostic> StatusDiagnostics => _statusDiagnostics;
    public string TechnicalDetailsText => string.Join(Environment.NewLine, _statusDiagnostics.Select(diagnostic =>
        diagnostic.Code + (string.IsNullOrWhiteSpace(diagnostic.Path) ? string.Empty : " | " + diagnostic.Path)
        + " | " + diagnostic.Message));
    public string ProjectText => _projectText;
    public string RoomInspectorText => _roomInspectorText;
    public bool HasSelectedRoom => _document?.Rooms.Any(room => room.Id == _selectedRoomId) == true;
    public bool HasSelectedPassage => _document?.Connections.Any(connection => connection.Id == _selectedPassageId) == true;
    public bool CanEditSelectedRoomRectangle => _document?.Rooms.FirstOrDefault(room => room.Id == _selectedRoomId) is { } room
        && TryGetAxisAlignedRectangle(room.Polygon, out _, out _, out _, out _);
    public IReadOnlyList<SelectionOption> RoomConnectionOptions => _roomConnectionOptions;
    public string RoomRectangleX
    {
        get => _roomRectangleX;
        set { if (_roomRectangleX == value) return; _roomRectangleX = value; OnPropertyChanged(); }
    }
    public string RoomRectangleY
    {
        get => _roomRectangleY;
        set { if (_roomRectangleY == value) return; _roomRectangleY = value; OnPropertyChanged(); }
    }
    public string RoomRectangleWidth
    {
        get => _roomRectangleWidth;
        set { if (_roomRectangleWidth == value) return; _roomRectangleWidth = value; OnPropertyChanged(); }
    }
    public string RoomRectangleHeight
    {
        get => _roomRectangleHeight;
        set { if (_roomRectangleHeight == value) return; _roomRectangleHeight = value; OnPropertyChanged(); }
    }
    public string WindowTitle
    {
        get
        {
            if (_document == null) return "Dungeon Studio";
            var fileName = _projectPath == null ? "Untitled" : Path.GetFileName(_projectPath);
            if (_projectPath != null && fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                fileName = fileName[..^5];
            return "Dungeon Studio — " + fileName + (IsDirty ? " *" : string.Empty);
        }
    }
    public bool HasDocument => _document != null;
    internal IReadOnlyList<DungeonDirectoryEntry> RoomDirectoryEntries => BuildRoomDirectoryEntries();
    internal IReadOnlyList<DungeonDirectoryEntry> PassageDirectoryEntries => BuildPassageDirectoryEntries();
    public bool IsDirty => _session.Snapshot.IsDirty;
    public bool CanGenerate => _pack != null;
    public bool CanSave => HasDocument;
    public bool CanRegenerate => HasDocument && _document?.SchemaVersion != 6 && _pack != null && _compatibility?.CanRegenerate == true;
    public bool CanUndo => _session.Snapshot.CanUndo;
    public bool CanRedo => _session.Snapshot.CanRedo;
    public bool CanEditLabel => _document?.Rooms.Any(room => room.Id == _selectedRoomId) == true;
    public bool CanDeleteSelectedRoom => _document != null && CanEditLabel
        && (_document.DocumentState == DungeonDocumentState.Draft || _document.Rooms.Count > 2);
    public bool CanDeleteSelectedPassage => _document?.Connections.Any(connection => connection.Id == _selectedPassageId) == true;
    public bool CanAddParallelPassage => CanDeleteSelectedPassage;
    public bool CanPromoteAuthoringDraft => _document?.SchemaVersion == 5
        && _document.DocumentState == DungeonDocumentState.Draft;
    public string AuthoringGeometryStatus => _authoringGeometryStatus;
    public string AuthoringGeometryDetails => _authoringGeometryDetails;
    public bool CanEditSelectedPassage => CanDeleteSelectedPassage;
    public bool CanEditSelectedPassageGeometry => CanEditSelectedPassage
        && _document?.Corridors.FirstOrDefault(corridor => corridor.ConnectionId == _selectedPassageId)?.Route.Mode != CorridorRouteMode.Spline;
    public bool CanEditSelectedOrthogonalPath => CanEditSelectedPassageGeometry;
    public bool CanEditSelectedCorridorPath => CanEditSelectedPassageGeometry;
    public bool CanEditSelectedSplineRoute => _document?.Corridors
        .FirstOrDefault(corridor => corridor.ConnectionId == _selectedPassageId)?.Route.Mode == CorridorRouteMode.Spline;
    public bool CanAddSelectedSplineAnchor
    {
        get
        {
            var route = _document?.Corridors.FirstOrDefault(corridor => corridor.ConnectionId == _selectedPassageId)?.Route;
            return route?.Mode == CorridorRouteMode.Spline && route.SplineSegments.Count < DocumentLimits.MaxSplineSpans;
        }
    }
    public string SelectedPassageGeometryMode
    {
        get
        {
            if (_selectedPassageGeometryModeOverride != null) return _selectedPassageGeometryModeOverride;
            var route = _document?.Corridors.FirstOrDefault(corridor => corridor.ConnectionId == _selectedPassageId)?.Route;
            if (route == null) return "Spline";
            if (route.Mode == CorridorRouteMode.Spline) return "Spline";
            return route.Mode == CorridorRouteMode.Manual && route.Bends.Count == 0 ? "Straight" : "Orthogonal";
        }
    }
    public bool SelectedRoomIsEntrance => _document?.Rooms.FirstOrDefault(room => room.Id == _selectedRoomId)?.Role == RoomRole.Entrance;
    public bool SelectedRoomIsExit => _document?.Rooms.FirstOrDefault(room => room.Id == _selectedRoomId)?.Role == RoomRole.Exit;
    public string? SelectedRoomId => _selectedRoomId;
    public string? SelectedPassageId
    {
        get => _selectedPassageId;
        set => SetSelectedPassageId(value, reveal: false);
    }
    public string? SelectedEntryReplacementRoomId
    {
        get => _selectedEntryReplacementRoomId;
        set { if (_selectedEntryReplacementRoomId == value) return; _selectedEntryReplacementRoomId = value; OnPropertyChanged(); }
    }
    public string? SelectedExitReplacementRoomId
    {
        get => _selectedExitReplacementRoomId;
        set { if (_selectedExitReplacementRoomId == value) return; _selectedExitReplacementRoomId = value; OnPropertyChanged(); }
    }
    public EditorMapTool MapTool
    {
        get => _mapTool;
        set
        {
            if (value == EditorMapTool.EditSpline && !CanEditSelectedSplineRoute)
                value = EditorMapTool.Select;
            if (_mapTool == value) return;
            _mapTool = value;
            _connectionStartRoomId = null;
            OnPropertyChanged();
            OnPropertyChanged(nameof(MapToolHint));
            SetStatus(MapToolHint);
        }
    }
    public string MapToolHint => _mapTool switch
    {
        EditorMapTool.CreateRoom => "Drag empty map space to create a room. Click an existing room to select it. Middle-drag pans; wheel zooms.",
        EditorMapTool.MoveRoom => "Drag a room to move it; click another room to select it. Middle-drag pans; wheel zooms.",
        EditorMapTool.EditVertices => "Drag a selected room vertex. Select a passage, then drag an orange portal handle toward another room wall to preview a validated route. Middle-drag pans.",
        EditorMapTool.EditCorridor => "Drag an orthogonal corridor route handle to reshape the passage. Middle-drag pans; wheel zooms.",
        EditorMapTool.EditSpline => "Click an anchor to select it, then drag anchors or tangent handles. Portal endpoints stay fixed. Middle-drag pans.",
        EditorMapTool.ResizeRoom => "Drag a selected rectangular room corner. Click another room to select it. Middle-drag pans; wheel zooms.",
        EditorMapTool.ConnectRooms => _connectionStartRoomId == null
            ? "Choose the first room to connect. Each click also selects that room. Middle-drag pans; wheel zooms."
            : "Choose a second room to create a physical passage. Each click also selects that room. Middle-drag pans; wheel zooms.",
        _ => "Click a room or corridor to select it. Click a passage door to select its passage. Middle-drag pans; wheel zooms."
    };
    public IReadOnlyList<SelectionOption> EntryReplacementOptions => _entryReplacementOptions;
    public IReadOnlyList<SelectionOption> ExitReplacementOptions => _exitReplacementOptions;
    public IReadOnlyList<RecentProjectEntry> RecentProjects => _recentProjects;
    public string PassageCorridorVertices
    {
        get => _passageCorridorVertices;
        set { if (_passageCorridorVertices == value) return; _passageCorridorVertices = value; OnPropertyChanged(); }
    }
    public string PassageRoomADoor
    {
        get => _passageRoomADoor;
        set { if (_passageRoomADoor == value) return; _passageRoomADoor = value; OnPropertyChanged(); }
    }
    public string PassageRoomBDoor
    {
        get => _passageRoomBDoor;
        set { if (_passageRoomBDoor == value) return; _passageRoomBDoor = value; OnPropertyChanged(); }
    }
    public string PassageRouteBends
    {
        get => _passageRouteBends;
        set { if (_passageRouteBends == value) return; _passageRouteBends = value; OnPropertyChanged(); }
    }
    public string PassageInspectorText { get; private set; } = "Select a room or passage on the map to inspect it. Select a connected passage from a room's Connected Passages list.";
    public string PassageRoomADoorLabel { get; private set; } = "From room door";
    public string PassageRoomBDoorLabel { get; private set; } = "To room door";
    public MapScene? Scene => _scene;
    internal DungeonDocument? Document => _document;
    internal string? ProjectPath => _projectPath;

    public async Task OpenAsync()
    {
        if (!await ConfirmReplaceIfDirtyAsync()) return;
        try
        {
            var path = await _filePicker.PickOpenPathAsync();
            if (path == null) return;
            await OpenPathAsync(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            SetStatus("Open failed; the current project is unchanged. " + ex.Message, error: true);
        }
    }

    public async Task OpenRecentPathAsync(string path)
    {
        if (!File.Exists(path))
        {
            ReloadRecentProjects();
            SetStatus("That recent project is no longer available. The current project was not changed.", error: true);
            return;
        }
        if (!await ConfirmReplaceIfDirtyAsync()) return;
        await OpenPathAsync(path);
    }

    public void ClearRecentProjects()
    {
        _recentProjectsStore.Clear();
        ReloadRecentProjects();
    }

    private bool RequireAuthoredDocumentClose()
    {
        if (_document?.SchemaVersion != 6) return false;
        SetStatus("Save and close this authored project before starting a separate project.", error: true);
        return true;
    }

    public async Task CloseDocumentAsync()
    {
        if (!await ConfirmReplaceIfDirtyAsync()) return;
        var result = _session.Close(_session.Snapshot.Revision);
        if (!result.Success) return;
        _projectPath = null; _diskBaselineDigest = null; _compatibility = null;
        _selectedRoomId = null; _selectedPassageId = null;
        RefreshState(fit: true);
        SetStatus("Project closed.");
    }

    public async Task NewBlankAsync()
    {
        if (RequireAuthoredDocumentClose() || !await ConfirmReplaceIfDirtyAsync()) return;
        var document = _projects.CreateBlank();
        var result = _session.Replace(_session.Snapshot.Revision, document, asSaved: false);
        if (!result.Success)
        {
            SetStatus("A blank project could not be created. The current project is unchanged.", error: true);
            return;
        }
        _projectPath = null;
        _diskBaselineDigest = null;
        _compatibility = new ProjectCompatibility(false, "Manual project; regeneration is unavailable.");
        _selectedRoomId = null;
        _selectedPassageId = null;
        _selectedEntryReplacementRoomId = null;
        _selectedExitReplacementRoomId = null;
        MapTool = EditorMapTool.Select;
        RefreshState(fit: true);
        SetStatus("Blank draft created. Draw rooms on the map, then save the project.");
    }

    public Task OpenPathAsync(string path)
    {
        try
        {
            var bytes = AtomicProjectFileStore.ReadCapped(path);
            var loaded = _projects.ReadForAuthoring(bytes);
            if (!loaded.Success || loaded.Value == null)
            {
                SetStatus(string.Join(Environment.NewLine, loaded.Diagnostics), error: true);
                return Task.CompletedTask;
            }
            var result = _session.ReplaceForAuthoring(_session.Snapshot.Revision, loaded.Value, asSaved: true);
            if (!result.Success)
            {
                SetStatus(string.Join(Environment.NewLine, result.Diagnostics), error: true);
                return Task.CompletedTask;
            }
            _projectPath = Path.GetFullPath(path);
            _diskBaselineDigest = DeterministicEncoding.Hex(DeterministicEncoding.HashRaw(bytes));
            _compatibility = _projects.AssessCompatibility(loaded.Value, _pack);
            _selectedRoomId = null;
            _selectedPassageId = null;
            _selectedEntryReplacementRoomId = null;
            _selectedExitReplacementRoomId = null;
            Seed = loaded.Value.Origin.Seed.ToString(CultureInfo.InvariantCulture);
            if (string.Equals(loaded.Value.Origin.GeneratorId, DungeonCombGenerator.GeneratorId, StringComparison.Ordinal)
                && loaded.Value.Origin.GeneratorVersion == DungeonCombGenerator.GeneratorVersion)
                GenerationProfile = DungeonGenerationProfile.Comb;
            else if (CryptDungeonGenerator.TryGetProfile(loaded.Value.Origin.GeneratorId,
                loaded.Value.Origin.GeneratorVersion, out var cryptProfile))
                GenerationProfile = cryptProfile;
            else if (SpatialNetworkDungeonGenerator.TryGetProfile(loaded.Value.Origin.GeneratorId,
                loaded.Value.Origin.GeneratorVersion, out var loadedProfile)
                || NetworkDungeonGenerator.TryGetProfile(loaded.Value.Origin.GeneratorId,
                    loaded.Value.Origin.GeneratorVersion, out loadedProfile))
                GenerationProfile = loadedProfile;
            RecordProjectActivity(_projectPath);
            RefreshState(fit: true);
            SetStatus(_compatibility.Message, error: !_compatibility.CanRegenerate
                && !string.Equals(loaded.Value.Origin.GeneratorId, "studio.manual", StringComparison.Ordinal));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            SetStatus("Open failed; the current project is unchanged. " + ex.Message, error: true);
        }
        return Task.CompletedTask;
    }

    public async Task GenerateAsync()
    {
        if (RequireAuthoredDocumentClose()) return;
        if (_pack == null)
        {
            SetStatus("The built-in content pack is unavailable.", error: true);
            return;
        }
        if (!long.TryParse(Seed, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var seed))
        {
            SetStatus("Seed must be a signed 64-bit decimal integer.", error: true);
            return;
        }
        if (!await ConfirmReplaceIfDirtyAsync()) return;
        var generated = GenerationProfile switch
        {
            DungeonGenerationProfile.Comb => _projects.Generate(seed, _pack),
            DungeonGenerationProfile.Crypt => _projects.GenerateCrypt(seed, _pack),
            _ => _projects.GenerateSpatial(seed, _pack, GenerationProfile)
        };
        if (!generated.Success || generated.Value == null)
        {
            SetStatus(string.Join(Environment.NewLine, generated.Diagnostics), error: true);
            return;
        }
        var result = _session.Replace(_session.Snapshot.Revision, generated.Value, asSaved: false);
        if (!result.Success)
        {
            SetStatus(string.Join(Environment.NewLine, result.Diagnostics), error: true);
            return;
        }
        _projectPath = null;
        _diskBaselineDigest = null;
        _compatibility = new ProjectCompatibility(true, "Generated with the bundled core pack.");
        _selectedRoomId = null;
        _selectedPassageId = null;
        _selectedEntryReplacementRoomId = null;
        _selectedExitReplacementRoomId = null;
        RefreshState(fit: true);
        SetStatus("Generated " + GenerationProfile + " seed " + seed.ToString(CultureInfo.InvariantCulture) + " with "
            + generated.Value.Rooms.Count + " rooms and " + generated.Value.Connections.Count + " connected passages.");
    }

    public async Task RegenerateAsync()
    {
        var current = _session.Snapshot.Document;
        if (current == null || _pack == null)
        {
            SetStatus("No compatible project is available to regenerate.", error: true);
            return;
        }
        if (current.SchemaVersion == 6)
        {
            SetStatus("Save and close this authored project before generating a separate project.", error: true);
            return;
        }
        if (_compatibility?.CanRegenerate != true)
        {
            SetStatus(_compatibility?.Message ?? "Regeneration is unavailable.", error: true);
            return;
        }
        if (!await ConfirmReplaceIfDirtyAsync()) return;
        var regenerated = _projects.Regenerate(current, _pack);
        if (!regenerated.Success || regenerated.Value == null)
        {
            SetStatus(string.Join(Environment.NewLine, regenerated.Diagnostics), error: true);
            return;
        }
        var result = _session.ReplacePreservingSave(_session.Snapshot.Revision, regenerated.Value);
        if (!result.Success)
        {
            SetStatus(string.Join(Environment.NewLine, result.Diagnostics), error: true);
            return;
        }
        _selectedRoomId = null;
        _selectedPassageId = null;
        _selectedEntryReplacementRoomId = null;
        _selectedExitReplacementRoomId = null;
        if (string.Equals(regenerated.Value.Origin.GeneratorId, DungeonCombGenerator.GeneratorId, StringComparison.Ordinal)
            && regenerated.Value.Origin.GeneratorVersion == DungeonCombGenerator.GeneratorVersion)
            GenerationProfile = DungeonGenerationProfile.Comb;
        else if (CryptDungeonGenerator.TryGetProfile(regenerated.Value.Origin.GeneratorId,
            regenerated.Value.Origin.GeneratorVersion, out var regeneratedCryptProfile))
            GenerationProfile = regeneratedCryptProfile;
        else if (SpatialNetworkDungeonGenerator.TryGetProfile(regenerated.Value.Origin.GeneratorId,
            regenerated.Value.Origin.GeneratorVersion, out var regeneratedProfile)
            || NetworkDungeonGenerator.TryGetProfile(regenerated.Value.Origin.GeneratorId,
                regenerated.Value.Origin.GeneratorVersion, out regeneratedProfile))
            GenerationProfile = regeneratedProfile;
        RefreshState(fit: true);
        SetStatus("Regenerated seed " + regenerated.Value.Origin.Seed.ToString(CultureInfo.InvariantCulture) + ". Save to update the associated file.");
    }

    public async Task SaveAsync(bool saveAs)
    {
        var document = _session.Snapshot.Document;
        if (document == null)
        {
            SetStatus("Generate or open a dungeon before saving.", error: true);
            return;
        }
        try
        {
            var destination = _projectPath;
            var explicitOverwrite = saveAs || destination == null;
            if (explicitOverwrite)
            {
                destination = await _filePicker.PickSavePathAsync("Dungeon.dungeon.json");
                if (destination == null) return;
            }
            if (destination == null) return;
            var bytes = _projects.SaveAuthoringBytes(document);
            var save = AtomicProjectFileStore.SaveAuthoring(destination, bytes, explicitOverwrite ? null : _diskBaselineDigest,
                explicitOverwrite, _codec);
            if (!save.Success || save.Value == null)
            {
                SetStatus(string.Join(Environment.NewLine, save.Diagnostics), error: true);
                return;
            }
            _projectPath = Path.GetFullPath(destination);
            _diskBaselineDigest = save.Value;
            _session.MarkSaved(document);
            RecordProjectActivity(_projectPath);
            RefreshState();
            SetStatus("Saved " + Path.GetFileName(_projectPath) + " • " + save.Value.Substring(0, 12));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            SetStatus("Save failed; the previous file and current editor state were retained. " + ex.Message, error: true);
        }
    }

    public Task<bool> ConfirmCloseAsync() => ConfirmReplaceIfDirtyAsync();

    public void SelectRoom(string? roomId)
        => SelectRoom(roomId, reveal: false);

    private void SelectRoom(string? roomId, bool reveal)
    {
        if (_selectedRoomId != roomId)
        {
            _selectedEntryReplacementRoomId = null;
            _selectedExitReplacementRoomId = null;
        }
        _selectedRoomId = roomId;
        _selectedPassageId = null;
        if (_mapTool == EditorMapTool.EditSpline) MapTool = EditorMapTool.Select;
        RefreshState(selectionOnly: true, revealSelection: reveal);
    }

    private void SetSelectedPassageId(string? value, bool reveal)
    {
        if (_selectedPassageId == value && (value == null || _selectedRoomId == null))
        {
            if (reveal && value != null)
                SelectionUpdated?.Invoke(_selectedRoomId, _selectedPassageId, true);
            return;
        }
        _selectedPassageGeometryModeOverride = null;
        if (value != null)
        {
            _selectedRoomId = null;
            _selectedEntryReplacementRoomId = null;
            _selectedExitReplacementRoomId = null;
        }
        _selectedPassageId = value;
        if (_mapTool == EditorMapTool.EditSpline && !CanEditSelectedSplineRoute)
            MapTool = EditorMapTool.Select;
        RefreshState(selectionOnly: true, revealSelection: reveal);
    }

    internal void SelectDirectoryEntry(DungeonDirectoryEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (_document == null) return;
        if (entry.Kind == DungeonDirectoryEntityKind.Room
            && _document.Rooms.Any(room => room.Id == entry.Id))
            SelectRoom(entry.Id, reveal: true);
        else if (entry.Kind == DungeonDirectoryEntityKind.Passage
            && _document.Connections.Any(connection => connection.Id == entry.Id))
            SetSelectedPassageId(entry.Id, reveal: true);
    }

    internal void HandleMapPassageClick(string passageId) => SelectedPassageId = passageId;

    internal void HandleMapRoomClick(string? roomId)
    {
        SelectRoom(roomId);
        if (roomId == null || _mapTool != EditorMapTool.ConnectRooms) return;
        if (_connectionStartRoomId == null)
        {
            _connectionStartRoomId = roomId;
            OnPropertyChanged(nameof(MapToolHint));
            SetStatus("First room selected. Choose the second room.");
            return;
        }
        var first = _connectionStartRoomId;
        _connectionStartRoomId = null;
        OnPropertyChanged(nameof(MapToolHint));
        ConnectRoomsFromCanvas(first, roomId);
    }

    internal void CreateRoomFromCanvas(PointCm start, PointCm end)
    {
        var minX = Math.Min(start.X, end.X);
        var minY = Math.Min(start.Y, end.Y);
        var width = Math.Abs((long)end.X - start.X);
        var height = Math.Abs((long)end.Y - start.Y);
        if (width > int.MaxValue || height > int.MaxValue)
        {
            SetStatus("Room bounds exceed the supported coordinate range.", error: true);
            return;
        }
        try
        {
            var command = new CreateRoomCommand(new PolygonCm(new[]
            {
                new PointCm(minX, minY), new PointCm(checked(minX + (int)width), minY),
                new PointCm(checked(minX + (int)width), checked(minY + (int)height)),
                new PointCm(minX, checked(minY + (int)height))
            }));
            if (ApplyEditingCommand(command, "Room created. The disconnected layout is saved as a draft until all rooms are connected."))
            {
                _selectedRoomId = command.RoomId;
                RefreshState();
            }
        }
        catch (OverflowException)
        {
            SetStatus("Room bounds exceed the supported coordinate range.", error: true);
        }
    }

    internal void MoveRoomFromCanvas(string roomId, int deltaX, int deltaY) =>
        ApplyEditingCommand(new MoveRoomCommand(roomId, deltaX, deltaY), "Room moved and its physical passages were validated.");

    private void ApplySelectedRoomRectangle()
    {
        var room = _document?.Rooms.FirstOrDefault(item => item.Id == _selectedRoomId);
        if (room == null || !TryGetAxisAlignedRectangle(room.Polygon, out _, out _, out _, out _)) return;
        if (!int.TryParse(RoomRectangleX, NumberStyles.Integer, CultureInfo.InvariantCulture, out var x)
            || !int.TryParse(RoomRectangleY, NumberStyles.Integer, CultureInfo.InvariantCulture, out var y)
            || !int.TryParse(RoomRectangleWidth, NumberStyles.Integer, CultureInfo.InvariantCulture, out var width)
            || !int.TryParse(RoomRectangleHeight, NumberStyles.Integer, CultureInfo.InvariantCulture, out var height)
            || width <= 0 || height <= 0)
        {
            SetStatus("Rectangle position and dimensions must be integer centimeters, with positive width and height. The room is unchanged.", error: true);
            return;
        }

        try
        {
            var maxX = checked(x + width);
            var maxY = checked(y + height);
            var polygon = new PolygonCm(new[]
            {
                new PointCm(x, y), new PointCm(maxX, y), new PointCm(maxX, maxY), new PointCm(x, maxY)
            });
            ApplyEditingCommand(new ResizeRoomCommand(room.Id, polygon),
                "Room rectangle updated and dependent passages were validated.");
        }
        catch (OverflowException)
        {
            SetStatus("Rectangle position and dimensions exceed the supported coordinate range. The room is unchanged.", error: true);
        }
    }

    internal GeometryDragPreview? PreviewGeometryEditFromCanvas(EditorCommand command)
    {
        var document = _session.Snapshot.Document;
        if (document == null) return null;
        if (IsSplineAuthoringCommand(command))
        {
            var result = EditorCommandPreview.ApplyForAuthoring(document, command);
            if (!result.Success || result.Value == null)
                return new GeometryDragPreview(_session.Snapshot.Revision, null, document, DungeonSceneBuilder.Build(document),
                    false, true, false, false, "Spline edit rejected; the document is unchanged. "
                        + string.Join(" ", result.Diagnostics.Select(item => item.Message)), result.Diagnostics);
            var noOp = _codec.WriteForEditor(result.Value).SequenceEqual(_codec.WriteForEditor(document));
            return new GeometryDragPreview(_session.Snapshot.Revision, noOp ? null : command, result.Value,
                DungeonSceneBuilder.Build(result.Value), false, false, noOp, true,
                "Spline preview updated. Manual editing remains available; validate when ready.", Array.Empty<Diagnostic>());
        }
        return GeometryDragResolver.Resolve(document, _session.Snapshot.Revision, command);
    }

    internal void CommitGeometryEditFromCanvas(GeometryDragPreview preview)
    {
        if (_session.Snapshot.Revision != preview.BaseRevision)
        {
            SetStatus("The map changed before the drag completed. The gesture was canceled.", error: true);
            return;
        }
        if (preview.IsNoOp)
        {
            SetStatus(preview.Message);
            return;
        }
        if (preview.IsBlocked || preview.Command == null)
        {
            SetStatus(preview.Message, error: true, diagnostics: preview.Diagnostics);
            return;
        }
        var message = preview.Message.StartsWith("A wider spline route repair", StringComparison.Ordinal)
            ? "Portal moved with a wider spline route repair. Distant spline controls may have changed; Undo restores the previous route."
            : IsSplineAuthoringCommand(preview.Command)
            ? "Spline edit committed. Continue editing, or validate when ready."
            : preview.IsConstrained
            ? "Geometry limit reached; the closest valid edit was committed."
            : "Geometry edit committed.";
        if (preview.PassageGeometryChanged)
            message += " Attached passage geometry shown in the preview was updated.";
        ApplyEditingCommand(preview.Command, message);
    }

    internal void InsertSplineAnchorFromCanvas(string connectionId, int spanIndex)
    {
        if (connectionId != _selectedPassageId) return;
        ApplyEditingCommand(new InsertSplineAnchorCommand(connectionId, spanIndex),
            "Spline control point added. Undo restores the previous curve.");
    }

    internal void DeleteSplineAnchorFromCanvas(string connectionId, int anchorIndex)
    {
        if (connectionId != _selectedPassageId) return;
        ApplyEditingCommand(new DeleteSplineAnchorCommand(connectionId, anchorIndex),
            "Spline control point removed with a local refit. Undo restores the previous curve.");
    }

    internal void EditSplineCoordinate(int anchorIndex, int? spanIndex, int controlPointIndex, bool xAxis, string text)
    {
        if (_selectedPassageId == null || _document == null) return;
        if (!decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var coordinate)
            || coordinate < -DocumentLimits.MaxCoordinateCm
            || coordinate > DocumentLimits.MaxCoordinateCm)
        {
            SetStatus("Enter a supported coordinate in centimeters using whole or half-centimeter precision. The spline is unchanged.", error: true);
            return;
        }
        var halfUnits = coordinate * 2m;
        if (halfUnits != decimal.Truncate(halfUnits))
        {
            SetStatus("Enter a supported coordinate in centimeters using whole or half-centimeter precision. The spline is unchanged.", error: true);
            return;
        }
        var target = checked((int)halfUnits);
        var corridor = _document.Corridors.FirstOrDefault(item => item.ConnectionId == _selectedPassageId);
        if (corridor?.Route.Mode != CorridorRouteMode.Spline) return;
        EditorCommand command;
        if (controlPointIndex == 0)
        {
            var anchors = _scene?.SplineAnchorPoints.Where(item => item.ConnectionId == _selectedPassageId)
                .OrderBy(item => item.AnchorIndex).ToArray() ?? Array.Empty<SplineAnchorPoint>();
            if (anchorIndex <= 0 || anchorIndex >= anchors.Length - 1)
            {
                SetStatus("Portal endpoint anchors are fixed. The spline is unchanged.", error: true);
                return;
            }
            var current = xAxis ? anchors[anchorIndex].Position.X2 : anchors[anchorIndex].Position.Y2;
            command = new MoveSplineAnchorCommand(_selectedPassageId, anchorIndex,
                xAxis ? checked(target - current) : 0, xAxis ? 0 : checked(target - current));
        }
        else
        {
            if (spanIndex is not int span || span < 0 || span >= corridor.Route.SplineSegments.Count
                || controlPointIndex is not (1 or 2)) return;
            var segment = corridor.Route.SplineSegments[span];
            var point = controlPointIndex == 1 ? segment.Control1 : segment.Control2;
            var current = xAxis ? point.X2 : point.Y2;
            command = new MoveSplineControlPointCommand(_selectedPassageId, span, controlPointIndex,
                xAxis ? checked(target - current) : 0, xAxis ? 0 : checked(target - current));
        }
        ApplyEditingCommand(command, controlPointIndex == 0
            ? "Spline anchor coordinate updated."
            : "Spline tangent coordinate updated.");
    }

    public void ValidateAndPromoteAuthoringDraft()
    {
        var result = _session.ValidateAndPromoteDraft(_session.Snapshot.Revision);
        if (!result.Success)
        {
            _authoringGeometryStatus = "Validation failed — Draft remains editable.";
            _authoringGeometryDetails = string.Join(Environment.NewLine,
                result.Diagnostics.Select(item => item.Message).Distinct(StringComparer.Ordinal));
            OnPropertyChanged(nameof(AuthoringGeometryStatus));
            OnPropertyChanged(nameof(AuthoringGeometryDetails));
            SetStatus("Geometry validation did not pass. The editable Draft is unchanged.", error: true, diagnostics: result.Diagnostics);
            return;
        }
        RefreshState();
        SetStatus("Geometry is physically valid. The Draft is now simulation-ready.");
    }

    internal void MoveDoorFromCanvas(string connectionId, string doorId, int deltaX, int deltaY) =>
        ApplyEditingCommand(new MoveDoorCommand(connectionId, doorId, deltaX, deltaY),
            "Door opening moved and physical passage geometry was validated.");

    internal void MoveRoomVertexFromCanvas(string roomId, int vertexIndex, PointCm point)
    {
        var room = _document?.Rooms.FirstOrDefault(item => item.Id == roomId);
        if (room == null || vertexIndex < 0 || vertexIndex >= room.Polygon.Vertices.Count)
        {
            SetStatus("Vertex edit rejected: the selected room or vertex no longer exists. The document is unchanged.", error: true);
            return;
        }
        var vertices = room.Polygon.Vertices.ToArray();
        vertices[vertexIndex] = point;
        ApplyEditingCommand(new EditRoomVerticesCommand(roomId, new PolygonCm(vertices)),
            "Room vertex moved and dependent passages were validated.");
    }

    internal void ResizeRoomCornerFromCanvas(string roomId, int vertexIndex, PointCm point)
    {
        var room = _document?.Rooms.FirstOrDefault(item => item.Id == roomId);
        if (room == null || vertexIndex < 0 || vertexIndex >= room.Polygon.Vertices.Count)
        {
            SetStatus("Resize rejected: the selected room or corner no longer exists. The document is unchanged.", error: true);
            return;
        }
        var vertices = room.Polygon.Vertices.ToArray();
        var minX = vertices.Min(item => item.X); var maxX = vertices.Max(item => item.X);
        var minY = vertices.Min(item => item.Y); var maxY = vertices.Max(item => item.Y);
        var rectangle = vertices.Length == 4 && vertices.SequenceEqual(new[]
        {
            new PointCm(minX, minY), new PointCm(maxX, minY),
            new PointCm(maxX, maxY), new PointCm(minX, maxY)
        });
        if (!rectangle)
        {
            SetStatus("Resize handles apply to rectangular rooms. Use Edit vertices for polygon rooms.", error: true);
            return;
        }

        var nextMinX = minX; var nextMinY = minY; var nextMaxX = maxX; var nextMaxY = maxY;
        switch (vertexIndex)
        {
            case 0: nextMinX = point.X; nextMinY = point.Y; break;
            case 1: nextMaxX = point.X; nextMinY = point.Y; break;
            case 2: nextMaxX = point.X; nextMaxY = point.Y; break;
            case 3: nextMinX = point.X; nextMaxY = point.Y; break;
        }
        if (nextMinX >= nextMaxX || nextMinY >= nextMaxY)
        {
            SetStatus("A rectangle corner must remain beyond its opposite sides.", error: true);
            return;
        }
        var resized = new PolygonCm(new[]
        {
            new PointCm(nextMinX, nextMinY), new PointCm(nextMaxX, nextMinY),
            new PointCm(nextMaxX, nextMaxY), new PointCm(nextMinX, nextMaxY)
        });
        ApplyEditingCommand(new ResizeRoomCommand(roomId, resized),
            "Room resized and dependent passages were validated.");
    }

    internal void ConnectRoomsFromCanvas(string firstRoomId, string secondRoomId)
    {
        if (firstRoomId == secondRoomId)
        {
            SetStatus("Choose two different rooms to create a passage.", error: true);
            return;
        }
        var command = new CreateConnectionCommand(firstRoomId, secondRoomId, preferSpline: true);
        ApplyEditingCommand(command, "Connection and physical passage created. Select a passage on the map or in the inspector to edit it.");
    }

    private void AddParallelPassage()
    {
        var selected = _document?.Connections.FirstOrDefault(connection => connection.Id == _selectedPassageId);
        if (selected == null) return;
        var command = new CreateConnectionCommand(selected.FromRoomId, selected.ToRoomId, preferSpline: true);
        ApplyEditingCommand(command,
            "A separate passage between the selected rooms was created and physically validated. The current selection was preserved.");
    }

    private async Task DeleteSelectedRoomAsync()
    {
        var room = _document?.Rooms.FirstOrDefault(item => item.Id == _selectedRoomId);
        if (room == null || _document == null) return;
        if (_document.DocumentState == DungeonDocumentState.Validated && _document.Rooms.Count <= 2)
        {
            SetStatus("A validated dungeon must retain at least two rooms.", error: true);
            return;
        }
        if (room.Role == RoomRole.Entrance && _selectedEntryReplacementRoomId == null)
        {
            SetStatus("Choose a replacement entrance before deleting this room.", error: true);
            return;
        }
        if (room.Role == RoomRole.Exit && _selectedExitReplacementRoomId == null)
        {
            SetStatus("Choose a replacement exit before deleting this room.", error: true);
            return;
        }
        var incidentCount = _document.Connections.Count(connection =>
            connection.FromRoomId == room.Id || connection.ToRoomId == room.Id);
        if (!await _editorActionPrompt.ConfirmDeleteRoomAsync(room.DisplayLabel, incidentCount))
        {
            SetStatus("Room deletion canceled; the document was not changed.");
            return;
        }
        var result = ApplyEditingCommand(new DeleteRoomCommand(room.Id,
            room.Role == RoomRole.Entrance ? _selectedEntryReplacementRoomId : null,
            room.Role == RoomRole.Exit ? _selectedExitReplacementRoomId : null),
            "Room, incident passages and doors were deleted atomically.");
        if (result)
        {
            _selectedRoomId = null;
            _selectedPassageId = null;
            _selectedEntryReplacementRoomId = null;
            _selectedExitReplacementRoomId = null;
            RefreshState();
        }
    }

    private void DeleteSelectedPassage()
    {
        if (_selectedPassageId == null)
        {
            SetStatus("Select a passage before deleting it.");
            return;
        }
        var connectionId = _selectedPassageId;
        var remaining = Math.Max(0, (_document?.Connections.Count ?? 0) - 1);
        var remainingText = remaining == 1 ? "1 passage remains." : remaining == 0 ? "No passages remain." : $"{remaining} passages remain.";
        ApplyEditingCommand(new DeleteConnectionCommand(connectionId),
            $"Passage {connectionId} deleted. {remainingText} Undo restores it.");
    }

    private void ApplySelectedPassageGeometry()
    {
        var connection = _document?.Connections.FirstOrDefault(item => item.Id == _selectedPassageId);
        if (connection == null) return;
        try
        {
            var corridor = ParsePointList(PassageCorridorVertices, 3, DocumentLimits.MaxVerticesPerRing);
            var doorA = ParsePointList(PassageRoomADoor, 2, 2);
            var doorB = ParsePointList(PassageRoomBDoor, 2, 2);
            var command = new EditConnectionGeometryCommand(connection.Id, new PolygonCm(corridor), new[]
            {
                new DoorSegmentGeometry(connection.FromRoomId, doorA[0], doorA[1]),
                new DoorSegmentGeometry(connection.ToRoomId, doorB[0], doorB[1])
            });
            ApplyEditingCommand(command, "Passage geometry and door openings updated.");
        }
        catch (FormatException exception)
        {
            SetStatus(exception.Message, error: true);
        }
    }

    private void ApplySelectedPassageRoute()
    {
        var connection = _document?.Connections.FirstOrDefault(item => item.Id == _selectedPassageId);
        if (connection == null) return;
        try
        {
            var bends = ParsePointList(PassageRouteBends, 0, CorridorRouteGeometry.MaximumBends);
            if (ApplyEditingCommand(new SetCorridorRouteCommand(connection.Id, bends), "Validated corridor path committed. Use Undo or Redo to review the edit."))
                GeometryCommandPreviewChanged?.Invoke(null);
        }
        catch (FormatException exception)
        {
            SetStatus(exception.Message, error: true);
        }
    }

    private void PreviewSelectedPassageRoute()
    {
        var connection = _document?.Connections.FirstOrDefault(item => item.Id == _selectedPassageId);
        if (connection == null || _document == null) return;
        try
        {
            var bends = ParsePointList(PassageRouteBends, 0, CorridorRouteGeometry.MaximumBends);
            var command = new SetCorridorRouteCommand(connection.Id, bends);
            var result = EditorCommandPreview.Apply(_document, command);
            if (!result.Success || result.Value == null)
            {
                SetDiagnosticStatus(command, result.Diagnostics);
                GeometryCommandPreviewChanged?.Invoke(null);
                return;
            }
            GeometryCommandPreviewChanged?.Invoke(new GeometryDragPreview(_session.Snapshot.Revision, command,
                result.Value, DungeonSceneBuilder.Build(result.Value), false, false, false, true,
                "Preview only: the validated corridor path will commit when you choose Apply path.",
                Array.Empty<Diagnostic>()));
            SetStatus("Corridor path preview shown. Apply path to commit it, or edit the bends and preview again.");
        }
        catch (FormatException exception)
        {
            GeometryCommandPreviewChanged?.Invoke(null);
            SetStatus(exception.Message, error: true);
        }
    }

    internal void SetSelectedPassageGeometryMode(string mode)
    {
        var document = _session.Snapshot.Document;
        var connection = document?.Connections.FirstOrDefault(item => item.Id == _selectedPassageId);
        var corridor = document?.Corridors.FirstOrDefault(item => item.ConnectionId == _selectedPassageId);
        if (document == null || connection == null || corridor == null
            || mode is not "Spline" and not "Straight" and not "Orthogonal") return;
        if (mode == SelectedPassageGeometryMode) return;

        if (corridor.Route.Mode == CorridorRouteMode.Manual && corridor.Route.Bends.Count == 0
            && (mode is "Straight" or "Orthogonal"))
        {
            _selectedPassageGeometryModeOverride = mode;
            OnPropertyChanged(nameof(SelectedPassageGeometryMode));
            return;
        }
        _selectedPassageGeometryModeOverride = null;

        if (mode == "Spline")
        {
            if (!SplineRouteGeometry.TryCreateInitialRoute(document, connection, out var segments, out var seedError))
            {
                SetStatus("A spline could not be created from these portal positions: " + seedError, error: true);
                return;
            }
            ApplyEditingCommand(new SetSplineCorridorRouteCommand(connection.Id, segments),
                "Passage converted to a validated spline. Undo restores the prior orthogonal route.");
            return;
        }

        IReadOnlyList<PointCm> bends;
        if (mode == "Straight")
            bends = Array.Empty<PointCm>();
        else if (corridor.Route.Mode == CorridorRouteMode.Spline)
        {
            if (!CorridorRouteGeometry.TryFindOrthogonalPathForExistingPortals(document, connection, out var centerLine))
            {
                SetStatus("No bounded orthogonal route fits the current portals and obstacles. The spline is unchanged.", error: true);
                return;
            }
            bends = centerLine.Skip(1).Take(centerLine.Count - 2).ToArray();
        }
        else if (CorridorRouteGeometry.TryGetCenterLine(document, connection, out var existingLine))
            bends = existingLine.Skip(1).Take(existingLine.Count - 2).ToArray();
        else
        {
            SetStatus("The orthogonal route cannot be recovered for these portals. The passage is unchanged.", error: true);
            return;
        }

        var applied = corridor.Route.Mode == CorridorRouteMode.Spline
            ? ApplyEditingCommand(new ConvertSplineCorridorRouteCommand(connection.Id, bends),
                mode == "Straight"
                    ? "Spline converted to a straight passage. Its control points were replaced; Undo restores them."
                    : "Spline converted to a validated orthogonal passage. Its control points were replaced; Undo restores them.")
            : ApplyEditingCommand(new SetCorridorRouteCommand(connection.Id, bends),
                mode == "Straight"
                    ? "Passage converted to a validated straight route. Undo restores the prior path."
                    : "Passage converted to a validated orthogonal route. Undo restores the prior path.");
        if (applied && mode == "Orthogonal"
            && _document?.Corridors.FirstOrDefault(item => item.ConnectionId == connection.Id)?.Route is { Mode: CorridorRouteMode.Manual, Bends.Count: 0 })
        {
            _selectedPassageGeometryModeOverride = "Orthogonal";
            OnPropertyChanged(nameof(SelectedPassageGeometryMode));
        }
    }

    internal bool ApplyContentCommand(EditorCommand command) =>
        ApplyEditingCommand(command, "Authored content updated. Use Undo or Redo to review the change.");

    private bool ApplyEditingCommand(EditorCommand command, string successMessage)
    {
        if (_document == null) return false;
        var result = IsSplineAuthoringCommand(command)
            ? _session.ApplyForAuthoring(_session.Snapshot.Revision, command)
            : _session.Apply(_session.Snapshot.Revision, command);
        if (!result.Success)
        {
            SetDiagnosticStatus(command, result.Diagnostics);
            return false;
        }
        RefreshState();
        SetStatus(successMessage);
        return true;
    }

    public void SetLabelText(string? text) => LabelText = text ?? string.Empty;

    public void SetSelectedRoomRole(RoomRole role)
    {
        if (_selectedRoomId == null) return;
        ApplyEditingCommand(new SetRoomRoleCommand(_selectedRoomId, role), role switch
        {
            RoomRole.Entrance => "Room assigned as the entrance.",
            RoomRole.Exit => "Room assigned as the exit.",
            _ => "Room access role cleared."
        });
    }

    public void ApplyLabel() => ApplyLabel(clear: false);
    public void UseContentLabel() => ApplyLabel(clear: true);

    public void Undo()
    {
        var result = _session.Undo(_session.Snapshot.Revision);
        if (!result.Success)
        {
            SetStatus(string.Join(Environment.NewLine, result.Diagnostics), error: true);
            return;
        }
        RefreshState();
        SetStatus("Edit undone.");
    }

    public void Redo()
    {
        var result = _session.Redo(_session.Snapshot.Revision);
        if (!result.Success)
        {
            SetStatus(string.Join(Environment.NewLine, result.Diagnostics), error: true);
            return;
        }
        RefreshState();
        SetStatus("Edit redone.");
    }

    private void ApplyLabel(bool clear)
    {
        if (_selectedRoomId == null) return;
        var label = clear ? null : LabelText;
        var result = _session.Apply(_session.Snapshot.Revision, new EditRoomLabelCommand(_selectedRoomId, label));
        if (!result.Success)
        {
            SetStatus(string.Join(Environment.NewLine, result.Diagnostics), error: true);
            return;
        }
        RefreshState();
        SetStatus("Room label updated. Use Undo or Redo to review the change.");
    }

    private async Task<bool> ConfirmReplaceIfDirtyAsync()
    {
        if (!IsDirty) return true;
        var choice = await _unsavedChangesPrompt.ConfirmReplaceAsync();
        if (choice == ReplaceProjectChoice.Save)
        {
            await SaveAsync(saveAs: false);
            return !IsDirty;
        }
        return choice == ReplaceProjectChoice.Discard;
    }

    private void RefreshState(bool fit = false, bool selectionOnly = false, bool revealSelection = false)
    {
        GeometryCommandPreviewChanged?.Invoke(null);
        var snapshot = _session.Snapshot;
        _document = snapshot.Document;
        if (_mapTool == EditorMapTool.EditSpline && !CanEditSelectedSplineRoute)
            MapTool = EditorMapTool.Select;
        if (_document == null)
        {
            _scene = null;
            _authoringGeometryStatus = "Validation unavailable until a dungeon is open.";
            _authoringGeometryDetails = string.Empty;
            _projectText = "No project open";
            _selectedRoomId = null;
            _roomInspectorText = "Select a room on the map.";
            LabelText = string.Empty;
            _selectedPassageId = null;
            _roomConnectionOptions = Array.Empty<SelectionOption>();
            _entryReplacementOptions = Array.Empty<SelectionOption>();
            _exitReplacementOptions = Array.Empty<SelectionOption>();
            PassageInspectorText = "Select a room or passage on the map to inspect it. Select a connected passage from a room's Connected Passages list. Set the tool to Edit shape / doors and drag an orange portal handle toward another wall to preview a validated route.";
            PassageCorridorVertices = PassageRoomADoor = PassageRoomBDoor = string.Empty;
            PassageRouteBends = string.Empty;
            RoomRectangleX = RoomRectangleY = RoomRectangleWidth = RoomRectangleHeight = string.Empty;
        }
        else
        {
            if (!selectionOnly || _scene == null)
                _scene = DungeonSceneBuilder.Build(_document);
            UpdateAuthoringGeometryStatus(_document);
            var file = _projectPath == null ? "Unsaved project" : Path.GetFileName(_projectPath);
            var draftSuffix = _document.DocumentState == DungeonDocumentState.Draft ? "  •  DRAFT" : string.Empty;
            _projectText = file + (snapshot.IsDirty ? "  •  Unsaved changes" : "  •  Saved") + draftSuffix
                + Environment.NewLine + _document.Rooms.Count + " rooms  •  " + _document.Connections.Count + " passages";
            Seed = _document.Origin.Seed.ToString(CultureInfo.InvariantCulture);
            var room = _document.Rooms.FirstOrDefault(item => item.Id == _selectedRoomId);
            if (room == null)
            {
                _selectedRoomId = null;
                _roomInspectorText = "Select a room on the map.";
                LabelText = string.Empty;
                RoomRectangleX = RoomRectangleY = RoomRectangleWidth = RoomRectangleHeight = string.Empty;
            }
            else
            {
                var roomLabels = BuildRoomDisplayLabels(_document);
                var floorLabels = BuildFloorDisplayLabels(_document);
                _roomInspectorText = DescribeRoom(room, roomLabels[room.Id], floorLabels.GetValueOrDefault(room.FloorId, "Floor"));
                LabelText = room.DisplayLabel;
                SetRoomRectangleFields(room);
            }
            UpdateSelectionOptions();
        }
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(StatusIsError));
        OnPropertyChanged(nameof(ProjectText));
        OnPropertyChanged(nameof(RoomInspectorText));
        OnPropertyChanged(nameof(HasSelectedRoom));
        OnPropertyChanged(nameof(HasSelectedPassage));
        OnPropertyChanged(nameof(CanEditSelectedRoomRectangle));
        OnPropertyChanged(nameof(RoomRectangleX));
        OnPropertyChanged(nameof(RoomRectangleY));
        OnPropertyChanged(nameof(RoomRectangleWidth));
        OnPropertyChanged(nameof(RoomRectangleHeight));
        OnPropertyChanged(nameof(WindowTitle));
        OnPropertyChanged(nameof(HasDocument));
        OnPropertyChanged(nameof(IsDirty));
        OnPropertyChanged(nameof(CanGenerate));
        OnPropertyChanged(nameof(CanSave));
        OnPropertyChanged(nameof(CanRegenerate));
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
        OnPropertyChanged(nameof(CanEditLabel));
        OnPropertyChanged(nameof(RecentProjects));
        OnPropertyChanged(nameof(SelectedRoomIsEntrance));
        OnPropertyChanged(nameof(SelectedRoomIsExit));
        OnPropertyChanged(nameof(CanDeleteSelectedRoom));
        OnPropertyChanged(nameof(CanDeleteSelectedPassage));
        OnPropertyChanged(nameof(CanAddParallelPassage));
        OnPropertyChanged(nameof(CanEditSelectedPassage));
        OnPropertyChanged(nameof(CanEditSelectedPassageGeometry));
        OnPropertyChanged(nameof(CanEditSelectedOrthogonalPath));
        OnPropertyChanged(nameof(CanEditSelectedCorridorPath));
        OnPropertyChanged(nameof(CanEditSelectedSplineRoute));
        OnPropertyChanged(nameof(CanAddSelectedSplineAnchor));
        OnPropertyChanged(nameof(CanPromoteAuthoringDraft));
        OnPropertyChanged(nameof(AuthoringGeometryStatus));
        OnPropertyChanged(nameof(AuthoringGeometryDetails));
        OnPropertyChanged(nameof(SelectedPassageGeometryMode));
        OnPropertyChanged(nameof(SelectedRoomId));
        OnPropertyChanged(nameof(SelectedPassageId));
        OnPropertyChanged(nameof(SelectedEntryReplacementRoomId));
        OnPropertyChanged(nameof(SelectedExitReplacementRoomId));
        OnPropertyChanged(nameof(RoomConnectionOptions));
        OnPropertyChanged(nameof(EntryReplacementOptions));
        OnPropertyChanged(nameof(ExitReplacementOptions));
        OnPropertyChanged(nameof(PassageInspectorText));
        OnPropertyChanged(nameof(Scene));
        OnCommandsCanExecuteChanged();
        if (selectionOnly)
            SelectionUpdated?.Invoke(_selectedRoomId, _selectedPassageId, revealSelection);
        else
            SceneUpdated?.Invoke(_scene, _selectedRoomId, _selectedPassageId, fit);
    }

    private void UpdateAuthoringGeometryStatus(DungeonDocument document)
    {
        _authoringGeometryStatus = document.DocumentState == DungeonDocumentState.Validated
            ? "Validated — simulation-ready."
            : "Draft — validate when ready.";
        _authoringGeometryDetails = string.Empty;
    }

    private static bool IsSplineAuthoringCommand(EditorCommand? command) => command is SetSplineCorridorRouteCommand
        or MoveSplineControlPointCommand or InsertSplineAnchorCommand or MoveSplineAnchorCommand or DeleteSplineAnchorCommand;

    internal void ReportExportStatus(string message, bool error) => SetStatus(message, error);

    private void SetStatus(string message, bool error = false, IReadOnlyList<Diagnostic>? diagnostics = null)
    {
        var hadDetails = HasTechnicalDetails;
        _statusDiagnostics = diagnostics?.ToArray() ?? Array.Empty<Diagnostic>();
        _statusText = message;
        _statusIsError = error;
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(StatusIsError));
        OnPropertyChanged(nameof(StatusDiagnostics));
        OnPropertyChanged(nameof(TechnicalDetailsText));
        if (hadDetails != HasTechnicalDetails) OnPropertyChanged(nameof(HasTechnicalDetails));
    }

    private void SetDiagnosticStatus(EditorCommand command, IEnumerable<Diagnostic> diagnostics)
    {
        var hadDetails = HasTechnicalDetails;
        _statusDiagnostics = diagnostics
            .GroupBy(diagnostic => (diagnostic.Code, diagnostic.Path, diagnostic.Message))
            .Select(group => group.First())
            .ToArray();
        var explanations = _statusDiagnostics.Select(ExplainDiagnostic)
            .Distinct(StringComparer.Ordinal)
            .Take(2)
            .ToArray();
        var action = command switch
        {
            CreateConnectionCommand => "The passage could not be created.",
            DeleteConnectionCommand delete => $"Passage {delete.ConnectionId} was not deleted; the document is unchanged.",
            _ => "The edit was rejected; the document is unchanged."
        };
        var summary = command is DeleteConnectionCommand && _statusDiagnostics.Count > 0
            ? _statusDiagnostics[0].Message
            : explanations.Length == 0
                ? "The edit does not fit the dungeon geometry rules."
                : string.Join(" ", explanations);
        _statusText = action + " " + summary;
        _statusIsError = true;
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(StatusIsError));
        OnPropertyChanged(nameof(StatusDiagnostics));
        OnPropertyChanged(nameof(TechnicalDetailsText));
        if (hadDetails != HasTechnicalDetails) OnPropertyChanged(nameof(HasTechnicalDetails));
    }

    private static string ExplainDiagnostic(Diagnostic diagnostic) => diagnostic.Code switch
    {
        "geometry.false-contact" => "The route crosses another room outside a doorway. Move a room or try a different layout.",
        "geometry.corridors-touch" => "Passages cannot overlap or touch. Leave clear space between routes.",
        "geometry.rooms-touch" => "Rooms cannot overlap or touch. Leave clear space between room outlines.",
        "door.boundary" => "The doorway must fit inside the room wall and passage end.",
        "portal.wall-unavailable" => "The nearest room wall cannot host a straight 200 cm portal. Choose a longer horizontal or vertical wall.",
        "route.unavailable" => "No collision-free passage was found within the supported search. Move a room or choose different walls.",
        "route.limit" => "The bounded route search found no clear passage. Move a room or clear space around the route.",
        "route.invalid" or "route.segment-axis" or "route.segment-missing" or "route.control-missing" => "The passage path edit must preserve an orthogonal 200 cm corridor, fixed portal endpoints and clear physical space.",
        "route.manual-relocation" => "The manually edited path cannot reach this portal without replacing its saved route. The original passage is unchanged; edit the route or choose another wall.",
        "route.spline-anchor-insert" => "The selected span could not be subdivided within the supported curve tolerance and route bounds.",
        "route.spline-anchor-move" => "Only an interior spline anchor can move. Portal endpoints stay fixed.",
        "route.spline-anchor-delete" => "Select an interior point to remove, and keep the refitted controls within the supported route bounds.",
        "route.spline-conversion" => "This geometry mode cannot fit the current portals and obstacles. The existing passage is unchanged.",
        "route.spline-reconnect-blocked" => "The local adjustment and the bounded alternative route were blocked by physical geometry. The previous spline and portal are unchanged.",
        "route.spline-reconnect-exhausted" => "No valid spline route was found within the supported search limits. The previous spline and portal are unchanged.",
        "route.fixed-relocation" => "This fixed corridor cannot be adapted to the relocated portal while preserving its current path. Its geometry is unchanged.",
        "route.protected" => "This room edit would change a fixed or manually edited passage. Edit that passage explicitly first.",
        _ => "This edit does not fit the dungeon geometry rules."
    };

    private void OnCommandsCanExecuteChanged()
    {
        ((AsyncCommand)CloseDocumentCommand).RaiseCanExecuteChanged();
        ((Command)UndoCommand).RaiseCanExecuteChanged();
        ((Command)RedoCommand).RaiseCanExecuteChanged();
        ((Command)ApplyLabelCommand).RaiseCanExecuteChanged();
        ((Command)UseContentLabelCommand).RaiseCanExecuteChanged();
        ((Command)ApplyRoomRectangleCommand).RaiseCanExecuteChanged();
        ((AsyncCommand)DeleteSelectedRoomCommand).RaiseCanExecuteChanged();
        ((Command)DeleteSelectedPassageCommand).RaiseCanExecuteChanged();
        ((Command)AddParallelPassageCommand).RaiseCanExecuteChanged();
        ((Command)ApplyPassageGeometryCommand).RaiseCanExecuteChanged();
        ((Command)ApplyPassageRouteCommand).RaiseCanExecuteChanged();
        ((Command)PreviewPassageRouteCommand).RaiseCanExecuteChanged();
        ((Command)SetRoomEntranceCommand).RaiseCanExecuteChanged();
        ((Command)SetRoomExitCommand).RaiseCanExecuteChanged();
        ((Command)ClearRoomRoleCommand).RaiseCanExecuteChanged();
        ((AsyncCommand)SaveCommand).RaiseCanExecuteChanged();
        ((AsyncCommand)SaveAsCommand).RaiseCanExecuteChanged();
        ((AsyncCommand)GenerateCommand).RaiseCanExecuteChanged();
        ((AsyncCommand)RegenerateCommand).RaiseCanExecuteChanged();
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    private void RecordProjectActivity(string path)
    {
        try
        {
            _recentProjectsStore.RecordSuccessfulActivity(path);
            _recentProjects = _recentProjectsStore.Load();
            OnPropertyChanged(nameof(RecentProjects));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            // Project activity tracking is best-effort; it must not alter a successful open or save.
        }
    }

    private void ReloadRecentProjects()
    {
        try { _recentProjects = _recentProjectsStore.Load(); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            _recentProjects = Array.Empty<RecentProjectEntry>();
        }
        OnPropertyChanged(nameof(RecentProjects));
    }

    private void UpdateSelectionOptions()
    {
        if (_document == null) return;
        var roomLabels = BuildRoomDisplayLabels(_document);
        var passageLabels = BuildPassageDisplayLabels(_document);
        var selected = _document.Rooms.FirstOrDefault(room => room.Id == _selectedRoomId);
        _roomConnectionOptions = selected == null
            ? Array.Empty<SelectionOption>()
            : _document.Connections
                .Where(connection => connection.FromRoomId == selected.Id || connection.ToRoomId == selected.Id)
                .Select(connection =>
                {
                    var oppositeRoomId = connection.FromRoomId == selected.Id
                        ? connection.ToRoomId
                        : connection.FromRoomId;
                    return new SelectionOption(connection.Id,
                        passageLabels[connection.Id] + " → " + roomLabels[oppositeRoomId]);
                }).ToArray();
        _entryReplacementOptions = selected?.Role == RoomRole.Entrance
            ? _document.Rooms.Where(room => room.Id != selected.Id && room.Id != _document.ExitRoomId)
                .Select(room => new SelectionOption(room.Id, roomLabels[room.Id])).ToArray()
            : Array.Empty<SelectionOption>();
        _exitReplacementOptions = selected?.Role == RoomRole.Exit
            ? _document.Rooms.Where(room => room.Id != selected.Id && room.Id != _document.EntryRoomId)
                .Select(room => new SelectionOption(room.Id, roomLabels[room.Id])).ToArray()
            : Array.Empty<SelectionOption>();
        if (!_entryReplacementOptions.Any(option => option.Id == _selectedEntryReplacementRoomId))
            _selectedEntryReplacementRoomId = null;
        if (!_exitReplacementOptions.Any(option => option.Id == _selectedExitReplacementRoomId))
            _selectedExitReplacementRoomId = null;

        if (!_document.Connections.Any(connection => connection.Id == _selectedPassageId))
            _selectedPassageId = null;
        UpdatePassageEditor(roomLabels, passageLabels);
    }

    private IReadOnlyList<DungeonDirectoryEntry> BuildRoomDirectoryEntries()
    {
        if (_document == null) return Array.Empty<DungeonDirectoryEntry>();
        var labels = BuildRoomDisplayLabels(_document);
        var floors = BuildFloorDisplayLabels(_document);
        var duplicateLabels = _document.Rooms
            .Where(room => !string.IsNullOrWhiteSpace(room.DisplayLabel)
                && !string.Equals(room.DisplayLabel.Trim(), "Room", StringComparison.OrdinalIgnoreCase))
            .GroupBy(room => room.DisplayLabel.Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .SelectMany(group => group.Select(room => room.Id))
            .ToHashSet(StringComparer.Ordinal);

        return _document.Rooms.Select((room, index) =>
        {
            var label = labels[room.Id];
            if (duplicateLabels.Contains(room.Id))
            {
                var floor = floors.TryGetValue(room.FloorId, out var floorLabel) ? floorLabel : "Unassigned floor";
                label += " · " + floor + " · Room " + (index + 1).ToString("D2", CultureInfo.InvariantCulture);
            }
            var role = RoleName(room.Role);
            if (room.Role != RoomRole.Room && !string.Equals(label, role, StringComparison.OrdinalIgnoreCase))
                label += " · " + role;
            return new DungeonDirectoryEntry(DungeonDirectoryEntityKind.Room, room.Id, label,
                "Select room " + label + ", role " + role);
        }).ToArray();
    }

    private IReadOnlyList<DungeonDirectoryEntry> BuildPassageDirectoryEntries()
    {
        if (_document == null) return Array.Empty<DungeonDirectoryEntry>();
        var roomLabels = BuildRoomDisplayLabels(_document);
        var passageLabels = BuildPassageDisplayLabels(_document);
        var parallelCues = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var group in _document.Connections.GroupBy(connection =>
        {
            var first = connection.FromRoomId;
            var second = connection.ToRoomId;
            return StringComparer.Ordinal.Compare(first, second) <= 0 ? (first, second) : (second, first);
        }))
        {
            var parallel = group.OrderBy(connection => connection.Id, StringComparer.Ordinal).ToArray();
            if (parallel.Length < 2) continue;
            for (var index = 0; index < parallel.Length; index++)
                parallelCues.Add(parallel[index].Id,
                    "Parallel " + (index + 1).ToString(CultureInfo.InvariantCulture)
                    + " of " + parallel.Length.ToString(CultureInfo.InvariantCulture));
        }

        return _document.Connections.Select(connection =>
        {
            var from = roomLabels[connection.FromRoomId];
            var to = roomLabels[connection.ToRoomId];
            var passageLabel = passageLabels[connection.Id];
            var label = passageLabel + " · " + from + " ↔ " + to;
            if (parallelCues.TryGetValue(connection.Id, out var cue)) label += " · " + cue;
            var accessibleName = "Select passage " + passageLabel
                + (parallelCues.TryGetValue(connection.Id, out cue) ? ", " + cue : string.Empty)
                + ", between " + from + " and " + to;
            return new DungeonDirectoryEntry(DungeonDirectoryEntityKind.Passage, connection.Id, label, accessibleName);
        }).ToArray();
    }

    private void UpdatePassageEditor(IReadOnlyDictionary<string, string> roomLabels,
        IReadOnlyDictionary<string, string> passageLabels)
    {
        var connection = _document?.Connections.FirstOrDefault(item => item.Id == _selectedPassageId);
        var corridor = connection == null ? null : _document!.Corridors.FirstOrDefault(item => item.ConnectionId == connection.Id);
        if (connection == null || corridor == null)
        {
            PassageInspectorText = "Select a room or passage on the map to inspect it. Select a connected passage from a room's Connected Passages list.";
            PassageCorridorVertices = PassageRoomADoor = PassageRoomBDoor = string.Empty;
            PassageRouteBends = string.Empty;
            PassageRoomADoorLabel = "From room door";
            PassageRoomBDoorLabel = "To room door";
            OnPropertyChanged(nameof(PassageInspectorText));
            OnPropertyChanged(nameof(PassageRoomADoorLabel));
            OnPropertyChanged(nameof(PassageRoomBDoorLabel));
            return;
        }
        var fromRoom = _document!.Rooms.First(room => room.Id == connection.FromRoomId);
        var toRoom = _document.Rooms.First(room => room.Id == connection.ToRoomId);
        var fromDoor = _document.Doors.Single(door => door.CorridorId == corridor.Id && door.RoomId == connection.FromRoomId);
        var toDoor = _document.Doors.Single(door => door.CorridorId == corridor.Id && door.RoomId == connection.ToRoomId);
        PassageInspectorText = passageLabels[connection.Id]
            + Environment.NewLine + "From: " + roomLabels[fromRoom.Id]
            + Environment.NewLine + "To: " + roomLabels[toRoom.Id]
            + Environment.NewLine + "Route: " + corridor.Route.Mode
            + Environment.NewLine + "Minimum width: " + DocumentLimits.MinimumPassageWidthCm.ToString(CultureInfo.InvariantCulture) + " cm"
            + Environment.NewLine + "From portal " + FormatPoints(new[] { fromDoor.A, fromDoor.B })
            + Environment.NewLine + "To portal " + FormatPoints(new[] { toDoor.A, toDoor.B })
            + Environment.NewLine + corridor.Polygon.Vertices.Count.ToString(CultureInfo.InvariantCulture)
            + " corridor vertices | " + (corridor.Route.Mode == CorridorRouteMode.Spline
                ? corridor.Route.SplineSegments.Count.ToString(CultureInfo.InvariantCulture) + " cubic spline spans"
                : corridor.Route.Bends.Count.ToString(CultureInfo.InvariantCulture) + " stored bends")
            + (corridor.Route.Mode == CorridorRouteMode.Spline
                ? Environment.NewLine + "Select Edit corridor path, then drag a blue spline control point. Portal centers stay fixed; valid geometry previews commit on release. Undo and Redo are available."
                : string.Empty);
        PassageRoomADoorLabel = "From room door · " + roomLabels[fromRoom.Id];
        PassageRoomBDoorLabel = "To room door · " + roomLabels[toRoom.Id];
        PassageCorridorVertices = FormatPoints(corridor.Polygon.Vertices);
        PassageRoomADoor = FormatPoints(new[] { fromDoor.A, fromDoor.B });
        PassageRoomBDoor = FormatPoints(new[] { toDoor.A, toDoor.B });
        var bends = corridor.Route.Mode == CorridorRouteMode.Spline
            ? Array.Empty<PointCm>()
            : corridor.Route.Bends;
        if (corridor.Route.Mode != CorridorRouteMode.Spline && bends.Count == 0
            && CorridorRouteGeometry.TryGetCenterLine(_document, connection, out var path) && path.Count > 2)
            bends = path.Skip(1).Take(path.Count - 2).ToArray();
        PassageRouteBends = FormatPoints(bends);
        OnPropertyChanged(nameof(PassageInspectorText));
        OnPropertyChanged(nameof(PassageRoomADoorLabel));
        OnPropertyChanged(nameof(PassageRoomBDoorLabel));
    }

    private static IReadOnlyDictionary<string, string> BuildRoomDisplayLabels(DungeonDocument document)
    {
        var labels = new Dictionary<string, string>(StringComparer.Ordinal);
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var fallbackRoomNumber = 0;
        foreach (var room in document.Rooms)
        {
            var label = room.DisplayLabel.Trim();
            if (string.IsNullOrWhiteSpace(label) || string.Equals(label, "Room", StringComparison.OrdinalIgnoreCase))
            {
                label = room.Role switch
                {
                    RoomRole.Entrance => "Entrance",
                    RoomRole.Exit => "Exit",
                    _ => "Room " + (++fallbackRoomNumber).ToString("D2", CultureInfo.InvariantCulture)
                };
            }
            var uniqueLabel = label;
            var duplicateNumber = 1;
            while (!used.Add(uniqueLabel))
                uniqueLabel = label + " (" + (++duplicateNumber).ToString(CultureInfo.InvariantCulture) + ")";
            labels.Add(room.Id, uniqueLabel);
        }
        return labels;
    }

    private static IReadOnlyDictionary<string, string> BuildFloorDisplayLabels(DungeonDocument document)
    {
        var labels = new Dictionary<string, string>(StringComparer.Ordinal);
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < document.Floors.Count; index++)
        {
            var floor = document.Floors[index];
            var label = string.IsNullOrWhiteSpace(floor.Label)
                ? "Floor " + (index + 1).ToString("D2", CultureInfo.InvariantCulture)
                : floor.Label.Trim();
            var uniqueLabel = label;
            var duplicateNumber = 1;
            while (!used.Add(uniqueLabel))
                uniqueLabel = label + " (" + (++duplicateNumber).ToString(CultureInfo.InvariantCulture) + ")";
            labels.Add(floor.Id, uniqueLabel);
        }
        return labels;
    }

    private static IReadOnlyDictionary<string, string> BuildPassageDisplayLabels(DungeonDocument document) =>
        document.Connections.OrderBy(connection => connection.Id, StringComparer.Ordinal)
            .Select((connection, index) => (connection.Id, Label: "Passage " + (index + 1).ToString("D2", CultureInfo.InvariantCulture)))
            .ToDictionary(item => item.Id, item => item.Label, StringComparer.Ordinal);

    private static string DescribeRoom(RoomModel room, string displayLabel, string floorLabel)
    {
        var vertices = room.Polygon.Vertices;
        var minX = vertices.Min(point => point.X);
        var maxX = vertices.Max(point => point.X);
        var minY = vertices.Min(point => point.Y);
        var maxY = vertices.Max(point => point.Y);
        var geometry = TryGetAxisAlignedRectangle(room.Polygon, out var x, out var y, out var width, out var height)
            ? "Axis-aligned rectangle | position " + x.ToString(CultureInfo.InvariantCulture) + ", "
                + y.ToString(CultureInfo.InvariantCulture) + " cm | size "
                + width.ToString(CultureInfo.InvariantCulture) + " × " + height.ToString(CultureInfo.InvariantCulture) + " cm"
            : "Polygon (" + vertices.Count.ToString(CultureInfo.InvariantCulture) + " vertices) | bounds "
                + minX.ToString(CultureInfo.InvariantCulture) + ", " + minY.ToString(CultureInfo.InvariantCulture)
                + " to " + maxX.ToString(CultureInfo.InvariantCulture) + ", " + maxY.ToString(CultureInfo.InvariantCulture) + " cm";
        return displayLabel + Environment.NewLine
            + "Floor: " + floorLabel + " | " + RoleName(room.Role) + Environment.NewLine
            + geometry;
    }

    private void SetRoomRectangleFields(RoomModel room)
    {
        if (TryGetAxisAlignedRectangle(room.Polygon, out var x, out var y, out var width, out var height))
        {
            RoomRectangleX = x.ToString(CultureInfo.InvariantCulture);
            RoomRectangleY = y.ToString(CultureInfo.InvariantCulture);
            RoomRectangleWidth = width.ToString(CultureInfo.InvariantCulture);
            RoomRectangleHeight = height.ToString(CultureInfo.InvariantCulture);
        }
        else
        {
            RoomRectangleX = RoomRectangleY = RoomRectangleWidth = RoomRectangleHeight = string.Empty;
        }
    }

    private static bool TryGetAxisAlignedRectangle(PolygonCm polygon, out int x, out int y, out int width, out int height)
    {
        var vertices = polygon.Vertices;
        x = vertices.Min(point => point.X);
        y = vertices.Min(point => point.Y);
        var maxX = vertices.Max(point => point.X);
        var maxY = vertices.Max(point => point.Y);
        width = maxX - x;
        height = maxY - y;
        return vertices.Count == 4 && width > 0 && height > 0 && vertices.SequenceEqual(new[]
        {
            new PointCm(x, y), new PointCm(maxX, y), new PointCm(maxX, maxY), new PointCm(x, maxY)
        });
    }

    private static string FormatPoints(IEnumerable<PointCm> points) =>
        string.Join("; ", points.Select(point => point.X.ToString(CultureInfo.InvariantCulture) + "," + point.Y.ToString(CultureInfo.InvariantCulture)));

    private static IReadOnlyList<PointCm> ParsePointList(string text, int minimumCount, int maximumCount)
    {
        var points = text.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(item =>
            {
                var coordinates = item.Split(',', StringSplitOptions.TrimEntries);
                if (coordinates.Length != 2
                    || !int.TryParse(coordinates[0], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var x)
                    || !int.TryParse(coordinates[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var y))
                    throw new FormatException("Geometry must use `x,y; x,y` integer-centimeter coordinates.");
                return new PointCm(x, y);
            }).ToArray();
        if (points.Length < minimumCount || points.Length > maximumCount)
            throw new FormatException($"Enter between {minimumCount} and {maximumCount} point(s) in `x,y; x,y` format.");
        return points;
    }

    private static string RoleName(RoomRole role) => role switch
    {
        RoomRole.Entrance => "Entrance",
        RoomRole.Exit => "Exit",
        _ => "Room"
    };
}

internal sealed class Command(Action execute, Func<bool> canExecute) : ICommand
{
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => canExecute();
    public void Execute(object? parameter) => execute();
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

internal sealed class AsyncCommand(Func<Task> execute, Func<bool>? canExecute = null) : ICommand
{
    private bool _isExecuting;
    public Task CurrentExecution { get; private set; } = Task.CompletedTask;
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => !_isExecuting && (canExecute?.Invoke() ?? true);

    public void Execute(object? parameter) => CurrentExecution = ExecuteAsync();

    public Task ExecuteAsync()
    {
        if (!CanExecute(null)) return Task.CompletedTask;
        _isExecuting = true;
        RaiseCanExecuteChanged();
        CurrentExecution = ExecuteCoreAsync();
        return CurrentExecution;
    }

    private async Task ExecuteCoreAsync()
    {
        try { await execute(); }
        finally { _isExecuting = false; RaiseCanExecuteChanged(); }
    }

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

internal sealed class CancelingEditorActionPrompt : IEditorActionPrompt
{
    public Task<bool> ConfirmDeleteRoomAsync(string roomLabel, int incidentConnectionCount) => Task.FromResult(false);
}
