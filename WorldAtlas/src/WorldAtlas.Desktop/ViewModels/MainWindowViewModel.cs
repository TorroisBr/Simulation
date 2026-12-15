using System.Collections.ObjectModel;
using System.Collections.Immutable;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using WorldAtlas.Observations.Comparison;
using WorldAtlas.Observations.Geometry;
using WorldAtlas.Observations.Models;
using WorldAtlas.Observations.Navigation;
using WorldAtlas.Observations.Parsing;
using WorldAtlas.Desktop.Settings;
using WorldAtlas.Desktop.Live;
using WorldAtlas.Desktop.City;

namespace WorldAtlas.Desktop.ViewModels;

public sealed record ObservationChoice(string Label, ObservationDocument Observation);

public sealed record InspectorFactViewModel(string Name, string DisplayValue, string AvailabilityLabel);

public sealed record ComparisonDifferenceViewModel(
    string Label,
    string BeforeText,
    string AfterText,
    string DeltaText,
    string DeltaLabel,
    string AvailabilityText,
    AtlasEntityKey TargetEntity);

public sealed class MainWindowViewModel : INotifyPropertyChanged
{
    private readonly ObservationFileReader _reader;
    private readonly Func<string, CancellationToken, Task<ObservationDocument>> _readObservationFileAsync;
    private readonly UiScalePreferenceStore _scalePreferenceStore;
    private readonly ObservationComparer _comparer = new();
    private readonly ObservableCollection<ObservationChoice> _observationChoices = [];
    private readonly List<ObservationChoice> _liveChoices = [];
    private readonly PopulationCutEvidenceLedger _populationCutEvidence = new();
    private readonly ObservableCollection<NavigationItem> _entityItems = [];
    private ObservationChoice _beforeChoice;
    private ObservationChoice _afterChoice;
    private AtlasEntityKind _navigationKind = AtlasEntityKind.Hex;
    private NavigationItem? _selectedNavigationItem;
    private AtlasEntityKey? _selectedEntity;
    private InspectorSelectionIdentity? _selectedInspectorIdentity;
    private string? _selectedHexId;
    private string _statusMessage = "Offline Demo fixtures are ready.";
    private ObservationComparison? _comparison;
    private UiScaleOption _uiScaleChoice;
    private LiveObservationProfileOption _liveObservationProfileChoice = LiveObservationProfileContract.DefaultOption;
    private ObservationChoice? _liveCurrentChoice;
    private readonly CitySessionBindingStore _cityBindingStore;
    private readonly HashSet<CityBindingKey> _staleCityDocumentBindings = new();
    private CityBindingActionState _cityBindingActionState;
    private string _cityBindingStatus = string.Empty;
    private bool _cityDocumentNavigationPending;


    private readonly record struct InspectorSelectionIdentity(string WorldId, AtlasEntityKind Kind, string SourceId);

    private readonly record struct PopulationEvidenceContext(
        ObservationSourceKind SourceKind,
        string WorldId,
        string RunId);

    private readonly record struct PopulationCutIdentity(
        long ObservationIndex,
        string? PreviousDigest,
        ObservationBoundary Boundary);

    /// <summary>
    /// Keeps one population evidence entry per cut in the currently admitted source/world/run
    /// context. This volatile ledger is deliberately independent of the two-choice live
    /// presentation window. A new live start or an import after the live lifecycle ends can
    /// explicitly switch its context; an unrelated import cannot displace an active live run.
    /// It is not a persisted observation history and does not retain complete observation documents.
    /// </summary>
    private sealed class PopulationCutEvidenceLedger
    {
        private PopulationEvidenceContext? _context;
        private readonly Dictionary<PopulationCutIdentity, CityPopulationCapability?> _populationByCut = [];

        public bool ConflictsWith(ObservationDocument observation)
        {
            if (!IsPopulationObservation(observation) || _context != ContextOf(observation))
            {
                return false;
            }

            var identity = CutIdentityOf(observation);
            return _populationByCut.TryGetValue(identity, out var prior) &&
                   PopulationEvidenceConflicts(prior, observation.CityPopulation);
        }

        public bool TryRecordLiveObservation(ObservationDocument observation, bool isInitialObservation)
        {
            var context = ContextOf(observation);
            if (_context != context)
            {
                if (!isInitialObservation)
                {
                    return false;
                }

                SwitchContext(context);
            }

            return TryRecordInCurrentContext(observation);
        }

        public bool TryRecordImportedObservation(ObservationDocument observation, bool liveSessionActive)
        {
            var context = ContextOf(observation);
            if (_context != context)
            {
                if (liveSessionActive && _context is not null)
                {
                    // Keep the active run's evidence until that live lifecycle is explicitly ended.
                    // The imported document remains covered by the currently displayed choices.
                    return true;
                }

                SwitchContext(context);
            }

            return TryRecordInCurrentContext(observation);
        }

