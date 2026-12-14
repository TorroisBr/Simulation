using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Dungeon.Core;
using Dungeon.ProjectFiles;

internal static class ComparativeGenerationCorpus
{
    private const string ReportFormat = "dungeon.studio.comparative-generation-corpus";
    private const int ReportVersion = 1;
    private const string ExpectedPackId = "org.simulation.core";
    private const string ExpectedPackVersion = "1.0.0";
    private const string ExpectedDungeonTypeId = "org.simulation.core:dungeon-type/classic";
    private const string ExpectedRulesRevision = "studio.comb/v1";
    private const string ExpectedManifestSha256 = "2e97c550fe0c1f895caa1abf8294fb6882feebfb9032bb6e68d22802ef11d7e9";
    private const string ExpectedCoreSha256 = "9898b070d63dd93aad4e019ff3febbf3c3bfa6fbf90b34672df8a83b637acf58";
    private const string ExpectedPackSha256 = "e921d249bafa2e5f326984e16a23d9226a62376ed277b8fc675c0ac87a609608";
    private const string ExpectedLockFingerprint = "4715e264cf5fb062293fff0246cbab14247060187a0239d739850ee5d7472155";
    private const int ExpectedPassageWidthCm = 200;

    private static readonly long[] Seeds =
    {
        long.MinValue, -42, -21, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 42, 46, long.MaxValue
    };

    private static readonly ProfileSpec[] Profiles =
    {
        new("branching-v1", "studio.network.branching", 1,
            "Generate(seed, pack, DungeonGenerationProfile.Branching)",
            "Branching", static (service, seed, pack) => service.Generate(seed, pack, DungeonGenerationProfile.Branching)),
        new("branching-v2", "studio.network.branching", 2,
            "GenerateSpatial(seed, pack, DungeonGenerationProfile.Branching)",
            "Branching", static (service, seed, pack) => service.GenerateSpatial(seed, pack, DungeonGenerationProfile.Branching)),
        new("comb-v1", "studio.comb", 1,
            "Generate(seed, pack)", null,
            static (service, seed, pack) => service.Generate(seed, pack)),
        new("looped-v1", "studio.network.looped", 1,
            "Generate(seed, pack, DungeonGenerationProfile.Looped)",
            "Looped", static (service, seed, pack) => service.Generate(seed, pack, DungeonGenerationProfile.Looped)),
        new("looped-v2", "studio.network.looped", 2,
            "GenerateSpatial(seed, pack, DungeonGenerationProfile.Looped)",
            "Looped", static (service, seed, pack) => service.GenerateSpatial(seed, pack, DungeonGenerationProfile.Looped))
    };

    public static int RunSelfTests()
    {
        var checks = new CorpusChecks();
        ValidateCaseMatrix(checks);
        ValidateParallelAndIsolatedGraphMetrics(checks);
        ValidateTranslatedGeometry(checks);
        ValidateFailedPublicationIsPrivate(checks);
        Console.WriteLine($"PASS: {checks.Count} comparative-corpus assertions");
        return 0;
    }

