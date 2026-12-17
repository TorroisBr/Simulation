using Dungeon.Core;

namespace Dungeon.ProjectFiles;

public sealed class ProjectCompatibility
{
    public bool CanRegenerate { get; }
    public string Message { get; }
    public ProjectCompatibility(bool canRegenerate, string message) { CanRegenerate = canRegenerate; Message = message; }
}

public sealed class LoadedProject
{
    public DungeonDocument Document { get; }
    public ProjectCompatibility Compatibility { get; }
    public LoadedProject(DungeonDocument document, ProjectCompatibility compatibility) { Document = document; Compatibility = compatibility; }
}

public sealed class StudioProjectService
{
    private readonly ProjectJsonCodec _codec;
    public StudioProjectService(ProjectJsonCodec codec) => _codec = codec;

    public OperationResult<DungeonDocument> Generate(long seed, LoadedCorePack pack)
    {
        var draft = DungeonCombGenerator.Generate(seed, pack.Rules);
        if (!draft.Success || draft.Value == null) return OperationResult<DungeonDocument>.Fail(draft.Diagnostics);
        var document = _codec.FinalizeGeneration(draft.Value);
        return OperationResult<DungeonDocument>.Ok(document);
    }

    public OperationResult<DungeonDocument> Generate(long seed, LoadedCorePack pack, DungeonGenerationProfile profile)
    {
        if (profile == DungeonGenerationProfile.Crypt) return GenerateCrypt(seed, pack);
        var draft = NetworkDungeonGenerator.Generate(seed, pack.Rules, profile);
        if (!draft.Success || draft.Value == null) return OperationResult<DungeonDocument>.Fail(draft.Diagnostics);
        var document = _codec.FinalizeGeneration(draft.Value);
        return OperationResult<DungeonDocument>.Ok(document);
    }

    public OperationResult<DungeonDocument> GenerateSpatial(long seed, LoadedCorePack pack, DungeonGenerationProfile profile)
    {
        var draft = SpatialNetworkDungeonGenerator.Generate(seed, pack.Rules, profile);
        if (!draft.Success || draft.Value == null) return OperationResult<DungeonDocument>.Fail(draft.Diagnostics);
        return OperationResult<DungeonDocument>.Ok(_codec.FinalizeGeneration(draft.Value));
    }

    public OperationResult<DungeonDocument> GenerateCrypt(long seed, LoadedCorePack pack)
    {
        var draft = CryptDungeonGenerator.Generate(seed, pack.Rules);
        if (!draft.Success || draft.Value == null) return OperationResult<DungeonDocument>.Fail(draft.Diagnostics);
        return OperationResult<DungeonDocument>.Ok(_codec.FinalizeGeneration(draft.Value));
    }

    public DungeonDocument CreateBlank()
    {
        var projectId = EditorIdentity.NewOpaqueId("project");
        var floorId = "floor-ground-v1-" + Guid.NewGuid().ToString("N");
        var packLock = Array.Empty<PackLockEntry>();
        var lockFingerprint = DeterministicEncoding.ComputePackLockFingerprint(packLock);
        var requestDigest = DeterministicEncoding.Hex(DeterministicEncoding.Hash(
            DeterministicEncoding.Utf8("dungeon-studio-manual-project/v1"),
            DeterministicEncoding.Utf8(projectId)));
        var origin = new GenerationOrigin("studio.manual", 1, "manual-v1", "studio.blank", 0,
            requestDigest, lockFingerprint, string.Empty);
        var appearance = new MapAppearance("studio.parchment", "#f4f0e6", "#d9c49c", "#e6d5b2",
            "#473827", "#8a4f22", "#292720", "#c9b999");
        var draft = new DungeonDocument(projectId, "Untitled Dungeon", origin, packLock, appearance,
            new[] { new FloorModel(floorId, 0, "Ground") }, Array.Empty<RoomModel>(), string.Empty, string.Empty,
            Array.Empty<ConnectionModel>(), Array.Empty<CorridorModel>(), Array.Empty<DoorModel>(), schemaVersion: 2,
            geometryProfile: "simple-polygon-single-floor/v1", documentState: DungeonDocumentState.Draft);
        return _codec.FinalizeGeneration(draft);
    }

    public OperationResult<DungeonDocument> Regenerate(DungeonDocument current, LoadedCorePack pack)
    {
        if (current.SchemaVersion == 6)
            return OperationResult<DungeonDocument>.Fail(new Diagnostic("generation.authored-project", "schemaVersion",
                "Save and close this authored project before generating a separate project."));
        var compatibility = AssessCompatibility(current, pack);
        if (!compatibility.CanRegenerate)
            return OperationResult<DungeonDocument>.Fail(new Diagnostic("generation.provenance", "origin", compatibility.Message));
        if (current.Origin.GeneratorId == DungeonCombGenerator.GeneratorId
            && current.Origin.GeneratorVersion == DungeonCombGenerator.GeneratorVersion)
            return Generate(current.Origin.Seed, pack);
        if (CryptDungeonGenerator.TryGetProfile(current.Origin.GeneratorId, current.Origin.GeneratorVersion, out _))
            return GenerateCrypt(current.Origin.Seed, pack);
        if (NetworkDungeonGenerator.TryGetProfile(current.Origin.GeneratorId, current.Origin.GeneratorVersion, out var profile))
            return Generate(current.Origin.Seed, pack, profile);
        if (SpatialNetworkDungeonGenerator.TryGetProfile(current.Origin.GeneratorId, current.Origin.GeneratorVersion, out profile))
            return GenerateSpatial(current.Origin.Seed, pack, profile);
        return OperationResult<DungeonDocument>.Fail(new Diagnostic("generation.provenance", "origin",
            "The recorded generator is unavailable."));
    }