        private bool TryRecordInCurrentContext(ObservationDocument observation)
        {
            if (!IsPopulationObservation(observation))
            {
                return true;
            }

            var identity = CutIdentityOf(observation);
            if (_populationByCut.TryGetValue(identity, out var prior))
            {
                return !PopulationEvidenceConflicts(prior, observation.CityPopulation);
            }

            _populationByCut.Add(identity, observation.CityPopulation);
            return true;
        }

        private void SwitchContext(PopulationEvidenceContext context)
        {
            _populationByCut.Clear();
            _context = context;
        }

        private static PopulationEvidenceContext ContextOf(ObservationDocument observation) =>
            new(observation.SourceKind, observation.WorldId, observation.RunId);

        private static PopulationCutIdentity CutIdentityOf(ObservationDocument observation) =>
            new(observation.ObservationIndex, observation.PreviousDigest, observation.Boundary);

        private static bool IsPopulationObservation(ObservationDocument observation) =>
            observation.SourceKind == ObservationSourceKind.Core &&
            observation.Profile == ObservationProfileNames.DailyMapStockAndPopulation;
    }

    private enum CityBindingActionState
    {
        Hidden,
        Unlinked,
        Linked,
        Stale,
        Unavailable
    }

    private MainWindowViewModel(
        ObservationFileReader reader,
        ObservationChoice beforeChoice,
        ObservationChoice afterChoice,
        UiScalePreferenceStore scalePreferenceStore,
        ILiveHostSessionFactory? liveHostFactory = null,
        Func<TimeSpan, CancellationToken, Task>? liveDelay = null,
        CitySessionBindingStore? cityBindingStore = null,
        Func<string, CancellationToken, Task<ObservationDocument>>? readObservationFileAsync = null)
    {
        _reader = reader;
        _readObservationFileAsync = readObservationFileAsync ?? reader.ReadFileAsync;
        _scalePreferenceStore = scalePreferenceStore;
        _cityBindingStore = cityBindingStore ?? CitySessionBindingStore.CreateDefault();
        Live = new LiveSessionController(reader, liveHostFactory, liveDelay);
        Live.SetObservationAdmission(_populationCutEvidence.TryRecordLiveObservation);
        Live.ObservationCaptured += OnLiveObservationCaptured;
        Live.PropertyChanged += OnLivePropertyChanged;
        _uiScaleChoice = UiScalePreferenceStore.Options.Single(option => option.Percentage == scalePreferenceStore.Load());
        _beforeChoice = beforeChoice;
        _afterChoice = afterChoice;
        _observationChoices.Add(beforeChoice);
        if (!StringComparer.Ordinal.Equals(beforeChoice.Observation.RawDigest, afterChoice.Observation.RawDigest))
        {
            _observationChoices.Add(afterChoice);
        }

        RefreshEntities();
        SelectDefaultEntity();
        CompareSelectedObservations();
        RefreshCityBindingActions();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public LiveSessionController Live { get; }

    public IReadOnlyList<LiveObservationProfileOption> LiveObservationProfileOptions => LiveObservationProfileContract.Options;

    public LiveObservationProfileOption LiveObservationProfileChoice
    {
        get => _liveObservationProfileChoice;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (!Live.CanSelectProfile || !LiveObservationProfileContract.Options.Contains(value)) return;
            SetProperty(ref _liveObservationProfileChoice, value);
        }
    }

    public ObservableCollection<ObservationChoice> ObservationChoices => _observationChoices;

    public IReadOnlyList<UiScaleOption> UiScaleOptions => UiScalePreferenceStore.Options;

    public ObservableCollection<NavigationItem> EntityItems => _entityItems;

    public AtlasEntityKind NavigationKind => _navigationKind;

    public ImmutableArray<HexFact> MapHexes => CurrentObservation.Geography.Hexes;

    public ImmutableArray<MapMarker> MapMarkers => MapMarkerFactory.Build(CurrentObservation);

    public ObservationDocument CurrentObservation => _liveCurrentChoice?.Observation ?? _beforeChoice.Observation;

    public bool CanStepLiveSession => !_cityDocumentNavigationPending && Live.CanStep;
    public bool CanResumeLiveSession => !_cityDocumentNavigationPending && Live.CanResume;
    public string CityBindingStatus => _cityBindingStatus;
    public bool CanLinkSelectedCityDocument => _cityBindingActionState == CityBindingActionState.Unlinked;
    public bool CanOpenLinkedCityDocument => _cityBindingActionState == CityBindingActionState.Linked;
    public bool CanRelinkSelectedCityDocument => _cityBindingActionState is CityBindingActionState.Linked or CityBindingActionState.Stale;
    public bool HasSelectedLiveCity => _cityBindingActionState != CityBindingActionState.Hidden;
    internal CitySessionBindingStore CityBindingStore => _cityBindingStore;

    public int EntityCount => _entityItems.Count;

    public IEnumerable<InspectorFactViewModel> InspectorFacts
    {
        get
        {
            if (_selectedEntity is not { } key)
            {
                return [];
            }

            var observation = CurrentObservation;
            var populationCutIsStale = Live.IsStale && observation.CityPopulation is not null &&
                                       ReferenceEquals(_liveCurrentChoice?.Observation, observation);
            return WorldInspector.BuildFacts(observation, key).Select(fact => new InspectorFactViewModel(
                fact.Name,
                fact.DisplayValue,
                populationCutIsStale && fact.Availability == FactAvailability.Known &&
                (fact.Name is "Population aggregate" or "Population revision")
                    ? "STALE · LAST VALID CUT"
                    : AvailabilityLabel(fact.Availability)));
        }
    }