    public static int Run(string[] args, LoadedCorePack pack, ProjectJsonCodec codec, StudioProjectService projects)
    {
        var options = ParseOptions(args);
        if (options.TryGetValue("--culture", out var cultureName))
        {
            var culture = CultureInfo.GetCultureInfo(cultureName);
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
        }

        var repositoryRoot = Path.GetFullPath(Required(options, "--repository-root"));
        var outputDirectory = Path.GetFullPath(Required(options, "--output"));
        var sdkVersion = Required(options, "--sdk-version");
        if (!string.Equals(sdkVersion, "10.0.404", StringComparison.Ordinal))
            throw new InvalidOperationException($"The reviewed corpus requires SDK 10.0.404; received '{sdkVersion}'.");

        var packInfo = VerifyPinnedPack(repositoryRoot, pack);
        var producer = CaptureProducer(repositoryRoot, sdkVersion);
        var results = new List<CaseResult>(Profiles.Length * Seeds.Length);
        foreach (var profile in Profiles.OrderBy(item => item.Key, StringComparer.Ordinal))
        foreach (var seed in Seeds.OrderBy(value => value))
        {
            var outcome = profile.Generate(projects, seed, pack);
            if (!outcome.Success)
            {
                if (outcome.Value != null)
                    throw new InvalidOperationException($"{profile.Key}/{FormatSeed(seed)} returned a value on failure.");
            results.Add(new CaseResult(profile, seed, outcome.Diagnostics
                    .Select(diagnostic => new DiagnosticRecord(diagnostic.Code, diagnostic.Path))
                    .OrderBy(diagnostic => diagnostic.Code, StringComparer.Ordinal)
                .ThenBy(diagnostic => diagnostic.Path, StringComparer.Ordinal)
                    .ToArray(), null, null));
                continue;
            }

            if (outcome.Value == null)
                throw new InvalidOperationException($"{profile.Key}/{FormatSeed(seed)} reported success without a document.");
            var document = outcome.Value;
            VerifyGeneratedIdentity(profile, seed, document);
            RequireStrictlyValidated(document, $"{profile.Key}/{FormatSeed(seed)} generated document");
            var canonicalBytes = codec.WriteCanonical(document);
            var reopened = codec.ReadAndValidate(canonicalBytes);
            if (!reopened.Success || reopened.Value == null)
                throw new InvalidOperationException($"{profile.Key}/{FormatSeed(seed)} canonical bytes did not reopen: {FormatDiagnostics(reopened.Diagnostics)}");
            RequireStrictlyValidated(reopened.Value, $"{profile.Key}/{FormatSeed(seed)} reopened document");
            var roundTripBytes = codec.WriteCanonical(reopened.Value);
            if (!canonicalBytes.AsSpan().SequenceEqual(roundTripBytes))
                throw new InvalidOperationException($"{profile.Key}/{FormatSeed(seed)} canonical round trip changed bytes.");
            if (canonicalBytes.Length > DocumentLimits.MaxProjectBytes)
                throw new InvalidOperationException($"{profile.Key}/{FormatSeed(seed)} exceeded the native project size cap.");

            var metrics = Measure(document);
            var doc = new DocumentRecord(document, canonicalBytes, Hash(canonicalBytes));
            results.Add(new CaseResult(profile, seed, Array.Empty<DiagnosticRecord>(), doc, metrics));
        }

        ValidateCompleteMatrix(results);
        var indexBytes = WriteIndex(producer, packInfo, results);
        var summaryBytes = new UTF8Encoding(false).GetBytes(WriteSummary(producer, packInfo, results));

        PublishFreshDirectory(outputDirectory, stagingDirectory =>
        {
            foreach (var result in results.Where(item => item.Seed == 42 && item.Document != null))
            {
                var relativePath = NativePath(result.Profile.Key, result.Seed);
                var target = Path.Combine(stagingDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.WriteAllBytes(target, result.Document!.CanonicalBytes);
            }
            File.WriteAllBytes(Path.Combine(stagingDirectory, "corpus-index.json"), indexBytes);
            File.WriteAllBytes(Path.Combine(stagingDirectory, "SUMMARY.md"), summaryBytes);
        });

        var generated = results.Count(item => item.Document != null);
        var failed = results.Count - generated;
        Console.WriteLine($"PASS: attempted {results.Count}; generated {generated}; generation-failed {failed}");
        Console.WriteLine("Index SHA-256: " + Hash(indexBytes));
        Console.WriteLine("Output: " + outputDirectory);
        return 0;
    }

    private static Dictionary<string, string> ParseOptions(string[] args)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = 0; index < args.Length; index++)
        {
            var name = args[index];
            if (name is not ("--comparison-corpus" or "--repository-root" or "--output" or "--sdk-version" or "--culture"))
                throw new ArgumentException("Unknown comparative-corpus argument: " + name);
            if (name == "--comparison-corpus") continue;
            if (index + 1 >= args.Length) throw new ArgumentException("Missing value for " + name);
            if (!result.TryAdd(name, args[++index])) throw new ArgumentException("Duplicate argument: " + name);
        }
        return result;
    }

    private static string Required(IReadOnlyDictionary<string, string> options, string key) =>
        options.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new ArgumentException("Required argument is missing: " + key);

    private static PackRecord VerifyPinnedPack(string repositoryRoot, LoadedCorePack pack)
    {
        var contentDirectory = Path.Combine(repositoryRoot, "DungeonStudio", "content", "core");
        var manifestBytes = File.ReadAllBytes(Path.Combine(contentDirectory, "manifest.json"));
        var coreBytes = File.ReadAllBytes(Path.Combine(contentDirectory, "core.json"));
        var manifestHash = Hash(manifestBytes);
        var coreHash = Hash(coreBytes);
        if (manifestHash != ExpectedManifestSha256 || coreHash != ExpectedCoreSha256
            || pack.PackHash != ExpectedPackSha256
            || pack.Rules.PackLockFingerprint != ExpectedLockFingerprint
            || pack.Rules.DungeonTypeId != ExpectedDungeonTypeId
            || pack.Rules.RulesRevision != ExpectedRulesRevision
            || pack.Rules.PackLock.Count != 1
            || pack.Rules.PackLock[0].PackId != ExpectedPackId
            || pack.Rules.PackLock[0].Version != ExpectedPackVersion
            || pack.Rules.PackLock[0].Sha256 != ExpectedPackSha256)
            throw new InvalidOperationException("The loaded content pack does not match the reviewed corpus pins.");

        return new PackRecord(ExpectedPackId, ExpectedPackVersion, ExpectedDungeonTypeId, ExpectedRulesRevision,
            manifestHash, coreHash, pack.PackHash, pack.Rules.PackLockFingerprint);
    }

    private static ProducerRecord CaptureProducer(string repositoryRoot, string sdkVersion)
    {
        var status = RunGit(repositoryRoot, "status", "--porcelain=v1");
        if (!string.IsNullOrEmpty(status))
            throw new InvalidOperationException("The repository must be clean before a corpus run so its producer commit is exact.");
        var branch = RunGit(repositoryRoot, "branch", "--show-current");
        if (branch != "codex/dungeon/studio")
            throw new InvalidOperationException("Corpus execution requires local branch codex/dungeon/studio; current branch is '" + branch + "'.");

        var commit = RunGit(repositoryRoot, "rev-parse", "HEAD");
        var generatorTree = RunGit(repositoryRoot, "rev-parse", "HEAD:DungeonStudio/src/Dungeon.Core");
        var projectFilesTree = RunGit(repositoryRoot, "rev-parse", "HEAD:DungeonStudio/src/Dungeon.ProjectFiles");
        var runnerLocation = Assembly.GetEntryAssembly()?.Location;
        if (string.IsNullOrWhiteSpace(runnerLocation) || !File.Exists(runnerLocation))
            throw new InvalidOperationException("Cannot identify the running Dungeon.Tests artifact.");
        var runnerHash = Hash(File.ReadAllBytes(runnerLocation));
        return new ProducerRecord(commit, generatorTree, projectFilesTree, sdkVersion,
            Environment.Version.ToString(), runnerHash);
    }

    private static string RunGit(string repositoryRoot, params string[] args)
    {
        var start = new ProcessStartInfo("git") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add("-C");
        start.ArgumentList.Add(repositoryRoot);
        foreach (var argument in args) start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start Git.");
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0) throw new InvalidOperationException("Git command failed: " + stderr.Trim());
        return stdout.TrimEnd('\r', '\n');
    }

    private static void RequireStrictlyValidated(DungeonDocument document, string context)
    {
        var diagnostics = DungeonValidator.ValidateForSimulation(document);
        if (document.DocumentState != DungeonDocumentState.Validated || diagnostics.Count != 0)
            throw new InvalidOperationException(context + " failed strict physical validation: " + FormatDiagnostics(diagnostics));
    }

    private static void VerifyGeneratedIdentity(ProfileSpec profile, long seed, DungeonDocument document)
    {
        var origin = document.Origin;
        if (origin.GeneratorId != profile.GeneratorId || origin.GeneratorVersion != profile.GeneratorVersion
            || origin.Seed != seed || origin.RulesRevision != ExpectedRulesRevision
            || origin.DungeonTypeId != ExpectedDungeonTypeId || origin.PackLockFingerprint != ExpectedLockFingerprint
            || string.IsNullOrWhiteSpace(origin.RequestDigest) || string.IsNullOrWhiteSpace(origin.GenerationResultDigest))
            throw new InvalidOperationException($"{profile.Key}/{FormatSeed(seed)} document provenance does not match its exact corpus inputs.");
        if (document.PackLock.Count != 1 || document.PackLock[0].PackId != ExpectedPackId
            || document.PackLock[0].Version != ExpectedPackVersion || document.PackLock[0].Sha256 != ExpectedPackSha256)
            throw new InvalidOperationException($"{profile.Key}/{FormatSeed(seed)} document changed the pinned pack lock.");
    }

    private static string FormatDiagnostics(IEnumerable<Diagnostic> diagnostics) =>
        string.Join("; ", diagnostics.Select(item => item.ToString()));

    private static CorpusMetrics Measure(DungeonDocument document)
    {
        if (document.Rooms.Count == 0) throw new InvalidOperationException("A validated generated map must contain rooms.");
        var roomsById = new Dictionary<string, RoomModel>(StringComparer.Ordinal);
        foreach (var room in document.Rooms)
            if (!roomsById.TryAdd(room.Id, room)) throw new InvalidOperationException("Duplicate room ID in validated map.");

        var uniqueConnections = new Dictionary<string, ConnectionModel>(StringComparer.Ordinal);
        foreach (var connection in document.Connections)
            if (!uniqueConnections.TryAdd(connection.Id, connection)) throw new InvalidOperationException("Duplicate connection ID in validated map.");

        var degree = roomsById.Keys.ToDictionary(roomId => roomId, _ => 0, StringComparer.Ordinal);
        var adjacency = roomsById.Keys.ToDictionary(roomId => roomId, _ => new List<string>(), StringComparer.Ordinal);
        foreach (var connection in uniqueConnections.Values)
        {
            if (!degree.ContainsKey(connection.FromRoomId) || !degree.ContainsKey(connection.ToRoomId))
                throw new InvalidOperationException("Connection endpoint is missing from the validated room collection.");
            degree[connection.FromRoomId] = checked(degree[connection.FromRoomId] + 1);
            degree[connection.ToRoomId] = checked(degree[connection.ToRoomId] + 1);
            adjacency[connection.FromRoomId].Add(connection.ToRoomId);
            adjacency[connection.ToRoomId].Add(connection.FromRoomId);
        }

        var histogram = degree.Values.GroupBy(value => value).OrderBy(group => group.Key)
            .Select(group => new DegreeBin(group.Key, group.Count())).ToArray();
        var nonAccessLeafCount = document.Rooms.Count(room => degree[room.Id] == 1
            && room.Id != document.EntryRoomId && room.Id != document.ExitRoomId);
        var componentCount = CountComponents(adjacency);
        var cycleRank = DungeonGraphTopology.CycleRank(document);
        var entryExitHops = ShortestHops(adjacency, document.EntryRoomId, document.ExitRoomId);

        var roomMetrics = document.Rooms.OrderBy(room => room.Id, StringComparer.Ordinal)
            .Select(MeasureRoom).ToArray();
        var polygons = document.Rooms.Select(room => room.Polygon)
            .Concat(document.Corridors.Select(corridor => corridor.Polygon)).ToArray();
        var points = polygons.SelectMany(polygon => polygon.Vertices).ToArray();
        if (points.Length == 0) throw new InvalidOperationException("Validated map has no footprint vertices.");
        var minX = points.Min(point => point.X);
        var minY = points.Min(point => point.Y);
        var maxX = points.Max(point => point.X);
        var maxY = points.Max(point => point.Y);

        return new CorpusMetrics(document.Rooms.Count, uniqueConnections.Count, document.Corridors.Count,
            document.Doors.Count, histogram, nonAccessLeafCount, componentCount, cycleRank, entryExitHops,
            roomMetrics, new MapBounds(0, 0, (long)maxX - minX, (long)maxY - minY));
    }

    private static RoomMetrics MeasureRoom(RoomModel room)
    {
        var vertices = room.Polygon.Vertices;
        if (vertices.Count == 0) throw new InvalidOperationException("Room " + room.Id + " has no footprint vertices.");
        var count = vertices.Count > 1 && vertices[0] == vertices[^1] ? vertices.Count - 1 : vertices.Count;
        var minX = vertices.Min(point => point.X);
        var minY = vertices.Min(point => point.Y);
        var maxX = vertices.Max(point => point.X);
        var maxY = vertices.Max(point => point.Y);
        long twiceArea = 0;
        for (var index = 0; index < count; index++)
        {
            var a = vertices[index];
            var b = vertices[(index + 1) % count];
            var cross = checked((long)a.X * b.Y - (long)b.X * a.Y);
            twiceArea = checked(twiceArea + cross);
        }
        if (twiceArea < 0) twiceArea = checked(-twiceArea);
        return new RoomMetrics(room.Id, count, (long)maxX - minX, (long)maxY - minY, twiceArea);
    }

    private static int CountComponents(IReadOnlyDictionary<string, List<string>> adjacency)
    {
        var visited = new HashSet<string>(StringComparer.Ordinal);
        var components = 0;
        foreach (var start in adjacency.Keys.OrderBy(value => value, StringComparer.Ordinal))
        {
            if (!visited.Add(start)) continue;
            components++;
            var pending = new Queue<string>();
            pending.Enqueue(start);
            while (pending.Count != 0)
            {
                foreach (var neighbor in adjacency[pending.Dequeue()])
                    if (visited.Add(neighbor)) pending.Enqueue(neighbor);
            }
        }
        return components;
    }

    private static int ShortestHops(IReadOnlyDictionary<string, List<string>> adjacency, string from, string to)
    {
        if (!adjacency.ContainsKey(from) || !adjacency.ContainsKey(to))
            throw new InvalidOperationException("Entry or exit room is absent from the validated graph.");
        var distance = new Dictionary<string, int>(StringComparer.Ordinal) { [from] = 0 };
        var pending = new Queue<string>();
        pending.Enqueue(from);
        while (pending.Count != 0)
        {
            var current = pending.Dequeue();
            if (current == to) return distance[current];
            foreach (var neighbor in adjacency[current])
                if (distance.TryAdd(neighbor, checked(distance[current] + 1))) pending.Enqueue(neighbor);
        }
        throw new InvalidOperationException("Entry and exit are disconnected in a successful validated result.");
    }

    private static byte[] WriteIndex(ProducerRecord producer, PackRecord pack, IReadOnlyList<CaseResult> results)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            writer.WriteString("format", ReportFormat);
            writer.WriteNumber("version", ReportVersion);
            writer.WritePropertyName("producer");
            writer.WriteStartObject();
            writer.WriteString("implementationCommit", producer.ImplementationCommit);
            writer.WriteString("generatorSourceTree", producer.GeneratorSourceTree);
            writer.WriteString("projectFilesSourceTree", producer.ProjectFilesSourceTree);
            writer.WriteString("sdkVersion", producer.SdkVersion);
            writer.WriteString("runtimeVersion", producer.RuntimeVersion);
            writer.WriteString("runnerArtifactSha256", producer.RunnerArtifactSha256);
            writer.WritePropertyName("configurations");
            writer.WriteStartArray();
            foreach (var profile in Profiles.OrderBy(item => item.Key, StringComparer.Ordinal))
            {
                writer.WriteStartObject();
                writer.WriteString("profileKey", profile.Key);
                writer.WriteString("generatorId", profile.GeneratorId);
                writer.WriteNumber("generatorVersion", profile.GeneratorVersion);
                writer.WriteString("serviceEntryPoint", profile.ServiceEntryPoint);
                if (profile.ProfileArgument == null) writer.WriteNull("profileArgument");
                else writer.WriteString("profileArgument", profile.ProfileArgument);
                writer.WriteNumber("passageWidthCm", ExpectedPassageWidthCm);
                writer.WriteString("effectiveSettingsSource", "pinned generator source; existing defaults; no per-case overrides");
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WriteEndObject();
            writer.WritePropertyName("pack");
            writer.WriteStartObject();
            writer.WriteString("packId", pack.PackId);
            writer.WriteString("version", pack.Version);
            writer.WriteString("dungeonTypeId", pack.DungeonTypeId);
            writer.WriteString("rulesRevision", pack.RulesRevision);
            writer.WriteString("manifestSha256", pack.ManifestSha256);
            writer.WriteString("coreJsonSha256", pack.CoreJsonSha256);
            writer.WriteString("framedPackSha256", pack.FramedPackSha256);
            writer.WriteString("lockFingerprint", pack.LockFingerprint);
            writer.WritePropertyName("repositoryRelativeInputs");
            writer.WriteStartArray();
            writer.WriteStringValue("DungeonStudio/content/core/manifest.json");
            writer.WriteStringValue("DungeonStudio/content/core/core.json");
            writer.WriteEndArray();
            writer.WriteEndObject();
            writer.WritePropertyName("cases");
            writer.WriteStartArray();
            foreach (var result in results)
            {
                writer.WriteStartObject();
                writer.WriteString("caseId", CaseId(result.Profile.Key, result.Seed));
                writer.WriteString("profile", result.Profile.Key);
                writer.WriteString("generatorId", result.Profile.GeneratorId);
                writer.WriteNumber("generatorVersion", result.Profile.GeneratorVersion);
                writer.WriteString("seed", FormatSeed(result.Seed));
                writer.WriteString("status", result.Document == null ? "generation-failed" : "generated");
                writer.WritePropertyName("diagnostics");
                writer.WriteStartArray();
                foreach (var diagnostic in result.Diagnostics)
                {
                    writer.WriteStartObject();
                    writer.WriteString("code", diagnostic.Code);
                    writer.WriteString("path", diagnostic.Path);
                    writer.WriteEndObject();
                }
                writer.WriteEndArray();
                if (result.Document == null) writer.WriteNull("document");
                else WriteDocument(writer, result);
                if (result.Metrics == null) writer.WriteNull("metrics");
                else WriteMetrics(writer, result.Metrics);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WriteEndObject();
        }
        return stream.ToArray();
    }

    private static void WriteDocument(Utf8JsonWriter writer, CaseResult result)
    {
        var document = result.Document!;
        var model = document.Model;
        writer.WritePropertyName("document");
        writer.WriteStartObject();
        writer.WriteString("projectId", model.ProjectId);
        writer.WriteNumber("schemaVersion", model.SchemaVersion);
        writer.WriteString("geometryProfile", model.GeometryProfile);
        writer.WriteString("validationState", model.DocumentState.ToString());
        writer.WriteString("requestDigest", model.Origin.RequestDigest);
        writer.WriteString("generationResultDigest", model.Origin.GenerationResultDigest);
        writer.WriteNumber("canonicalLengthBytes", document.CanonicalBytes.Length);
        writer.WriteString("canonicalSha256", document.CanonicalSha256);
        if (result.Seed == 42) writer.WriteString("file", NativePath(result.Profile.Key, result.Seed));
        else writer.WriteNull("file");
        writer.WriteEndObject();
    }

    private static void WriteMetrics(Utf8JsonWriter writer, CorpusMetrics metrics)
    {
        writer.WritePropertyName("metrics");
        writer.WriteStartObject();
        writer.WriteNumber("roomCount", metrics.RoomCount);
        writer.WriteNumber("connectionCount", metrics.ConnectionCount);
        writer.WriteNumber("corridorCount", metrics.CorridorCount);
        writer.WriteNumber("doorCount", metrics.DoorCount);
        writer.WritePropertyName("degreeHistogram");
        writer.WriteStartArray();
        foreach (var bin in metrics.DegreeHistogram)
        {
            writer.WriteStartObject();
            writer.WriteNumber("degree", bin.Degree);
            writer.WriteNumber("count", bin.Count);
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
        writer.WriteNumber("nonAccessLeafCount", metrics.NonAccessLeafCount);
        writer.WriteNumber("componentCount", metrics.ComponentCount);
        writer.WriteNumber("cycleRank", metrics.CycleRank);
        writer.WriteNumber("entryExitHops", metrics.EntryExitHops);
        writer.WritePropertyName("rooms");
        writer.WriteStartArray();
        foreach (var room in metrics.Rooms)
        {
            writer.WriteStartObject();
            writer.WriteString("roomId", room.RoomId);
            writer.WriteNumber("vertexCount", room.VertexCount);
            writer.WriteNumber("widthCm", room.WidthCm);
            writer.WriteNumber("heightCm", room.HeightCm);
            writer.WriteNumber("areaTwiceCm2", room.AreaTwiceCm2);
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
        writer.WritePropertyName("mapBounds");
        writer.WriteStartObject();
        writer.WriteNumber("minXCm", metrics.MapBounds.MinXCm);
        writer.WriteNumber("minYCm", metrics.MapBounds.MinYCm);
        writer.WriteNumber("maxXCm", metrics.MapBounds.MaxXCm);
        writer.WriteNumber("maxYCm", metrics.MapBounds.MaxYCm);
        writer.WriteEndObject();
        writer.WriteEndObject();
    }

    private static string WriteSummary(ProducerRecord producer, PackRecord pack, IReadOnlyList<CaseResult> results)
    {
        var output = new StringBuilder();
        output.AppendLine("# Comparative Dungeon generation corpus");
        output.AppendLine();
        output.AppendLine($"This report contains {results.Count} cases from implementation `{producer.ImplementationCommit}` and the pinned `{pack.PackId}` {pack.Version} pack. It records existing generator behavior; it does not tune or rank maps with a subjective score.");
        output.AppendLine();
        output.AppendLine($"Attempted **{results.Count}** cases: **{results.Count(item => item.Document != null)} generated**, **{results.Count(item => item.Document == null)} generation-failed**. Failure denominators are all 18 seeds for each profile.");
        output.AppendLine();
        output.AppendLine("## Per-profile measurements");
        output.AppendLine();
        output.AppendLine("| Profile | Generated / attempted | Failed | Rooms (min / mean / max) | Connections (min / mean / max) | Hops (min / mean / max) | Footprint width cm (min / mean / max) | Footprint height cm (min / mean / max) |");
        output.AppendLine("|---|---:|---:|---:|---:|---:|---:|---:|");
        foreach (var profile in Profiles.OrderBy(item => item.Key, StringComparer.Ordinal))
        {
            var subset = results.Where(result => result.Profile.Key == profile.Key).ToArray();
            var successful = subset.Where(result => result.Metrics != null).ToArray();
            output.Append("| `").Append(profile.Key).Append("` | ")
                .Append(successful.Length).Append(" / ").Append(subset.Length).Append(" | ")
                .Append(subset.Length - successful.Length).Append(" | ")
                .Append(FormatRange(successful.Select(item => (double)item.Metrics!.RoomCount))).Append(" | ")
                .Append(FormatRange(successful.Select(item => (double)item.Metrics!.ConnectionCount))).Append(" | ")
                .Append(FormatRange(successful.Select(item => (double)item.Metrics!.EntryExitHops))).Append(" | ")
                .Append(FormatRange(successful.Select(item => (double)item.Metrics!.MapBounds.MaxXCm))).Append(" | ")
                .Append(FormatRange(successful.Select(item => (double)item.Metrics!.MapBounds.MaxYCm))).AppendLine(" |");
        }

        output.AppendLine();
        output.AppendLine("All successful rows passed `ValidateForSimulation` with explicit `Validated` state before measurement. The index records connection-ID multigraph metrics, exact room shoelace areas, and translation-normalized room-plus-corridor footprint bounds. Failed generation rows remain in the denominator and have null document and metrics.");
        output.AppendLine();
        output.AppendLine("## Topology and room geometry");
        output.AppendLine();
        output.AppendLine("Degree bins below aggregate room occurrences across successful cases for that profile; cycle/component/leaf ranges are per successful case. Room area is the exact shoelace area in cm² derived from the indexed twice-area integer.");
        output.AppendLine();
        output.AppendLine("| Profile | Cycle rank (min / mean / max) | Components (min / mean / max) | Non-access leaves (mean) | Aggregated degree bins | Room vertices (min–max) | Room area cm² (min / mean / max) |");
        output.AppendLine("|---|---:|---:|---:|---|---:|---:|");
        foreach (var profile in Profiles.OrderBy(item => item.Key, StringComparer.Ordinal))
        {
            var successful = results.Where(item => item.Profile.Key == profile.Key && item.Metrics != null).ToArray();
            var metrics = successful.Select(item => item.Metrics!).ToArray();
            var rooms = metrics.SelectMany(item => item.Rooms).ToArray();
            var degreeBins = metrics.SelectMany(item => item.DegreeHistogram)
                .GroupBy(item => item.Degree).OrderBy(group => group.Key)
                .Select(group => group.Key + ":" + group.Sum(item => item.Count));
            output.Append("| `").Append(profile.Key).Append("` | ")
                .Append(FormatRange(metrics.Select(item => (double)item.CycleRank))).Append(" | ")
                .Append(FormatRange(metrics.Select(item => (double)item.ComponentCount))).Append(" | ")
                .Append(metrics.Length == 0 ? "n/a" : FormatDelta(metrics.Select(item => (double)item.NonAccessLeafCount))).Append(" | ")
                .Append(metrics.Length == 0 ? "n/a" : string.Join(", ", degreeBins)).Append(" | ")
                .Append(rooms.Length == 0 ? "n/a" : $"{rooms.Min(item => item.VertexCount)}–{rooms.Max(item => item.VertexCount)}").Append(" | ")
                .Append(FormatRange(rooms.Select(item => item.AreaTwiceCm2 / 2.0))).AppendLine(" |");
        }

        output.AppendLine();
        output.AppendLine("## Paired successful-seed comparisons");
        output.AppendLine();
        output.AppendLine("Only the same signed seeds for which both profiles generated successfully are paired. Delta means are profile B minus profile A; a nonpositive or small sample is descriptive only.");
        output.AppendLine();
        output.AppendLine("| Profile A → B | Successful pairs | Δ rooms mean | Δ connections mean | Δ hops mean | Δ width cm mean | Δ height cm mean |");
        output.AppendLine("|---|---:|---:|---:|---:|---:|---:|");
        foreach (var left in Profiles.OrderBy(item => item.Key, StringComparer.Ordinal))
        foreach (var right in Profiles.Where(item => StringComparer.Ordinal.Compare(item.Key, left.Key) > 0).OrderBy(item => item.Key, StringComparer.Ordinal))
        {
            var leftRows = results.Where(item => item.Profile.Key == left.Key && item.Metrics != null).ToDictionary(item => item.Seed);
            var rightRows = results.Where(item => item.Profile.Key == right.Key && item.Metrics != null).ToDictionary(item => item.Seed);
            var pairedSeeds = leftRows.Keys.Intersect(rightRows.Keys).OrderBy(seed => seed).ToArray();
            var pairs = pairedSeeds.Select(seed => (A: leftRows[seed].Metrics!, B: rightRows[seed].Metrics!)).ToArray();
            output.Append("| `").Append(left.Key).Append("` → `").Append(right.Key).Append("` | ")
                .Append(pairs.Length).Append(" | ")
                .Append(FormatDelta(pairs.Select(pair => (double)pair.B.RoomCount - pair.A.RoomCount))).Append(" | ")
                .Append(FormatDelta(pairs.Select(pair => (double)pair.B.ConnectionCount - pair.A.ConnectionCount))).Append(" | ")
                .Append(FormatDelta(pairs.Select(pair => (double)pair.B.EntryExitHops - pair.A.EntryExitHops))).Append(" | ")
                .Append(FormatDelta(pairs.Select(pair => (double)pair.B.MapBounds.MaxXCm - pair.A.MapBounds.MaxXCm))).Append(" | ")
                .Append(FormatDelta(pairs.Select(pair => (double)pair.B.MapBounds.MaxYCm - pair.A.MapBounds.MaxYCm))).AppendLine(" |");
        }

        output.AppendLine();
        output.AppendLine("## Generation failures");
        output.AppendLine();
        var failures = results.Where(result => result.Document == null).ToArray();
        if (failures.Length == 0) output.AppendLine("None.");
        else
        {
            output.AppendLine("The following deterministic case IDs are generation failures. Each code/path pair is preserved in `corpus-index.json`; rerun with the same profile, exact pack and signed seed.");
            output.AppendLine();
            foreach (var failure in failures)
            {
                var diagnosticText = failure.Diagnostics.Count == 0
                    ? "(no diagnostics returned)"
                    : string.Join(", ", failure.Diagnostics.Select(item => item.Code + " @ " + item.Path));
                output.Append("- `").Append(CaseId(failure.Profile.Key, failure.Seed)).Append("`: ")
                    .Append(diagnosticText).AppendLine();
            }
        }

        output.AppendLine();
        output.AppendLine("## Seed-42 native examples");
        output.AppendLine();
        foreach (var row in results.Where(item => item.Seed == 42))
        {
            output.Append("- `").Append(row.Profile.Key).Append("`: ");
            if (row.Document == null) output.AppendLine("generation failed; no native file was written.");
            else output.Append('`').Append(NativePath(row.Profile.Key, 42)).Append("` — SHA-256 `")
                .Append(row.Document.CanonicalSha256).AppendLine("`.");
        }

        output.AppendLine();
        output.AppendLine("## Reproduction and inspection");
        output.AppendLine();
        output.AppendLine("The implementation candidate was restored and built with the worktree-local SDK/cache. These are the exact locked commands from the `DungeonStudio` directory (process-scoped `DOTNET_ROOT`, `DOTNET_CLI_HOME`, `NUGET_PACKAGES`, `TEMP` and `TMP` point into `.tools`; no persistent variables or PATH entries are changed):");
        output.AppendLine();
        output.AppendLine("```powershell");
        output.AppendLine("$dotnet = '.\\.tools\\dotnet\\dotnet.exe'");
        output.AppendLine("& $dotnet restore .\\DungeonStudio.sln --runtime win-x64 --configfile .\\NuGet.Config --locked-mode -p:RestoreUseStaticGraphEvaluation=true -p:NuGetAudit=false -m:1");
        output.AppendLine("& $dotnet build .\\DungeonStudio.sln --configuration Release --no-restore -p:UseSharedCompilation=false -m:1");
        output.AppendLine("```\n");
        output.AppendLine("The locked project inputs are `src/Dungeon.Core/packages.lock.json`, `src/Dungeon.ProjectFiles/packages.lock.json`, `src/Dungeon.Studio/packages.lock.json`, `tests/Dungeon.Tests/packages.lock.json`, and `tests/Dungeon.Studio.Tests/packages.lock.json`, plus `NuGet.Config` and the solution/project files.");
        output.AppendLine();
        output.AppendLine("Run the complete matrix from the `DungeonStudio` directory after that build:");
        output.AppendLine();
        output.AppendLine("```powershell");
        output.AppendLine(".\\scripts\\run-comparative-corpus.ps1 -OutputDirectory .\\.artifacts\\comparative-generation-corpus-run");
        output.AppendLine("```\n");
        output.AppendLine("The script requires SDK 10.0.404, uses the existing local `.tools` SDK/cache and `Dungeon.Tests/packages.lock.json` inputs, invokes the deterministic runner without restore/build, and does not write persistent environment variables. Its implementation uses the exact service calls listed in the `producer.configurations` table. Native examples are report-relative and can be opened with the accepted Dungeon Studio executable:");
        output.AppendLine();
        output.AppendLine("```powershell");
        output.AppendLine("$studio = '<path to accepted DungeonStudio.exe>'");
        foreach (var row in results.Where(item => item.Seed == 42 && item.Document != null))
            output.Append("& $studio --open .\\.artifacts\\comparative-generation-corpus-run\\")
                .Append(NativePath(row.Profile.Key, 42).Replace('/', '\\')).AppendLine();
        output.AppendLine("```");
        output.AppendLine("Open each file without saving; its bytes should remain identical to the indexed canonical digest. The index contains all 90 case outcomes and stable reproduction inputs.");
        return output.ToString();
    }

    private static string FormatRange(IEnumerable<double> source)
    {
        var values = source.OrderBy(value => value).ToArray();
        if (values.Length == 0) return "n/a";
        return string.Join(" / ", new[] { values[0], values.Average(), values[^1] }
            .Select(value => value.ToString("0.0", CultureInfo.InvariantCulture)));
    }

    private static string FormatDelta(IEnumerable<double> source)
    {
        var values = source.ToArray();
        return values.Length == 0 ? "n/a" : values.Average().ToString("0.0", CultureInfo.InvariantCulture);
    }

    private static void ValidateCompleteMatrix(IReadOnlyList<CaseResult> results)
    {
        if (results.Count != 90) throw new InvalidOperationException($"Expected 90 case rows; got {results.Count}.");
        var expected = Profiles.OrderBy(item => item.Key, StringComparer.Ordinal)
            .SelectMany(profile => Seeds.OrderBy(seed => seed).Select(seed => CaseId(profile.Key, seed))).ToArray();
        if (!results.Select(result => CaseId(result.Profile.Key, result.Seed)).SequenceEqual(expected, StringComparer.Ordinal))
            throw new InvalidOperationException("The completed generation result order does not match the exact reviewed matrix.");
    }

    private static void ValidateCaseMatrix(CorpusChecks checks)
    {
        var ids = Profiles.OrderBy(item => item.Key, StringComparer.Ordinal)
            .SelectMany(profile => Seeds.OrderBy(seed => seed).Select(seed => CaseId(profile.Key, seed))).ToArray();
        checks.Equal(90, ids.Length, "full profile/seed cross product has 90 cases");
        checks.Equal("branching-v1/-9223372036854775808", ids[0], "first case is ordinal profile and signed minimum seed");
        checks.Equal("branching-v1/9223372036854775807", ids[17], "signed maximum sorts last within profile");
        checks.Equal("branching-v2/-9223372036854775808", ids[18], "second profile follows ordinal order");
        checks.Equal("looped-v2/9223372036854775807", ids[^1], "last case is final ordinal profile and signed maximum");
        checks.Equal(5, ids.Count(id => id.EndsWith("/42", StringComparison.Ordinal)), "all five seed-42 result rows are represented");
        foreach (var profile in Profiles)
        {
            var profileSeeds = ids.Where(id => id.StartsWith(profile.Key + "/", StringComparison.Ordinal))
                .Select(id => long.Parse(id[(profile.Key.Length + 1)..], CultureInfo.InvariantCulture)).ToArray();
            checks.True(profileSeeds.SequenceEqual(Seeds.OrderBy(seed => seed)), "signed numeric seed order for " + profile.Key);
        }
    }

    private static void ValidateParallelAndIsolatedGraphMetrics(CorpusChecks checks)
    {
        var parallel = MetricFixture(includeIsolated: false, translateX: 0, translateY: 0);
        var metrics = Measure(parallel);
        checks.Equal(2, metrics.ConnectionCount, "parallel connection IDs count as two edges");
        checks.Equal(1, metrics.ComponentCount, "parallel two-room graph has one component");
        checks.Equal(1, metrics.CycleRank, "parallel two-room graph has one independent cycle");
        checks.Equal(1, metrics.EntryExitHops, "parallel edges still give a one-hop entry/exit route");
        checks.True(metrics.DegreeHistogram.SequenceEqual(new[] { new DegreeBin(2, 2) }), "parallel edge identities contribute twice to both endpoint degrees");
        checks.Equal(0, metrics.NonAccessLeafCount, "access rooms are excluded from non-access leaves");

        var withIsolated = Measure(MetricFixture(includeIsolated: true, translateX: 0, translateY: 0));
        checks.Equal(2, withIsolated.ComponentCount, "overlapping but unconnected room remains a separate logical component");
        checks.Equal(1, withIsolated.CycleRank, "isolated room does not change cycle rank");
        checks.True(withIsolated.DegreeHistogram.SequenceEqual(new[] { new DegreeBin(0, 1), new DegreeBin(2, 2) }),
            "degree histogram includes an isolated zero-degree room");
        checks.Equal(0, withIsolated.NonAccessLeafCount, "isolated room is not a degree-one leaf");
    }

    private static void ValidateTranslatedGeometry(CorpusChecks checks)
    {
        var original = Measure(MetricFixture(includeIsolated: false, translateX: 0, translateY: 0));
        var translated = Measure(MetricFixture(includeIsolated: false, translateX: 123, translateY: -77));
        checks.Equal(original.MapBounds.MaxXCm, translated.MapBounds.MaxXCm, "translated footprint width is invariant");
        checks.Equal(original.MapBounds.MaxYCm, translated.MapBounds.MaxYCm, "translated footprint height is invariant");
        checks.Equal(0L, translated.MapBounds.MinXCm, "normalized X minimum is zero");
        checks.Equal(0L, translated.MapBounds.MinYCm, "normalized Y minimum is zero");
        checks.True(original.Rooms.Select(room => (room.VertexCount, room.WidthCm, room.HeightCm, room.AreaTwiceCm2))
            .SequenceEqual(translated.Rooms.Select(room => (room.VertexCount, room.WidthCm, room.HeightCm, room.AreaTwiceCm2))),
            "room shape metrics survive translation");
        checks.Equal(400L, original.Rooms.Single(room => room.RoomId == "room-a").AreaTwiceCm2,
            "shoelace stores exact twice-area for ten-by-twenty centimeter room");
        checks.Equal(60L, original.MapBounds.MaxXCm, "map envelope includes room and corridor footprints");
        checks.Equal(20L, original.MapBounds.MaxYCm, "map envelope measures physical footprint height");
    }

    private static void ValidateFailedPublicationIsPrivate(CorpusChecks checks)
    {
        var parent = Path.Combine(Path.GetTempPath(), "dungeon-corpus-failure-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(parent);
        var destination = Path.Combine(parent, "corpus");
        try
        {
            var failed = false;
            try
            {
                PublishFreshDirectory(destination, staging =>
                {
                    File.WriteAllText(Path.Combine(staging, "partial.json"), "partial");
                    throw new IOException("injected corpus writer failure");
                });
            }
            catch (IOException exception) when (exception.Message == "injected corpus writer failure")
            {
                failed = true;
            }
            checks.True(failed, "injected writer failure is returned to caller");
            checks.True(!Directory.Exists(destination), "failed run never publishes target directory");
            checks.Equal(0, Directory.GetDirectories(parent, ".corpus.staging-*", SearchOption.TopDirectoryOnly).Length,
                "failed run removes only its private staging directory");
        }
        finally
        {
            if (Directory.Exists(parent)) Directory.Delete(parent, recursive: true);
        }
    }

    private static DungeonDocument MetricFixture(bool includeIsolated, int translateX, int translateY)
    {
        PointCm P(int x, int y) => new(checked(x + translateX), checked(y + translateY));
        PolygonCm Rectangle(int x, int y, int width, int height) => new(new[]
        {
            P(x, y), P(x + width, y), P(x + width, y + height), P(x, y + height)
        });
        var rooms = new List<RoomModel>
        {
            new("room-a", "floor", Rectangle(10, 20, 10, 20), RoomRole.Entrance, null,
                "room", new RoomContent("Entrance", Array.Empty<string>()), null),
            new("room-b", "floor", Rectangle(50, 20, 20, 10), RoomRole.Exit, "room-a",
                "room", new RoomContent("Exit", Array.Empty<string>()), null)
        };
        if (includeIsolated)
            rooms.Add(new RoomModel("room-isolated", "floor", Rectangle(20, 24, 30, 6), RoomRole.Room, null,
                "room", new RoomContent("Isolated", Array.Empty<string>()), null));
        var connections = new[]
        {
            new ConnectionModel("passage-1", "room-a", "room-b"),
            new ConnectionModel("passage-2", "room-a", "room-b")
        };
        var corridors = new[]
        {
            new CorridorModel("corridor-1", "passage-1", "floor", Rectangle(20, 24, 30, 6))
        };
        return new DungeonDocument("project", "Metrics fixture",
            new GenerationOrigin("fixture", 1, "fixture", "fixture", 0, "request", "lock", "result"),
            Array.Empty<PackLockEntry>(), new MapAppearance("style", "#000000", "#000000", "#000000", "#000000", "#000000", "#000000", "#000000"),
            new[] { new FloorModel("floor", 0, "Ground") }, rooms, "room-a", "room-b", connections, corridors,
            Array.Empty<DoorModel>());
    }

    private static void PublishFreshDirectory(string destination, Action<string> populate)
    {
        var fullDestination = Path.GetFullPath(destination);
        var parent = Path.GetDirectoryName(fullDestination)
            ?? throw new InvalidOperationException("Output destination must have a parent directory.");
        if (Directory.Exists(fullDestination) || File.Exists(fullDestination))
            throw new IOException("Output destination already exists; corpus runs never overwrite prior output.");
        Directory.CreateDirectory(parent);
        var staging = Path.Combine(parent, "." + Path.GetFileName(fullDestination) + ".staging-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        try
        {
            populate(staging);
            if (Directory.Exists(fullDestination) || File.Exists(fullDestination))
                throw new IOException("Output destination appeared during the run; refusing to replace it.");
            Directory.Move(staging, fullDestination);
        }
        catch
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
            throw;
        }
    }

    private static string NativePath(string profile, long seed) =>
        "projects/" + profile + "/" + FormatSeed(seed) + ".dungeon.json";

    private static string CaseId(string profile, long seed) => profile + "/" + FormatSeed(seed);
    private static string FormatSeed(long seed) => seed.ToString(CultureInfo.InvariantCulture);
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private sealed record ProfileSpec(string Key, string GeneratorId, int GeneratorVersion,
        string ServiceEntryPoint, string? ProfileArgument,
        Func<StudioProjectService, long, LoadedCorePack, OperationResult<DungeonDocument>> Generate);
    private sealed record DiagnosticRecord(string Code, string Path);
    private sealed record DegreeBin(int Degree, int Count);
    private sealed record RoomMetrics(string RoomId, int VertexCount, long WidthCm, long HeightCm, long AreaTwiceCm2);
    private sealed record MapBounds(long MinXCm, long MinYCm, long MaxXCm, long MaxYCm);
    private sealed record CorpusMetrics(int RoomCount, int ConnectionCount, int CorridorCount, int DoorCount,
        IReadOnlyList<DegreeBin> DegreeHistogram, int NonAccessLeafCount, int ComponentCount, int CycleRank,
        int EntryExitHops, IReadOnlyList<RoomMetrics> Rooms, MapBounds MapBounds);
    private sealed record DocumentRecord(DungeonDocument Model, byte[] CanonicalBytes, string CanonicalSha256);
    private sealed record CaseResult(ProfileSpec Profile, long Seed, IReadOnlyList<DiagnosticRecord> Diagnostics,
        DocumentRecord? Document, CorpusMetrics? Metrics);
    private sealed record PackRecord(string PackId, string Version, string DungeonTypeId, string RulesRevision,
        string ManifestSha256, string CoreJsonSha256, string FramedPackSha256, string LockFingerprint);
    private sealed record ProducerRecord(string ImplementationCommit, string GeneratorSourceTree,
        string ProjectFilesSourceTree, string SdkVersion, string RuntimeVersion, string RunnerArtifactSha256);

    private sealed class CorpusChecks
    {
        public int Count { get; private set; }
        public void True(bool value, string message)
        {
            Count++;
            if (!value) throw new InvalidOperationException("FAIL: " + message);
        }
        public void Equal<T>(T expected, T actual, string message) where T : notnull
        {
            Count++;
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new InvalidOperationException($"FAIL: {message}; expected {expected}, actual {actual}");
        }
    }
}
