using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using Dungeon.Core;
using Dungeon.ProjectFiles;

internal static class CryptGenerationTests
{
    private static readonly long[] CorpusSeeds =
    {
        long.MinValue, -42, -21, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 42, 46, long.MaxValue
    };
    private static readonly long[] GoldenSeeds = { 42, -42, long.MinValue, long.MaxValue };
    private static int assertions;

    private sealed class SeedMetrics
    {
        public string GraphVariant { get; init; } = string.Empty;
        public bool HasAntechamber { get; init; }
        public string OfferingHost { get; init; } = string.Empty;
        public int AccessHops { get; init; }
        public int RoomCount { get; init; }
        public int ConnectionCount { get; init; }
        public long WidthCm { get; init; }
        public long HeightCm { get; init; }
        public long RoomAreaCm2 { get; init; }
        public double CoveragePercent { get; init; }
        public string BranchSides { get; init; } = string.Empty;
        public double[] PortalMidpointLengthsCm { get; init; } = Array.Empty<double>();
        public string SizeSignature { get; init; } = string.Empty;
        public int OptionalLeafCount { get; init; }
        public bool TombArticulation { get; init; }
    }

    public static int Run(LoadedCorePack pack, StudioProjectService projects, ProjectJsonCodec codec)
    {
        assertions = 0;
        var metrics = new List<SeedMetrics>();
        foreach (var seed in CorpusSeeds)
            metrics.Add(ValidateSeed(seed, pack, projects, codec));

        Check(metrics.Select(item => item.AccessHops).Distinct().OrderBy(value => value)
            .SequenceEqual(new[] { 4, 5 }), "18-seed sample includes both four-hop and five-hop progressions");
        Check(metrics.Select(item => item.HasAntechamber).Distinct().Count() == 2,
            "18-seed sample includes both Antechamber variants");
        Check(metrics.Select(item => item.OfferingHost).Distinct(StringComparer.Ordinal).Count() == 2,
            "18-seed sample includes both Offering Vault hosts");
        Check(metrics.Select(item => item.GraphVariant).Distinct(StringComparer.Ordinal).Count() == 4,
            "graph variants cover both progression lengths and both Offering Vault hosts");
        Check(metrics.Select(item => item.BranchSides).Distinct(StringComparer.Ordinal).Count() >= 2,
            "lateral chambers vary their independently drawn sides");
        Check(metrics.Select(item => item.SizeSignature).Distinct(StringComparer.Ordinal).Count() > 1,
            "18-seed sample varies room dimensions independently of its graph variants");
        Check(metrics.Max(item => item.WidthCm) == 9_700 && metrics.Max(item => item.HeightCm) == 3_450,
            "18-seed sample reaches the reviewed maximum normalized 9700x3450 cm envelope");

        var profileDispatch = projects.Generate(42, pack, DungeonGenerationProfile.Crypt);
        Check(profileDispatch.Success && profileDispatch.Value?.Origin.GeneratorId == CryptDungeonGenerator.GeneratorId,
            "existing generation-profile service dispatches Crypt explicitly");

        var seed42 = projects.GenerateCrypt(42, pack).Value!;
        var seedMinus21 = projects.GenerateCrypt(-21, pack).Value!;
        Check(!HasRoom(seed42, "antechamber") && EdgeHas(seed42, "hall", "offering-vault"),
            "seed 42 native variant omits Antechamber and hosts Offering Vault at Processional Hall");
        Check(HasRoom(seedMinus21, "antechamber") && EdgeHas(seedMinus21, "vestibule", "offering-vault"),
            "seed -21 native variant includes Antechamber and hosts Offering Vault at Vestibule");

        foreach (var seed in GoldenSeeds)
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Golden", "Crypt",
                seed.ToString(CultureInfo.InvariantCulture) + ".dungeon.json");
            Check(File.Exists(path), "Crypt golden fixture exists for seed " + seed.ToString(CultureInfo.InvariantCulture));
            var generated = projects.GenerateCrypt(seed, pack);
            Check(generated.Success && generated.Value != null, "Crypt golden generation succeeds for " + seed.ToString(CultureInfo.InvariantCulture));
            Check(codec.WriteCanonical(generated.Value!).SequenceEqual(File.ReadAllBytes(path)),
                "Crypt canonical golden bytes match seed " + seed.ToString(CultureInfo.InvariantCulture));
        }

        ValidateWrongInputs(pack);
        ValidatePersistenceAndProvenance(42, pack, projects, codec);
        ValidatePersistenceAndProvenance(-21, pack, projects, codec);
        ValidateSeparateProcessReproduction();

        Console.WriteLine("CRYPT_METRICS_BEGIN profile=studio.crypt/v1 sampleSeeds=18");
        foreach (var item in metrics)
        {
            Console.WriteLine(string.Join("|", "CRYPT_METRIC", item.GraphVariant,
                "hops=" + item.AccessHops.ToString(CultureInfo.InvariantCulture),
                "rooms=" + item.RoomCount.ToString(CultureInfo.InvariantCulture),
                "connections=" + item.ConnectionCount.ToString(CultureInfo.InvariantCulture),
                "boundsCm=" + item.WidthCm.ToString(CultureInfo.InvariantCulture) + "x" + item.HeightCm.ToString(CultureInfo.InvariantCulture),
                "roomAreaCm2=" + item.RoomAreaCm2.ToString(CultureInfo.InvariantCulture),
                "coveragePct=" + item.CoveragePercent.ToString("F2", CultureInfo.InvariantCulture),
                "optionalLeaves=" + item.OptionalLeafCount.ToString(CultureInfo.InvariantCulture),
                "tombArticulation=" + (item.TombArticulation ? "yes" : "no"),
                "antechamber=" + (item.HasAntechamber ? "yes" : "no"),
                "offeringHost=" + item.OfferingHost,
                "branchSides=" + item.BranchSides,
                "portalMidpointLengthsCm=" + string.Join(",", item.PortalMidpointLengthsCm
                    .Select(value => value.ToString("F0", CultureInfo.InvariantCulture)))));
        }
        Console.WriteLine("CRYPT_SHAPE_VARIATION all rooms are rectangles; room sizes vary by the pinned two-choice table.");
        Console.WriteLine("CRYPT_GRAPH_VARIANTS " + string.Join(",", metrics.Select(item => item.GraphVariant)
            .Distinct(StringComparer.Ordinal).OrderBy(value => value, StringComparer.Ordinal)));
        Console.WriteLine("CRYPT_METRICS_END assertions=" + assertions.ToString(CultureInfo.InvariantCulture));
        return assertions;
    }

    private static SeedMetrics ValidateSeed(long seed, LoadedCorePack pack, StudioProjectService projects,
        ProjectJsonCodec codec)
    {
        var result = projects.GenerateCrypt(seed, pack);
        Check(result.Success && result.Value != null,
            "Crypt generation succeeds for corpus seed " + seed.ToString(CultureInfo.InvariantCulture)
                + (result.Success ? string.Empty : ": " + string.Join("; ", result.Diagnostics)));
        var document = result.Value!;
        var requestDigest = ExpectedRequestDigest(seed, pack.Rules);
        Check(document.Format == "dungeon.studio.project" && document.SchemaVersion == 2
            && document.GeometryProfile == "simple-polygon-single-floor/v1"
            && document.DocumentState == DungeonDocumentState.Validated,
            "Crypt uses the reviewed schema-2 validated project contract");
        Check(document.Title == "Crypt Seed " + seed.ToString(CultureInfo.InvariantCulture),
            "Crypt title uses invariant signed seed text");
        Check(document.Origin.GeneratorId == CryptDungeonGenerator.GeneratorId
            && document.Origin.GeneratorVersion == CryptDungeonGenerator.GeneratorVersion
            && document.Origin.RulesRevision == CryptDungeonGenerator.ProfileRulesRevision
            && document.Origin.DungeonTypeId == CryptDungeonGenerator.DungeonTypeId
            && document.Origin.Seed == seed
            && document.Origin.RequestDigest == DeterministicEncoding.Hex(requestDigest)
            && document.Origin.PackLockFingerprint == CryptDungeonGenerator.PackLockFingerprint
            && document.Origin.GenerationResultDigest.Length == 64,
            "Crypt origin binds exact generator, profile revision, seed and pack identity");
        Check(document.ProjectId == DeterministicEncoding.DeriveMemberId(requestDigest, "project",
            DeterministicEncoding.Utf8("root")), "Crypt project identity derives from semantic root key");
        Check(document.Floors.Count == 1 && document.Floors[0].ElevationCm == 0 && document.Floors[0].Label == "Ground"
            && document.Floors[0].Id == DeterministicEncoding.DeriveMemberId(requestDigest, "floor",
                DeterministicEncoding.Utf8("floor/0000")), "Crypt floor identity and elevation follow the contract");

        var expectedAntechamber = Draw(requestDigest, "progression/antechamber", 2) == 1;
        var expectedOfferingHost = Draw(requestDigest, "branch/offering-host", 2) == 0 ? "vestibule" : "hall";
        var mainKeys = new List<string> { "entrance", "vestibule", "hall" };
        if (expectedAntechamber) mainKeys.Add("antechamber");
        mainKeys.Add("tomb");
        mainKeys.Add("egress");
        var expectedKeys = mainKeys.Concat(new[] { "offering-vault", "burial-vault" })
            .OrderBy(value => value, StringComparer.Ordinal).ToArray();
        Check(document.Rooms.Count == expectedKeys.Length && document.Rooms.Count is 7 or 8,
            "Crypt has seven or eight rooms for seed " + seed.ToString(CultureInfo.InvariantCulture));
        var roomsByKey = document.Rooms.ToDictionary(RoomKey, StringComparer.Ordinal);
        Check(roomsByKey.Keys.OrderBy(value => value, StringComparer.Ordinal).SequenceEqual(expectedKeys),
            "Crypt semantic room roles match deterministic progression choice");
        Check(document.Rooms.All(room => room.ParentRoomId == null), "Crypt keeps parentRoomId null for circulation rooms");
        Check(document.Rooms.Select(room => room.Id).Distinct(StringComparer.Ordinal).Count() == document.Rooms.Count,
            "Crypt room identities are unique");
        Check(document.Rooms.All(room => room.Polygon.Vertices.Count == 4),
            "Crypt room shape distribution is rectangular as specified");

        var labels = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["entrance"] = "Crypt Entrance", ["vestibule"] = "Vestibule", ["hall"] = "Processional Hall",
            ["antechamber"] = "Antechamber", ["tomb"] = "Burial Chamber", ["egress"] = "Crypt Egress",
            ["offering-vault"] = "Offering Vault", ["burial-vault"] = "Burial Vault"
        };
        foreach (var key in expectedKeys)
        {
            var room = roomsByKey[key];
            var role = key == "entrance" ? RoomRole.Entrance : key == "egress" ? RoomRole.Exit : RoomRole.Room;
            var definition = role == RoomRole.Entrance ? pack.Rules.EntranceDefinitionId
                : role == RoomRole.Exit ? pack.Rules.ExitDefinitionId : pack.Rules.RoomDefinitionId;
            Check(room.Role == role && room.DisplayLabel == labels[key] && room.ContentSnapshot.Label == labels[key]
                && room.ContentSnapshot.Tags.Count == 1 && room.ContentSnapshot.Tags[0] == "crypt/" + key
                && room.LabelOverride == null && room.RoomDefinitionId == definition,
                "Crypt role label, tag and pack definition match " + key);
            Check(room.Id == DeterministicEncoding.DeriveMemberId(requestDigest, "room", DeterministicEncoding.Utf8(key)),
                "Crypt room ID derives from semantic key " + key);
        }
        Check(document.EntryRoomId == roomsByKey["entrance"].Id && document.ExitRoomId == roomsByKey["egress"].Id,
            "Crypt access IDs identify Entrance and Egress");

        var expectedPairs = new List<(string A, string B)>();
        for (var index = 0; index < mainKeys.Count - 1; index++)
            expectedPairs.Add(SortPair(mainKeys[index], mainKeys[index + 1]));
        expectedPairs.Add(SortPair(expectedOfferingHost, "offering-vault"));
        expectedPairs.Add(SortPair("tomb", "burial-vault"));
        expectedPairs = expectedPairs.OrderBy(pair => EdgeSortKey(pair.A, pair.B), StringComparer.Ordinal).ToList();
        var pairByConnection = new Dictionary<string, (string A, string B)>(StringComparer.Ordinal);
        var roomKeyById = roomsByKey.Values.ToDictionary(room => room.Id, room => room.ContentSnapshot.Tags[0][6..], StringComparer.Ordinal);
        foreach (var connection in document.Connections)
        {
            Check(string.CompareOrdinal(connection.FromRoomId, connection.ToRoomId) < 0,
                "Crypt connection endpoints are ordered by exact room ID");
            pairByConnection.Add(connection.Id,
                SortPair(roomKeyById[connection.FromRoomId], roomKeyById[connection.ToRoomId]));
            Check(connection.Id == DeterministicEncoding.DeriveEdgeId(requestDigest, "connection",
                pairByConnection[connection.Id].A, pairByConnection[connection.Id].B),
                "Crypt connection ID derives from semantic endpoint keys");
        }
        Check(pairByConnection.Values.OrderBy(pair => EdgeSortKey(pair.A, pair.B), StringComparer.Ordinal)
            .SequenceEqual(expectedPairs), "Crypt graph contains exactly the approved main sequence and two vault branches");
        Check(document.Connections.Count == expectedPairs.Count && document.Corridors.Count == expectedPairs.Count
            && document.Doors.Count == expectedPairs.Count * 2
            && document.Connections.Count - document.Rooms.Count + 1 == 0,
            "Crypt tree has E=N-1 connections, one corridor and two doors per edge");

        foreach (var corridor in document.Corridors)
        {
            Check(corridor.Route.Mode == CorridorRouteMode.Automatic && corridor.Route.Bends.Count == 0
                && corridor.Route.SplineSegments.Count == 0, "Crypt corridors are automatic straight routes");
            var pair = pairByConnection[corridor.ConnectionId];
            Check(corridor.Id == DeterministicEncoding.DeriveEdgeId(requestDigest, "corridor", pair.A, pair.B),
                "Crypt corridor ID derives from semantic endpoint keys");
            var doors = document.Doors.Where(door => door.CorridorId == corridor.Id).OrderBy(door => door.RoomId, StringComparer.Ordinal).ToArray();
            Check(doors.Length == 2, "Crypt corridor has exactly two endpoint portals");
            foreach (var door in doors)
            {
                var key = roomKeyById[door.RoomId];
                Check(door.DoorDefinitionId == pack.Rules.DoorDefinitionId && door.A.CompareTo(door.B) <= 0
                    && Math.Abs((long)door.A.X - door.B.X) + Math.Abs((long)door.A.Y - door.B.Y) == DocumentLimits.MinimumPassageWidthCm,
                    "Crypt portal is ordered and has exact 200 cm width");
                Check(door.Id == DeterministicEncoding.DeriveDoorId(requestDigest, pair.A, pair.B, key),
                    "Crypt door ID derives from its semantic owner key");
            }
        }

        var offeringHost = expectedOfferingHost;
        Check(Degree(roomsByKey["offering-vault"].Id, document.Connections) == 1
            && Degree(roomsByKey["burial-vault"].Id, document.Connections) == 1,
            "Offering and Burial Vault are optional-to-visit degree-one branches");
        var graph = BuildGraph(document, roomKeyById);
        var depths = Depths("entrance", graph);
        Check(depths.Count == document.Rooms.Count, "Crypt logical graph is connected");
        var accessHops = depths["egress"];
        Check(accessHops == (expectedAntechamber ? 5 : 4), "Crypt main path has exact reviewed progression length");
        Check(!ReachableWithout("entrance", "egress", "tomb", graph),
            "Removing Burial Chamber disconnects Entrance from Egress");
        var tombArticulation = !ReachableWithout("entrance", "egress", "tomb", graph);
        Check(depths["offering-vault"] == depths[offeringHost] + 1
            && depths["burial-vault"] == depths["tomb"] + 1
            && depths["offering-vault"] != depths["burial-vault"],
            "Vault branches attach at distinct progression depths");

        var validation = DungeonValidator.ValidateForSimulation(document);
        Check(validation.Count == 0, "Crypt generated document passes strict physical/simulation validation"
            + (validation.Count == 0 ? string.Empty : ": " + string.Join("; ", validation)));
        var originalGraphSignature = GraphSignature(document);
        var rotatedDocument = RotateCosmetically(document, codec);
        Check(GraphSignature(rotatedDocument) == originalGraphSignature,
            "quarter-turn cosmetic rotation leaves the normalized functional graph unchanged");
        Check(DungeonValidator.ValidateForSimulation(rotatedDocument).Count == 0,
            "quarter-turn cosmetic rotation retains strict physical validity");

        var points = document.Rooms.SelectMany(room => room.Polygon.Vertices)
            .Concat(document.Corridors.SelectMany(corridor => corridor.Polygon.Vertices)).ToArray();
        var width = (long)points.Max(point => point.X) - points.Min(point => point.X);
        var height = (long)points.Max(point => point.Y) - points.Min(point => point.Y);
        var longExtent = Math.Max(width, height);
        var shortExtent = Math.Min(width, height);
        Check(longExtent <= 9_700 && shortExtent <= 3_450,
            "Crypt normalized extents remain within the reviewed 9700x3450 cm envelope");
        var roomAreaTwice = document.Rooms.Sum(room => Math.Abs(PolygonGeometry.SignedAreaTwice(room.Polygon.Vertices)));
        var roomArea = roomAreaTwice / 2;
        var envelopeArea = checked(width * height);
        var coverage = (double)roomArea / envelopeArea * 100.0;
        var portalLengths = document.Connections.Select(connection =>
        {
            var corridor = document.Corridors.Single(item => item.ConnectionId == connection.Id);
            var first = document.Doors.Single(door => door.CorridorId == corridor.Id && door.RoomId == connection.FromRoomId);
            var second = document.Doors.Single(door => door.CorridorId == corridor.Id && door.RoomId == connection.ToRoomId);
            var firstX = (first.A.X + first.B.X) / 2.0;
            var firstY = (first.A.Y + first.B.Y) / 2.0;
            var secondX = (second.A.X + second.B.X) / 2.0;
            var secondY = (second.A.Y + second.B.Y) / 2.0;
            return Math.Abs(firstX - secondX) + Math.Abs(firstY - secondY);
        }).OrderBy(value => value).ToArray();
        var branchSides = string.Join(",", new[] { "offering-vault", "burial-vault" }.Select(key =>
        {
            var room = roomsByKey[key];
            var centerY2 = room.Polygon.Vertices.Min(point => point.Y) + room.Polygon.Vertices.Max(point => point.Y);
            return key + ":" + (centerY2 < 0 ? "south" : "north");
        }));
        var sizeSignature = string.Join(";", roomsByKey.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair =>
        {
            var vertices = pair.Value.Polygon.Vertices;
            var roomWidth = vertices.Max(point => point.X) - vertices.Min(point => point.X);
            var roomHeight = vertices.Max(point => point.Y) - vertices.Min(point => point.Y);
            return pair.Key + ":" + roomWidth.ToString(CultureInfo.InvariantCulture) + "x"
                + roomHeight.ToString(CultureInfo.InvariantCulture);
        }));
        var optionalLeafCount = document.Rooms.Count(room => room.Role == RoomRole.Room
            && Degree(room.Id, document.Connections) == 1);
        Check(optionalLeafCount == 2, "Crypt has exactly two optional-to-visit leaf vaults");
        return new SeedMetrics
        {
            GraphVariant = "ante=" + (expectedAntechamber ? "1" : "0") + ",offering=" + expectedOfferingHost,
            HasAntechamber = expectedAntechamber,
            OfferingHost = expectedOfferingHost,
            AccessHops = accessHops,
            RoomCount = document.Rooms.Count,
            ConnectionCount = document.Connections.Count,
            WidthCm = longExtent,
            HeightCm = shortExtent,
            RoomAreaCm2 = roomArea,
            CoveragePercent = coverage,
            BranchSides = branchSides,
            PortalMidpointLengthsCm = portalLengths,
            SizeSignature = sizeSignature,
            OptionalLeafCount = optionalLeafCount,
            TombArticulation = tombArticulation
        };
    }

    private static void ValidateWrongInputs(LoadedCorePack pack)
    {
        var rules = pack.Rules;
        var wrongRevision = CopyRules(rules, "studio.other/v1", rules.PackLockFingerprint);
        var revisionFailure = CryptDungeonGenerator.Generate(42, wrongRevision);
        Check(!revisionFailure.Success && revisionFailure.Value == null
            && revisionFailure.Diagnostics.Count == 1
            && revisionFailure.Diagnostics[0].Code == "generation.crypt-input"
            && revisionFailure.Diagnostics[0].Path == "generation",
            "Crypt rejects wrong pack rules with the stable crypt-input diagnostic");
        var wrongLock = CopyRules(rules, rules.RulesRevision, new string('0', 64));
        var lockFailure = CryptDungeonGenerator.Generate(42, wrongLock);
        Check(!lockFailure.Success && lockFailure.Value == null
            && lockFailure.Diagnostics.Single().Code == "generation.crypt-input",
            "Crypt rejects wrong pack-lock fingerprint");

        var wrongAppearance = CopyRulesWithContent(rules, appearance: new MapAppearance(
            rules.Appearance.StyleId, "#000000", rules.Appearance.RoomFill, rules.Appearance.CorridorFill,
            rules.Appearance.WallColor, rules.Appearance.DoorColor, rules.Appearance.LabelColor, rules.Appearance.GridColor));
        CheckRejectedContentInput(wrongAppearance, "appearance");
        CheckRejectedContentInput(CopyRulesWithContent(rules, entranceDefinitionId: "org.example:room/entrance"),
            "entrance room definition");
        CheckRejectedContentInput(CopyRulesWithContent(rules, exitDefinitionId: "org.example:room/exit"),
            "exit room definition");
        CheckRejectedContentInput(CopyRulesWithContent(rules, roomDefinitionId: "org.example:room/generic"),
            "generic room definition");
        CheckRejectedContentInput(CopyRulesWithContent(rules, doorDefinitionId: "org.example:door/standard"),
            "door definition");
    }

    private static void CheckRejectedContentInput(EffectiveDungeonRules rules, string field)
    {
        var result = CryptDungeonGenerator.Generate(42, rules);
        Check(!result.Success && result.Value == null
            && result.Diagnostics.Count == 1
            && result.Diagnostics[0].Code == "generation.crypt-input"
            && result.Diagnostics[0].Path == "generation",
            "Crypt rejects an altered pinned-pack " + field + " field");
    }

    private static void ValidatePersistenceAndProvenance(long seed, LoadedCorePack pack,
        StudioProjectService projects, ProjectJsonCodec codec)
    {
        var generated = projects.GenerateCrypt(seed, pack);
        Check(generated.Success && generated.Value != null, "Crypt persistence source generated for " + seed);
        var bytes = codec.WriteCanonical(generated.Value!);
        var loaded = codec.ReadAndValidate(bytes);
        Check(loaded.Success && loaded.Value != null, "Crypt strict Save/Open accepts seed " + seed);
        Check(codec.WriteCanonical(loaded.Value!).SequenceEqual(bytes), "Crypt Save/Open canonical bytes preserved for " + seed);
        Check(projects.AssessCompatibility(loaded.Value!, pack).CanRegenerate,
            "Crypt exact provenance remains compatible after Save/Open for " + seed);
        var regenerated = projects.Regenerate(loaded.Value!, pack);
        Check(regenerated.Success && regenerated.Value != null
            && codec.WriteCanonical(regenerated.Value!).SequenceEqual(bytes),
            "Crypt regeneration is byte-identical after Save/Open for " + seed);

        var staleRequestOrigin = new GenerationOrigin(loaded.Value!.Origin.GeneratorId,
            loaded.Value.Origin.GeneratorVersion, loaded.Value.Origin.RulesRevision,
            loaded.Value.Origin.DungeonTypeId, loaded.Value.Origin.Seed,
            new string('0', 64), loaded.Value.Origin.PackLockFingerprint, loaded.Value.Origin.GenerationResultDigest);
        var staleRequest = loaded.Value.WithOrigin(staleRequestOrigin);
        Check(!projects.AssessCompatibility(staleRequest, pack).CanRegenerate,
            "Crypt stale request digest does not authorize regeneration");
        var staleProfileOrigin = new GenerationOrigin(loaded.Value.Origin.GeneratorId,
            loaded.Value.Origin.GeneratorVersion, "studio.crypt/v2", loaded.Value.Origin.DungeonTypeId,
            loaded.Value.Origin.Seed, loaded.Value.Origin.RequestDigest, loaded.Value.Origin.PackLockFingerprint,
            loaded.Value.Origin.GenerationResultDigest);
        Check(!projects.AssessCompatibility(loaded.Value.WithOrigin(staleProfileOrigin), pack).CanRegenerate,
            "Crypt mismatched profile rules revision does not authorize regeneration");
    }

    private static void ValidateSeparateProcessReproduction()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "DungeonStudio-Crypt-Repro-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);
        var passed = false;
        try
        {
            foreach (var seed in new long[] { 42, -21 })
            {
                var runA = Path.Combine(tempRoot, "a-" + seed.ToString(CultureInfo.InvariantCulture));
                var runB = Path.Combine(tempRoot, "b-" + seed.ToString(CultureInfo.InvariantCulture));
                Directory.CreateDirectory(runA);
                Directory.CreateDirectory(runB);
                var outputA = Path.Combine(tempRoot, "crypt-" + seed.ToString(CultureInfo.InvariantCulture) + "-a.json");
                var outputB = Path.Combine(tempRoot, "crypt-" + seed.ToString(CultureInfo.InvariantCulture) + "-b.json");
                var resultA = RunChild(seed, "en-US", outputA, runA);
                Check(resultA.ExitCode == 0 && File.Exists(outputA),
                    "fresh Crypt child process succeeds seed " + seed + " en-US: " + resultA.Output + resultA.Error);
                var resultB = RunChild(seed, "tr-TR", outputB, runB);
                Check(resultB.ExitCode == 0 && File.Exists(outputB),
                    "fresh Crypt child process succeeds seed " + seed + " tr-TR: " + resultB.Output + resultB.Error);
                Check(File.ReadAllBytes(outputA).SequenceEqual(File.ReadAllBytes(outputB)),
                    "Crypt canonical output is byte-identical across working directory/locale for seed " + seed);
                Console.WriteLine("CRYPT_PROCESS_REPRO seed=" + seed.ToString(CultureInfo.InvariantCulture)
                    + " sha256=" + DeterministicEncoding.Hex(DeterministicEncoding.HashRaw(File.ReadAllBytes(outputA)))
                    + " cultures=en-US,tr-TR exitCodes=" + resultA.ExitCode + "," + resultB.ExitCode);
            }
            passed = true;
        }
        finally
        {
            if (passed && Directory.Exists(tempRoot)) Directory.Delete(tempRoot, recursive: true);
            else Console.Error.WriteLine("Crypt process-reproduction artifacts retained at " + tempRoot);
        }
    }

    private static (int ExitCode, string Output, string Error) RunChild(long seed, string culture,
        string outputPath, string workingDirectory)
    {
        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("Cannot identify the test runner executable.");
        var start = new ProcessStartInfo(executable)
        {
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        if (string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase))
            start.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
        start.ArgumentList.Add("--crypt-write");
        start.ArgumentList.Add(seed.ToString(CultureInfo.InvariantCulture));
        start.ArgumentList.Add(culture);
        start.ArgumentList.Add(outputPath);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start the Crypt child test process.");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(30_000))
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
            return (-1, output.GetAwaiter().GetResult(), error.GetAwaiter().GetResult() + " child timed out after 30 seconds");
        }
        Task.WaitAll(output, error);
        return (process.ExitCode, output.Result, error.Result);
    }

    private static EffectiveDungeonRules CopyRules(EffectiveDungeonRules source, string revision, string fingerprint) =>
        new(source.DungeonTypeId, revision, fingerprint, source.PackLock, source.Appearance,
            source.EntranceLabel, source.ExitLabel, source.RoomLabel, source.EntranceTags, source.ExitTags,
            source.RoomTags, source.EntranceDefinitionId, source.ExitDefinitionId, source.RoomDefinitionId,
            source.DoorDefinitionId);

    private static EffectiveDungeonRules CopyRulesWithContent(EffectiveDungeonRules source,
        MapAppearance? appearance = null, string? entranceDefinitionId = null, string? exitDefinitionId = null,
        string? roomDefinitionId = null, string? doorDefinitionId = null) =>
        new(source.DungeonTypeId, source.RulesRevision, source.PackLockFingerprint, source.PackLock,
            appearance ?? source.Appearance, source.EntranceLabel, source.ExitLabel, source.RoomLabel,
            source.EntranceTags, source.ExitTags, source.RoomTags,
            entranceDefinitionId ?? source.EntranceDefinitionId,
            exitDefinitionId ?? source.ExitDefinitionId,
            roomDefinitionId ?? source.RoomDefinitionId,
            doorDefinitionId ?? source.DoorDefinitionId);

    private static byte[] ExpectedRequestDigest(long seed, EffectiveDungeonRules rules) => DeterministicEncoding.Hash(
        DeterministicEncoding.Utf8("studio-crypt-request/v1"),
        DeterministicEncoding.Utf8(CryptDungeonGenerator.GeneratorId),
        DeterministicEncoding.Int32(CryptDungeonGenerator.GeneratorVersion),
        DeterministicEncoding.Utf8(rules.DungeonTypeId),
        DeterministicEncoding.Utf8(CryptDungeonGenerator.ProfileRulesRevision),
        DeterministicEncoding.Utf8(CryptDungeonGenerator.PackRulesRevision),
        DeterministicEncoding.ParseLowerHex(rules.PackLockFingerprint, 32),
        DeterministicEncoding.Int64(seed));

    private static int Draw(byte[] requestDigest, string key, int bound) =>
        DeterministicEncoding.Hash(DeterministicEncoding.Utf8("studio-crypt-draw/v1"), requestDigest,
            DeterministicEncoding.Utf8(key))[0] % bound;

    private static string RoomKey(RoomModel room) => room.ContentSnapshot.Tags.Single(tag => tag.StartsWith("crypt/", StringComparison.Ordinal))[6..];
    private static bool HasRoom(DungeonDocument document, string key) => document.Rooms.Any(room => RoomKey(room) == key);
    private static bool EdgeHas(DungeonDocument document, string first, string second) => document.Connections.Any(connection =>
    {
        var from = RoomKey(document.Rooms.Single(room => room.Id == connection.FromRoomId));
        var to = RoomKey(document.Rooms.Single(room => room.Id == connection.ToRoomId));
        var pair = SortPair(from, to);
        return pair == SortPair(first, second);
    });

    private static Dictionary<string, List<string>> BuildGraph(DungeonDocument document,
        IReadOnlyDictionary<string, string> roomKeyById)
    {
        var graph = document.Rooms.ToDictionary(room => roomKeyById[room.Id], _ => new List<string>(), StringComparer.Ordinal);
        foreach (var edge in document.Connections)
        {
            var a = roomKeyById[edge.FromRoomId];
            var b = roomKeyById[edge.ToRoomId];
            graph[a].Add(b);
            graph[b].Add(a);
        }
        return graph;
    }

    private static Dictionary<string, int> Depths(string start, IReadOnlyDictionary<string, List<string>> graph)
    {
        var depths = new Dictionary<string, int>(StringComparer.Ordinal) { [start] = 0 };
        var queue = new Queue<string>();
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var next in graph[current].OrderBy(value => value, StringComparer.Ordinal))
            {
                if (depths.ContainsKey(next)) continue;
                depths.Add(next, depths[current] + 1);
                queue.Enqueue(next);
            }
        }
        return depths;
    }

    private static bool ReachableWithout(string start, string target, string excluded,
        IReadOnlyDictionary<string, List<string>> graph)
    {
        if (start == excluded || target == excluded) return false;
        var visited = new HashSet<string>(StringComparer.Ordinal) { start };
        var queue = new Queue<string>();
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (current == target) return true;
            foreach (var next in graph[current])
            {
                if (next == excluded || !visited.Add(next)) continue;
                queue.Enqueue(next);
            }
        }
        return false;
    }

    private static int Degree(string roomId, IEnumerable<ConnectionModel> connections) =>
        connections.Count(connection => connection.FromRoomId == roomId || connection.ToRoomId == roomId);

    private static string GraphSignature(DungeonDocument document)
    {
        var keyById = document.Rooms.ToDictionary(room => room.Id, RoomKey, StringComparer.Ordinal);
        var edges = document.Connections.Select(connection =>
        {
            var pair = SortPair(keyById[connection.FromRoomId], keyById[connection.ToRoomId]);
            return EdgeSortKey(pair.A, pair.B);
        }).OrderBy(value => value, StringComparer.Ordinal);
        return string.Join("|", keyById.Values.OrderBy(value => value, StringComparer.Ordinal))
            + "#" + string.Join("|", edges);
    }

    private static DungeonDocument RotateCosmetically(DungeonDocument document, ProjectJsonCodec codec)
    {
        static PointCm TurnPoint(PointCm point) => new(checked(-point.Y), point.X);
        static (PointCm A, PointCm B) Sort(PointCm first, PointCm second) =>
            first.CompareTo(second) <= 0 ? (first, second) : (second, first);
        static PolygonCm TurnPolygon(PolygonCm polygon) => PolygonGeometry.Normalize(polygon.Vertices.Select(TurnPoint));

        var rooms = document.Rooms.Select(room => new RoomModel(room.Id, room.FloorId, TurnPolygon(room.Polygon),
            room.Role, room.ParentRoomId, room.RoomDefinitionId, room.ContentSnapshot, room.LabelOverride)).ToArray();
        var corridors = document.Corridors.Select(corridor => new CorridorModel(corridor.Id, corridor.ConnectionId,
            corridor.FloorId, TurnPolygon(corridor.Polygon), corridor.Route)).ToArray();
        var doors = document.Doors.Select(door =>
        {
            var segment = Sort(TurnPoint(door.A), TurnPoint(door.B));
            return new DoorModel(door.Id, door.RoomId, door.CorridorId, door.FloorId,
                segment.A, segment.B, door.DoorDefinitionId);
        }).ToArray();
        var rotated = document.WithEditingState(rooms, document.EntryRoomId, document.ExitRoomId,
            document.Connections, corridors, doors, document.SchemaVersion, document.GeometryProfile,
            document.DocumentState);
        return codec.FinalizeGeneration(rotated);
    }

    private static (string A, string B) SortPair(string first, string second) =>
        string.CompareOrdinal(first, second) <= 0 ? (first, second) : (second, first);

    private static string EdgeSortKey(string first, string second) =>
        string.CompareOrdinal(first, second) <= 0 ? first + "\0" + second : second + "\0" + first;

    private static void Check(bool result, string message)
    {
        assertions++;
        if (!result) throw new InvalidOperationException("FAIL: " + message);
    }
}