    public ImmutableArray<ObservationDifference> Differences => _comparison?.Differences ?? ImmutableArray<ObservationDifference>.Empty;

    public ImmutableArray<ComparisonDifferenceViewModel> ComparisonRows => _comparison is { IsComparable: true }
        ? _comparison.Differences.Select(ToComparisonRow).ToImmutableArray()
        : ImmutableArray<ComparisonDifferenceViewModel>.Empty;

    public string ComparisonPeriod => _comparison is null
        ? "Choose two observations"
        : $"{BoundaryLabel(BeforeChoice.Observation)} → {BoundaryLabel(AfterChoice.Observation)}";

    public string ComparisonHeadline => _comparison switch
    {
        null => "Select two observations",
        { IsComparable: false } => "Not comparable",
        { Differences.IsEmpty: true } when CurrentObservation.SourceKind == ObservationSourceKind.Core => "No observed difference",
        { Differences.Length: 1 } when CurrentObservation.SourceKind == ObservationSourceKind.Core => "1 observed difference",
        { } when CurrentObservation.SourceKind == ObservationSourceKind.Core => $"{_comparison.Differences.Length} observed differences",
        { Differences.IsEmpty: true } => "No value difference",
        { Differences.Length: 1 } => "1 observed value difference",
        _ => $"{_comparison.Differences.Length} observed value differences"
    };

    public string ComparisonScope => _comparison?.ScopeDescription ?? "Same source profile, run, and named capability scope required.";

    public string ComparisonSummary => _comparison?.Summary ?? "Choose two recorded boundaries to compare.";

    public string WorldHeaderTitle => CurrentObservation.SourceKind == ObservationSourceKind.Demo ? "Demo World" : "Recorded World";

    public string SourceBadgeLabel => CurrentObservation.SourceKind == ObservationSourceKind.Demo ? "DEMO DATA" : "CORE FORMAT";

    public UiScaleOption UiScaleChoice
    {
        get => _uiScaleChoice;
        set
        {
            if (!SetProperty(ref _uiScaleChoice, value))
            {
                return;
            }

            OnPropertyChanged(nameof(UiScalePercent));
            try
            {
                _scalePreferenceStore.Save(value.Percentage);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                StatusMessage = "Interface scale changed for this session; the preference could not be saved.";
                OnPropertyChanged(nameof(ViewSubtitle));
            }
        }
    }

    public int UiScalePercent => _uiScaleChoice.Percentage;

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public string ViewTitle => _navigationKind switch
    {
        AtlasEntityKind.World => "World overview",
        AtlasEntityKind.Hex => "Hex map",
        AtlasEntityKind.Location => "Locations",
        AtlasEntityKind.City => "Cities",
        _ => "World Atlas"
    };

    public string ViewSubtitle =>
        $"{CurrentObservation.WorldId}  ·  Day {CurrentObservation.Boundary.AbsoluteDay}  ·  completed sequence {CurrentObservation.Boundary.CompletedSequence}  ·  {StatusMessage}";

    public string WorldIdentityLine =>
        $"{CurrentObservation.WorldId} · Day {CurrentObservation.Boundary.AbsoluteDay} · sequence {CurrentObservation.Boundary.CompletedSequence}";

    public string MapFooter
    {
        get
        {
            var placed = CurrentObservation.PlacedHexes.Length;
            var unplaced = CurrentObservation.UnplacedHexes.Length;
            var placement = unplaced == 0 ? $"{placed} placed Hexes" : $"{placed} placed · {unplaced} unplaced Hex in list";
            return $"{placement} · arrow keys navigate visible Hexes";
        }
    }

    public string SelectedEntityTitle => _selectedEntity is { } key
        ? key.Kind switch
        {
            AtlasEntityKind.World => WorldHeaderTitle,
            AtlasEntityKind.Hex => $"Hex {key.SourceId}",
            AtlasEntityKind.Location => $"Location {key.SourceId}",
            AtlasEntityKind.City => WorldNavigator.GetCity(CurrentObservation, key.SourceId)?.Label is { Length: > 0 } cityLabel
                ? cityLabel
                : $"City {key.SourceId}",
            _ => key.SourceId
        }
        : "No selection";

    public string SelectedEntityKindLabel => _selectedEntity?.Kind.ToString().ToUpperInvariant() ?? "Select an entity";

    public string SelectedEntityIdentity => _selectedInspectorIdentity is { } identity
        ? $"{identity.WorldId} · {identity.Kind.ToString().ToLowerInvariant()} · {identity.SourceId}"
        : "Select a world entity to inspect.";

    public string? SelectedHexId
    {
        get => _selectedHexId;
        private set
        {
            if (SetProperty(ref _selectedHexId, value))
            {
                OnPropertyChanged(nameof(MapMarkers));
            }
        }
    }