    public ProjectCompatibility AssessCompatibility(DungeonDocument document, LoadedCorePack? pack)
    {
        if (string.Equals(document.Origin.GeneratorId, "studio.manual", StringComparison.Ordinal))
            return new ProjectCompatibility(false, "Manual project; regeneration is unavailable. The map remains editable.");
        if (pack == null) return new ProjectCompatibility(false, "Generation is unavailable because the required content pack is not loaded. The materialized map remains editable.");
        var lockEntry = document.PackLock.SingleOrDefault(entry => entry.PackId == "org.simulation.core");
        if (lockEntry == null || lockEntry.Version != "1.0.0" || lockEntry.Sha256 != pack.PackHash)
            return new ProjectCompatibility(false, "The exact content pack lock is unavailable. The materialized map remains editable.");
        var isComb = document.Origin.GeneratorId == DungeonCombGenerator.GeneratorId
            && document.Origin.GeneratorVersion == DungeonCombGenerator.GeneratorVersion;
        var isNetwork = NetworkDungeonGenerator.TryGetProfile(document.Origin.GeneratorId,
            document.Origin.GeneratorVersion, out _);
        var isSpatialNetwork = SpatialNetworkDungeonGenerator.TryGetProfile(document.Origin.GeneratorId,
            document.Origin.GeneratorVersion, out _);
        var isCrypt = CryptDungeonGenerator.TryGetProfile(document.Origin.GeneratorId,
            document.Origin.GeneratorVersion, out _);
        var rulesMatch = isCrypt
            ? document.Origin.RulesRevision == CryptDungeonGenerator.ProfileRulesRevision
                && pack.Rules.RulesRevision == CryptDungeonGenerator.PackRulesRevision
            : document.Origin.RulesRevision == pack.Rules.RulesRevision;
        if ((!isComb && !isNetwork && !isSpatialNetwork && !isCrypt)
            || document.Origin.DungeonTypeId != pack.Rules.DungeonTypeId || !rulesMatch)
            return new ProjectCompatibility(false, "The recorded generator or rules are unavailable. The materialized map remains editable.");
        var regenerated = GenerateForOrigin(document, pack);
        if (!regenerated.Success || regenerated.Value == null)
            return new ProjectCompatibility(false, "The recorded input no longer generates a valid map. The materialized map remains editable.");
        if (!string.Equals(regenerated.Value.Origin.RequestDigest, document.Origin.RequestDigest, StringComparison.Ordinal)
            || !string.Equals(regenerated.Value.Origin.GenerationResultDigest, document.Origin.GenerationResultDigest, StringComparison.Ordinal))
            return new ProjectCompatibility(false, "Generator provenance does not match the materialized project's recorded origin. Regeneration is disabled.");
        return new ProjectCompatibility(true, "Content pack and generator provenance match this project.");
    }

    private OperationResult<DungeonDocument> GenerateForOrigin(DungeonDocument document, LoadedCorePack pack)
    {
        if (document.Origin.GeneratorId == DungeonCombGenerator.GeneratorId
            && document.Origin.GeneratorVersion == DungeonCombGenerator.GeneratorVersion)
            return Generate(document.Origin.Seed, pack);
        if (CryptDungeonGenerator.TryGetProfile(document.Origin.GeneratorId, document.Origin.GeneratorVersion, out _))
            return GenerateCrypt(document.Origin.Seed, pack);
        return NetworkDungeonGenerator.TryGetProfile(document.Origin.GeneratorId,
            document.Origin.GeneratorVersion, out var profile)
            ? Generate(document.Origin.Seed, pack, profile)
            : SpatialNetworkDungeonGenerator.TryGetProfile(document.Origin.GeneratorId,
                document.Origin.GeneratorVersion, out profile)
                ? GenerateSpatial(document.Origin.Seed, pack, profile)
            : OperationResult<DungeonDocument>.Fail(new Diagnostic("generation.provenance", "origin",
                "The recorded generator is unavailable."));
    }

    public byte[] SaveBytes(DungeonDocument document) => _codec.WriteCanonical(document);
    public OperationResult<DungeonDocument> Read(byte[] bytes) => _codec.ReadAndValidate(bytes);
    public byte[] SaveAuthoringBytes(DungeonDocument document) => _codec.WriteAuthoringDocument(document);
    public OperationResult<DungeonDocument> ReadForAuthoring(byte[] bytes) => _codec.ReadForAuthoring(bytes);
}