    public NavigationItem? SelectedNavigationItem
    {
        get => _selectedNavigationItem;
        set => SetProperty(ref _selectedNavigationItem, value);
    }

    public ObservationChoice BeforeChoice
    {
        get => _beforeChoice;
        set
        {
            if (SetProperty(ref _beforeChoice, value))
            {
                OnPropertyChanged(nameof(CurrentObservation));
                OnPropertyChanged(nameof(MapHexes));
                OnPropertyChanged(nameof(MapMarkers));
                OnPropertyChanged(nameof(ViewSubtitle));
                OnPropertyChanged(nameof(WorldIdentityLine));
                OnPropertyChanged(nameof(MapFooter));
                OnPropertyChanged(nameof(WorldHeaderTitle));
                OnPropertyChanged(nameof(SourceBadgeLabel));
                OnPropertyChanged(nameof(SelectedEntityTitle));
                RefreshEntities();
                if (_selectedEntity is { } selected &&
                    _selectedInspectorIdentity is { } identity &&
                    StringComparer.Ordinal.Equals(identity.WorldId, CurrentObservation.WorldId) &&
                    identity.Kind == selected.Kind &&
                    StringComparer.Ordinal.Equals(identity.SourceId, selected.SourceId) &&
                    EntityExists(CurrentObservation, selected))
                {
                    SelectEntity(selected);
                }
                else
                {
                    SelectDefaultEntity();
                }

                CompareSelectedObservations();
            }
        }
    }

    public ObservationChoice AfterChoice
    {
        get => _afterChoice;
        set
        {
            if (SetProperty(ref _afterChoice, value))
            {
                CompareSelectedObservations();
            }
        }
    }

    public static MainWindowViewModel LoadBundledDemo(string fixtureDirectory, UiScalePreferenceStore? scalePreferenceStore = null)
        => LoadBundledDemoCore(fixtureDirectory, scalePreferenceStore, null, null, null, null);

    internal static MainWindowViewModel LoadBundledDemoForLiveTests(string fixtureDirectory,
        ILiveHostSessionFactory liveHostFactory, Func<TimeSpan, CancellationToken, Task>? liveDelay = null,
        CitySessionBindingStore? cityBindingStore = null,
        Func<string, CancellationToken, Task<ObservationDocument>>? readObservationFileAsync = null) =>
        LoadBundledDemoCore(fixtureDirectory, null, liveHostFactory, liveDelay, cityBindingStore,
            readObservationFileAsync);

    private static MainWindowViewModel LoadBundledDemoCore(string fixtureDirectory,
        UiScalePreferenceStore? scalePreferenceStore, ILiveHostSessionFactory? liveHostFactory,
        Func<TimeSpan, CancellationToken, Task>? liveDelay, CitySessionBindingStore? cityBindingStore,
        Func<string, CancellationToken, Task<ObservationDocument>>? readObservationFileAsync)
    {
        var reader = new ObservationFileReader();
        var firstPath = Path.Combine(fixtureDirectory, "observation-day-1.json");
        var secondPath = Path.Combine(fixtureDirectory, "observation-day-2.json");
        var first = reader.Read(File.ReadAllBytes(firstPath), firstPath);
        var second = reader.Read(File.ReadAllBytes(secondPath), secondPath);
        return new MainWindowViewModel(reader,
            new ObservationChoice("Day 1 · sequence 1", first),
            new ObservationChoice("Day 2 · sequence 2", second),
            scalePreferenceStore ?? new UiScalePreferenceStore(), liveHostFactory, liveDelay, cityBindingStore,
            readObservationFileAsync);
    }

    internal bool TryGetSelectedLiveCityContext(out CityLiveContext context)
    {
        context = null!;
        var observation = Live.CurrentObservation;
        if (observation is null || Live.State != LiveSessionState.Paused || !Live.IsSessionActive || !Live.CanStep ||
            !Live.HasLiveView || observation.SourceKind != ObservationSourceKind.Core ||
            observation.Profile is not (ObservationProfileNames.DailyMapAndStock or
                ObservationProfileNames.DailyMapStockAndPopulation) ||
            observation.Cities.Scope != "world-city-roster" ||
            observation.Cities.Coverage != CapabilityCoverage.Complete ||
            observation.Cities.BindingCoverage != CapabilityCoverage.Complete ||
            _selectedEntity is not { Kind: AtlasEntityKind.City } selected ||
            _selectedInspectorIdentity is not { } identity ||
            !StringComparer.Ordinal.Equals(identity.WorldId, observation.WorldId) ||
            identity.Kind != selected.Kind ||
            !StringComparer.Ordinal.Equals(identity.SourceId, selected.SourceId))
        {
            return false;
        }

        var matches = observation.Cities.Rows.Where(city => StringComparer.Ordinal.Equals(city.CityId, selected.SourceId))
            .Take(2).ToArray();
        if (matches.Length != 1)
        {
            return false;
        }

        context = new CityLiveContext(new CityBindingKey(observation.WorldId, observation.RunId, matches[0].CityId),
            matches[0].P8LocationId);
        return true;
    }

    internal void RefreshCityBindingActions()
    {
        var oldState = _cityBindingActionState;
        var oldStatus = _cityBindingStatus;
        if (!TryGetSelectedLiveCityContext(out var context))
        {
            _cityBindingActionState = CityBindingActionState.Hidden;
            _cityBindingStatus = string.Empty;
        }
        else
        {
            try
            {
                var binding = _cityBindingStore.Find(context.Key);
                if (binding is null)
                {
                    _cityBindingActionState = CityBindingActionState.Unlinked;
                    _cityBindingStatus = context.P8LocationId is null
                        ? "Unplaced · no P8 anchor · no City document linked"
                        : "No City document linked";
                }
                else if (_staleCityDocumentBindings.Contains(context.Key))
                {
                    _cityBindingActionState = CityBindingActionState.Stale;
                    _cityBindingStatus = context.P8LocationId is null
                        ? $"Unplaced · no P8 anchor · linked document {binding.DocumentId} is stale or unavailable; use Relink"
                        : $"Linked document {binding.DocumentId} is stale or unavailable; use Relink";
                }
                else
                {
                    _cityBindingActionState = CityBindingActionState.Linked;
                    _cityBindingStatus = context.P8LocationId is null
                        ? $"Unplaced · no P8 anchor · linked document {binding.DocumentId}"
                        : $"Linked document {binding.DocumentId}";
                }
            }
            catch (CitySessionBindingException)
            {
                _cityBindingActionState = CityBindingActionState.Unavailable;
                _cityBindingStatus = "City binding metadata is invalid; document actions are blocked.";
            }
        }

        if (oldState != _cityBindingActionState)
        {
            OnPropertyChanged(nameof(CanLinkSelectedCityDocument));
            OnPropertyChanged(nameof(CanOpenLinkedCityDocument));
            OnPropertyChanged(nameof(CanRelinkSelectedCityDocument));
            OnPropertyChanged(nameof(HasSelectedLiveCity));
        }

        if (!StringComparer.Ordinal.Equals(oldStatus, _cityBindingStatus))
        {
            OnPropertyChanged(nameof(CityBindingStatus));
        }
    }

    private void OnLivePropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        OnPropertyChanged(nameof(ViewSubtitle));
        OnPropertyChanged(nameof(CanStepLiveSession));
        OnPropertyChanged(nameof(CanResumeLiveSession));
        if (args.PropertyName == nameof(LiveSessionController.IsStale))
        {
            OnPropertyChanged(nameof(InspectorFacts));
        }

        RefreshCityBindingActions();
    }

    internal void SetCityDocumentNavigationPending(bool pending)
    {
        if (_cityDocumentNavigationPending == pending)
        {
            return;
        }

        _cityDocumentNavigationPending = pending;
        OnPropertyChanged(nameof(CanStepLiveSession));
        OnPropertyChanged(nameof(CanResumeLiveSession));
    }

    internal void MarkCityDocumentBindingStale(CityBindingKey key)
    {
        if (_staleCityDocumentBindings.Add(key))
        {
            RefreshCityBindingActions();
        }
    }

    internal void ClearCityDocumentBindingStale(CityBindingKey key)
    {
        if (_staleCityDocumentBindings.Remove(key))
        {
            RefreshCityBindingActions();
        }
    }

    private void OnLiveObservationCaptured(ObservationDocument current, ObservationDocument? previous)
    {
        var choice = new ObservationChoice(
            $"Live · Day {current.Boundary.AbsoluteDay} · sequence {current.Boundary.CompletedSequence}", current);
        _liveChoices.Add(choice);
        _observationChoices.Add(choice);
        _liveCurrentChoice = choice;

        if (previous is null)
        {
            BeforeChoice = choice;
            AfterChoice = choice;
        }
        else
        {
            var priorChoice = _liveChoices.LastOrDefault(candidate =>
                StringComparer.Ordinal.Equals(candidate.Observation.RawDigest, previous.RawDigest));
            if (priorChoice is null)
            {
                throw new InvalidOperationException("The prior live cut is not present in the Atlas presentation history.");
            }

            BeforeChoice = priorChoice;
            AfterChoice = choice;
        }

        while (_liveChoices.Count > 2)
        {
            var expired = _liveChoices[0];
            _liveChoices.RemoveAt(0);
            _observationChoices.Remove(expired);
        }

        RefreshEntities();
        if (_selectedEntity is { } selected && _selectedInspectorIdentity is { } identity &&
            StringComparer.Ordinal.Equals(identity.WorldId, CurrentObservation.WorldId) &&
            identity.Kind == selected.Kind && StringComparer.Ordinal.Equals(identity.SourceId, selected.SourceId) &&
            EntityExists(CurrentObservation, selected))
        {
            SelectEntity(selected);
        }
        else
        {
            SelectDefaultEntity();
        }

        StatusMessage = $"Live Lab · Day {current.Boundary.AbsoluteDay} · sequence {current.Boundary.CompletedSequence}";
        OnPropertyChanged(nameof(CurrentObservation));
        OnPropertyChanged(nameof(ViewSubtitle));
        OnPropertyChanged(nameof(WorldIdentityLine));
        OnPropertyChanged(nameof(MapHexes));
        OnPropertyChanged(nameof(MapMarkers));
        OnPropertyChanged(nameof(MapFooter));
        OnPropertyChanged(nameof(WorldHeaderTitle));
        OnPropertyChanged(nameof(SourceBadgeLabel));
        OnPropertyChanged(nameof(SelectedEntityTitle));
        OnPropertyChanged(nameof(InspectorFacts));
    }

    private void ClearLivePresentation()
    {
        foreach (var choice in _liveChoices)
        {
            _observationChoices.Remove(choice);
        }

        _liveChoices.Clear();
        // Presentation reset does not end the source/world/run evidence lifecycle.
        if (_liveCurrentChoice is null) return;
        _liveCurrentChoice = null;
        OnPropertyChanged(nameof(CurrentObservation));
        OnPropertyChanged(nameof(MapHexes));
        OnPropertyChanged(nameof(MapMarkers));
        OnPropertyChanged(nameof(ViewSubtitle));
        OnPropertyChanged(nameof(WorldIdentityLine));
        OnPropertyChanged(nameof(MapFooter));
        OnPropertyChanged(nameof(WorldHeaderTitle));
        OnPropertyChanged(nameof(SourceBadgeLabel));
        OnPropertyChanged(nameof(SelectedEntityTitle));
        RefreshEntities();
        SelectDefaultEntity();
    }

    public void SetNavigationKind(AtlasEntityKind kind)
    {
        if (_navigationKind == kind)
        {
            return;
        }

        _navigationKind = kind;
        OnPropertyChanged(nameof(NavigationKind));
        OnPropertyChanged(nameof(ViewTitle));
        RefreshEntities();
        var next = _entityItems.FirstOrDefault();
        if (next is not null)
        {
            SelectEntity(next.Key);
        }
        else if (kind == AtlasEntityKind.World)
        {
            SelectEntity(new AtlasEntityKey(AtlasEntityKind.World, CurrentObservation.WorldId));
        }
    }

    public void SelectEntity(AtlasEntityKey key)
    {
        _selectedEntity = key;
        _selectedInspectorIdentity = new InspectorSelectionIdentity(
            CurrentObservation.WorldId, key.Kind, key.SourceId);
        if (_navigationKind != key.Kind)
        {
            _navigationKind = key.Kind;
            OnPropertyChanged(nameof(NavigationKind));
            OnPropertyChanged(nameof(ViewTitle));
            RefreshEntities();
        }

        SelectedNavigationItem = _entityItems.FirstOrDefault(item => item.Key == key);
        SelectedHexId = WorldNavigator.ResolveAnchorHexId(CurrentObservation, key);
        OnPropertyChanged(nameof(SelectedEntityTitle));
        OnPropertyChanged(nameof(SelectedEntityKindLabel));
        OnPropertyChanged(nameof(SelectedEntityIdentity));
        OnPropertyChanged(nameof(InspectorFacts));
        OnPropertyChanged(nameof(ViewSubtitle));
        RefreshCityBindingActions();
    }

    public void SelectMapHex(string hexId) => SelectEntity(new AtlasEntityKey(AtlasEntityKind.Hex, hexId));

    public async Task<bool> LoadObservationFileAsync(string path, CancellationToken cancellationToken = default)
    {
        try
        {
            var observation = await _readObservationFileAsync(path, cancellationToken).ConfigureAwait(true);
            if (_observationChoices.Any(existing => HasConflictingPopulationCut(existing.Observation, observation)) ||
                _populationCutEvidence.ConflictsWith(observation))
            {
                StatusMessage = "Load failed; conflicting population values or revisions were supplied for the same Core completed cut. The active observation remains unchanged.";
                OnPropertyChanged(nameof(ViewSubtitle));
                return false;
            }

            if (Live.IsSessionActive)
            {
                StatusMessage = "Load cancelled; a live session became active while the observation was being read. The live cut and selection remain unchanged.";
                OnPropertyChanged(nameof(ViewSubtitle));
                return false;
            }

            if (!_populationCutEvidence.TryRecordImportedObservation(observation, Live.IsSessionActive))
            {
                StatusMessage = "Load failed; conflicting population values or revisions were supplied for the same Core completed cut. The active observation remains unchanged.";
                OnPropertyChanged(nameof(ViewSubtitle));
                return false;
            }

            ClearLivePresentation();
            var duplicate = _observationChoices.FirstOrDefault(existing =>
                StringComparer.Ordinal.Equals(existing.Observation.RawDigest, observation.RawDigest));
            if (duplicate is not null)
            {
                if (observation.SourceKind == ObservationSourceKind.Core)
                {
                    var otherChoices = _observationChoices.Where(existing => !ReferenceEquals(existing, duplicate)).ToArray();
                    var predecessor = otherChoices.FirstOrDefault(existing =>
                        _comparer.Compare(existing.Observation, duplicate.Observation).IsComparable);
                    var successor = predecessor is null
                        ? otherChoices.FirstOrDefault(existing => _comparer.Compare(duplicate.Observation, existing.Observation).IsComparable)
                        : null;
                    if (predecessor is not null)
                    {
                        BeforeChoice = predecessor;
                        AfterChoice = duplicate;
                    }
                    else if (successor is not null)
                    {
                        BeforeChoice = duplicate;
                        AfterChoice = successor;
                    }
                    else
                    {
                        BeforeChoice = duplicate;
                        AfterChoice = duplicate;
                    }

                    StatusMessage = predecessor is not null || successor is not null
                        ? "Selected the already loaded Core-profile observation and its adjacent recorded cut; no duplicate choice was added."
                        : "Selected the already loaded Core-profile observation; no adjacent recorded cut is loaded, and no duplicate choice was added.";
                }
                else
                {
                    BeforeChoice = duplicate;
                    StatusMessage = $"Opened validated Demo observation · {Path.GetFileName(path)}; already loaded, no duplicate choice was added.";
                }

                CompareSelectedObservations();
                OnPropertyChanged(nameof(ViewSubtitle));
                return true;
            }

            var priorChoices = _observationChoices.ToArray();
            var choice = new ObservationChoice(ChoiceLabel(observation), observation);
            _observationChoices.Add(choice);
            if (observation.SourceKind == ObservationSourceKind.Core)
            {
                var predecessor = priorChoices.FirstOrDefault(existing =>
                    _comparer.Compare(existing.Observation, observation).IsComparable);
                var successor = predecessor is null
                    ? priorChoices.FirstOrDefault(existing => _comparer.Compare(observation, existing.Observation).IsComparable)
                    : null;
                if (predecessor is not null)
                {
                    BeforeChoice = predecessor;
                    AfterChoice = choice;
                    StatusMessage = "Opened validated Core-profile observation and selected its adjacent recorded cuts.";
                }
                else if (successor is not null)
                {
                    BeforeChoice = choice;
                    AfterChoice = successor;
                    StatusMessage = "Opened validated Core-profile observation and selected its adjacent recorded cuts.";
                }
                else
                {
                    BeforeChoice = choice;
                    AfterChoice = choice;
                    StatusMessage = "Opened validated Core-profile observation; open its adjacent cut to compare.";
                }
            }
            else
            {
                BeforeChoice = choice;
                StatusMessage = $"Opened validated Demo observation · {Path.GetFileName(path)}";
            }

            CompareSelectedObservations();
            OnPropertyChanged(nameof(ViewSubtitle));
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ObservationValidationException)
        {
            StatusMessage = $"Load failed; last good observation remains active. {exception.Message}";
            OnPropertyChanged(nameof(ViewSubtitle));
            return false;
        }
    }

    private static bool HasConflictingPopulationCut(ObservationDocument existing, ObservationDocument incoming)
    {
        if (existing.SourceKind != ObservationSourceKind.Core || incoming.SourceKind != ObservationSourceKind.Core ||
            existing.Profile != ObservationProfileNames.DailyMapStockAndPopulation ||
            incoming.Profile != ObservationProfileNames.DailyMapStockAndPopulation ||
            !StringComparer.Ordinal.Equals(existing.WorldId, incoming.WorldId) ||
            !StringComparer.Ordinal.Equals(existing.RunId, incoming.RunId) ||
            existing.ObservationIndex != incoming.ObservationIndex ||
            !StringComparer.Ordinal.Equals(existing.PreviousDigest, incoming.PreviousDigest) ||
            existing.Boundary != incoming.Boundary)
        {
            return false;
        }

        return PopulationEvidenceConflicts(existing.CityPopulation, incoming.CityPopulation);
    }

    private static bool PopulationEvidenceConflicts(
        CityPopulationCapability? existingPopulation,
        CityPopulationCapability? incomingPopulation) =>
        existingPopulation is null || incomingPopulation is null ||
        !StringComparer.Ordinal.Equals(existingPopulation.Scope, incomingPopulation.Scope) ||
        existingPopulation.Coverage != incomingPopulation.Coverage ||
        !existingPopulation.Rows.SequenceEqual(incomingPopulation.Rows);

    public ObservationComparison CompareSelectedObservations()
    {
        _comparison = _comparer.Compare(BeforeChoice.Observation, AfterChoice.Observation);
        OnPropertyChanged(nameof(Differences));
        OnPropertyChanged(nameof(ComparisonHeadline));
        OnPropertyChanged(nameof(ComparisonScope));
        OnPropertyChanged(nameof(ComparisonSummary));
        OnPropertyChanged(nameof(ComparisonPeriod));
        OnPropertyChanged(nameof(ComparisonRows));
        return _comparison;
    }

    public void SelectComparisonEntity(ComparisonDifferenceViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (_comparison is { IsComparable: true } && EntityExists(CurrentObservation, row.TargetEntity))
        {
            SelectEntity(row.TargetEntity);
        }
    }

    private ComparisonDifferenceViewModel ToComparisonRow(ObservationDifference difference)
    {
        var before = BeforeChoice.Observation;
        var after = AfterChoice.Observation;
        var scope = before.CityMarketStock.Scope;
        var cityId = difference.CityId;
        var itemLabel = difference.Metric == ObservationMetric.CityPopulation
            ? "population aggregate"
            : HumanizeIdentifier(scope.ItemDefinitionId);
        var beforeValue = difference.Before.DisplayValue;
        var afterValue = difference.After.DisplayValue;
        var delta = difference.Before.Availability == FactAvailability.Known &&
                    difference.After.Availability == FactAvailability.Known &&
                    TryGetNumericValue(difference.Before.Value, out var beforeQuantity) &&
                    TryGetNumericValue(difference.After.Value, out var afterQuantity)
            ? FormatDelta(afterQuantity - beforeQuantity)
            : before.SourceKind == ObservationSourceKind.Core ? "No delta" : "Unavailable";
        var availability = before.SourceKind == ObservationSourceKind.Core
            ? difference.Before.Availability != difference.After.Availability
                ? $"Observed difference in row presence: {RowPresence(difference.Before)} → {RowPresence(difference.After)}; no quantity or cause was inferred."
                : "Observed difference · causal events are not covered."
            : difference.Before.Availability == FactAvailability.Known && difference.After.Availability == FactAvailability.Known
                ? "Observed value difference · causal events are not covered"
                : $"Availability: {AvailabilityLabel(difference.Before.Availability)} → {AvailabilityLabel(difference.After.Availability)}; no value was inferred.";
        var deltaLabel = before.SourceKind == ObservationSourceKind.Core &&
                         difference.Before.Availability != difference.After.Availability
            ? "NO DELTA INFERRED"
            : "OBSERVED DELTA";

        return new ComparisonDifferenceViewModel(
            before.SourceKind == ObservationSourceKind.Core
                ? $"Observed difference · City {cityId} — {itemLabel}"
                : $"City {cityId} — {itemLabel}",
            $"{BoundaryDayLabel(before)} = {beforeValue}",
            $"{BoundaryDayLabel(after)} = {afterValue}",
            delta,
            deltaLabel,
            availability,
            new AtlasEntityKey(AtlasEntityKind.City, cityId));
    }

    private static bool TryGetNumericValue(object? value, out decimal numeric) => value switch
    {
        int integer => Assign(integer, out numeric),
        long longInteger => Assign(longInteger, out numeric),
        decimal decimalValue => Assign(decimalValue, out numeric),
        _ => Assign(null, out numeric)
    };

    private static bool Assign(decimal? value, out decimal numeric)
    {
        numeric = value.GetValueOrDefault();
        return value.HasValue;
    }

    private static string BoundaryLabel(ObservationDocument observation) =>
        $"Day {observation.Boundary.AbsoluteDay} · sequence {observation.Boundary.CompletedSequence}";

    private static string ChoiceLabel(ObservationDocument observation) => observation.SourceKind == ObservationSourceKind.Demo
        ? $"{BoundaryLabel(observation)} · opened"
        : $"Core · {BoundaryLabel(observation)}";

    private static string BoundaryDayLabel(ObservationDocument observation) =>
        $"Day {observation.Boundary.AbsoluteDay}";

    private static string HumanizeIdentifier(string identifier) => string.Join(' ', identifier
        .Split(['-', '_', ' '], StringSplitOptions.RemoveEmptyEntries)
        .Select(part => char.ToUpperInvariant(part[0]) + part[1..]));

    private static string FormatDelta(decimal delta) => delta > 0
        ? $"+{delta.ToString(System.Globalization.CultureInfo.InvariantCulture)}"
        : delta.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private void RefreshEntities()
    {
        _entityItems.Clear();
        foreach (var item in WorldNavigator.List(CurrentObservation, _navigationKind))
        {
            _entityItems.Add(item);
        }

        OnPropertyChanged(nameof(EntityItems));
        OnPropertyChanged(nameof(EntityCount));
    }

    private void SelectDefaultEntity()
    {
        if (_navigationKind == AtlasEntityKind.World)
        {
            SelectEntity(new AtlasEntityKey(AtlasEntityKind.World, CurrentObservation.WorldId));
            return;
        }

        var first = _entityItems.FirstOrDefault();
        if (first is not null)
        {
            SelectEntity(first.Key);
        }
        else
        {
            SelectEntity(new AtlasEntityKey(AtlasEntityKind.World, CurrentObservation.WorldId));
        }
    }

    private static bool EntityExists(ObservationDocument observation, AtlasEntityKey key) =>
        WorldNavigator.List(observation, key.Kind).Any(item => item.Key == key);

    private static string AvailabilityLabel(FactAvailability availability) => availability switch
    {
        FactAvailability.Known => "KNOWN",
        FactAvailability.Unknown => "UNKNOWN",
        FactAvailability.NotCovered => "NOT COVERED",
        FactAvailability.NotApplicable => "NOT APPLICABLE",
        _ => "UNKNOWN"
    };

    private static string RowPresence(FactValue fact) => fact.Availability == FactAvailability.Known ? "present" : "absent";

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
