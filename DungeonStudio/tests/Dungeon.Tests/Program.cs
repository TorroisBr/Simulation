using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Dungeon.Core;
using Dungeon.ProjectFiles;

internal static class Program
{
    private static int assertions;
    private static readonly ProjectJsonCodec Codec = new();
    private static readonly StudioProjectService Projects = new(Codec);
    private const string SpatialV2BranchingSeed42Sha256 = "692682955f16dcf31040920c5abb9665cb4f239174f5fac34da62156bdb60d40";
    private const string SpatialV2LoopedSeed42Sha256 = "ab02400e6cc6762b1fdd7031b41669ba8b199f3fd7567804f3aa5ddc2dcf7fd5";

    private static int Main(string[] args)
    {
        if (args.Contains("--corpus-self-tests", StringComparer.Ordinal))
        {
            try { return ComparativeGenerationCorpus.RunSelfTests(); }
            catch (Exception exception)
            {
                Console.Error.WriteLine("FAIL: comparative-corpus self-tests: " + exception);
                return 1;
            }
        }

        var loaded = ContentPackLoader.LoadBuiltInDirectory(Path.Combine(AppContext.BaseDirectory, "content", "core"));
        Check(loaded.Success && loaded.Value != null, "load bundled pack");
        if (!loaded.Success || loaded.Value == null)
        {
            foreach (var error in loaded.Diagnostics) Console.Error.WriteLine(error);
            return 1;
        }
        var pack = loaded.Value;
        var cryptWriteIndex = Array.IndexOf(args, "--crypt-write");
        if (cryptWriteIndex >= 0)
        {
            if (args.Length <= cryptWriteIndex + 3
                || !long.TryParse(args[cryptWriteIndex + 1], NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture, out var cryptSeed))
            {
                Console.Error.WriteLine("Usage: --crypt-write <signed-seed> <culture> <output-path>");
                return 2;
            }
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(args[cryptWriteIndex + 2]);
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(args[cryptWriteIndex + 2]);
            var cryptOutputPath = Path.GetFullPath(args[cryptWriteIndex + 3]);
            var cryptGenerated = Projects.GenerateCrypt(cryptSeed, pack);
            if (!cryptGenerated.Success || cryptGenerated.Value == null)
            {
                foreach (var diagnostic in cryptGenerated.Diagnostics) Console.Error.WriteLine(diagnostic);
                return 1;
            }
            var cryptBytes = Codec.WriteCanonical(cryptGenerated.Value);
            var cryptRead = Codec.ReadAndValidate(cryptBytes);
            if (!cryptRead.Success || cryptRead.Value == null)
            {
                foreach (var diagnostic in cryptRead.Diagnostics) Console.Error.WriteLine(diagnostic);
                return 1;
            }
            if (!Projects.AssessCompatibility(cryptRead.Value, pack).CanRegenerate)
            {
                Console.Error.WriteLine("Crypt output failed exact input compatibility after strict Save/Open.");
                return 1;
            }
            var cryptRegenerated = Projects.Regenerate(cryptRead.Value, pack);
            if (!cryptRegenerated.Success || cryptRegenerated.Value == null
                || !cryptBytes.SequenceEqual(Codec.WriteCanonical(cryptRegenerated.Value)))
            {
                Console.Error.WriteLine("Crypt output failed byte-identical regeneration after strict Save/Open.");
                return 1;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(cryptOutputPath)!);
            File.WriteAllBytes(cryptOutputPath, cryptBytes);
            Console.WriteLine("CRYPT_WRITE PASS seed=" + cryptSeed.ToString(CultureInfo.InvariantCulture)
                + " culture=" + CultureInfo.CurrentCulture.Name
                + " sha256=" + DeterministicEncoding.Hex(DeterministicEncoding.HashRaw(cryptBytes))
                + " bytes=" + cryptBytes.Length.ToString(CultureInfo.InvariantCulture)
                + " strictOpen=PASS regenerate=BYTE_IDENTICAL");
            return 0;
        }
        if (args.Contains("--comparison-corpus", StringComparer.Ordinal))
        {
            try { return ComparativeGenerationCorpus.Run(args, pack, Codec, Projects); }
            catch (Exception exception)
            {
                Console.Error.WriteLine("FAIL: comparative-corpus run: " + exception);
                return 1;
            }
        }
        if (args.Contains("--spline-only", StringComparer.Ordinal))
        {
            ValidateSplineCorridorRoutes(pack);
            Console.WriteLine("PASS: " + assertions + " focused spline assertions");
            return 0;
        }
        if (args.Contains("--crypt-only", StringComparer.Ordinal))
        {
            var focusedCryptAssertions = CryptGenerationTests.Run(pack, Projects, Codec);
            Console.WriteLine("PASS: focused Crypt v1 suite, " + focusedCryptAssertions + " assertions");
            return 0;
        }
        if (args.Contains("--write-goldens", StringComparer.Ordinal)) { WriteGoldens(pack); return 0; }
        if (args.Contains("--write-network-goldens", StringComparer.Ordinal)) { WriteNetworkGoldens(pack); return 0; }
        if (args.Contains("--write-crypt-goldens", StringComparer.Ordinal)) { WriteCryptGoldens(pack); return 0; }
        if (args.Contains("--print-goldens", StringComparer.Ordinal)) { PrintGoldens(pack); return 0; }
        if (args.Contains("--print-crypt-goldens", StringComparer.Ordinal)) { PrintCryptGoldens(pack); return 0; }
        if (args.Contains("--print-spatial-v2-baselines", StringComparer.Ordinal))
        {
            foreach (var profile in new[] { DungeonGenerationProfile.Branching, DungeonGenerationProfile.Looped })
            {
                var generated = Projects.GenerateSpatial(42, pack, profile);
                if (!generated.Success || generated.Value == null)
                {
                    foreach (var diagnostic in generated.Diagnostics) Console.Error.WriteLine(diagnostic);
                    return 1;
                }
                var digest = DeterministicEncoding.Hex(DeterministicEncoding.HashRaw(Codec.WriteCanonical(generated.Value)));
                Console.WriteLine($"Spatial v2 {profile} seed 42 canonical SHA-256: {digest}");
            }
            return 0;
        }

        foreach (var seed in new long[] { 42, -42, 0, long.MinValue, long.MaxValue })
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Golden", seed.ToString(CultureInfo.InvariantCulture) + ".dungeon.json");
            Check(File.Exists(path), "golden fixture exists " + seed);
            Check(Codec.WriteCanonical(Generate(seed, pack)).SequenceEqual(File.ReadAllBytes(path)), "canonical golden bytes " + seed);
        }

        var savedCulture = CultureInfo.CurrentCulture;
        var savedUiCulture = CultureInfo.CurrentUICulture;
        var cultureBaseline = Codec.WriteCanonical(Generate(42, pack));
        try
        {
            foreach (var cultureName in new[] { "tr-TR", "fr-FR", "ja-JP" })
            {
                Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
                Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
                Check(Codec.WriteCanonical(Generate(42, pack)).SequenceEqual(cultureBaseline), "culture-independent bytes " + cultureName);
            }
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = savedCulture;
            Thread.CurrentThread.CurrentUICulture = savedUiCulture;
        }

        var variation = new HashSet<string>(StringComparer.Ordinal);
        for (var seed = -100; seed <= 100; seed++)
        {
            var doc = Generate(seed, pack);
            Check(DungeonValidator.Validate(doc).Count == 0, "validator seed " + seed);
            Check(PhysicalReachable(doc), "physical reachability seed " + seed);
            Check(LogicalReachable(doc), "logical reachability seed " + seed);
            Check(GeometrySound(doc), "geometry and doors seed " + seed);
            Check(SceneOpeningsClear(doc), "scene wall openings seed " + seed);
            Check(SideRoomsHaveParents(doc), "leaf parent relationships seed " + seed);
            variation.Add(doc.Origin.GenerationResultDigest);
        }
        Check(variation.Count > 180, "bounded seeds create useful variation");

        var document = Generate(42, pack);
        var bytes = Codec.WriteCanonical(document);
        var tempDirectory = Path.Combine(Path.GetTempPath(), "DungeonStudio-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDirectory);
        var tempProject = Path.Combine(tempDirectory, "roundtrip.dungeon.json");
        var stored = AtomicProjectFileStore.Save(tempProject, bytes, null, explicitOverwrite: false, Codec);
        Check(stored.Success && stored.Value != null, "atomic first save");
        Check(AtomicProjectFileStore.ReadCapped(tempProject).SequenceEqual(bytes), "saved bytes match canonical snapshot");
        var failureSession = new EditorSession(Codec);
        Check(failureSession.Replace(0, document, asSaved: true).Success, "failure-injection session opens saved document");
        var failureEdit = failureSession.Apply(failureSession.Snapshot.Revision,
            new EditRoomLabelCommand(document.Rooms[0].Id, "Pending label survives failed save"));
        Check(failureEdit.Success && failureSession.Snapshot.IsDirty, "failure-injection session is dirty before save");
        var failureRevision = failureSession.Snapshot.Revision;
        var pendingBytes = Codec.WriteCanonical(failureSession.Snapshot.Document!);
        foreach (var failurePoint in Enum.GetValues<AtomicSaveFailurePoint>())
        {
            var reached = false;
            var failedSave = AtomicProjectFileStore.SaveWithFailureInjection(tempProject, pendingBytes, stored.Value,
                explicitOverwrite: false, Codec, (point, temporaryPath, _) =>
                {
                    if (point != failurePoint) return;
                    reached = true;
                    if (point == AtomicSaveFailurePoint.Verification)
                    {
                        File.WriteAllBytes(temporaryPath, Encoding.UTF8.GetBytes("{}"));
                        return;
                    }
                    throw new IOException("Injected pre-commit failure at " + point + ".");
                });
            Check(reached, "save failure point reached " + failurePoint);
            Check(!failedSave.Success, "injected save failure is reported " + failurePoint);
            Check(failedSave.Diagnostics.Any(d => d.Code == (failurePoint == AtomicSaveFailurePoint.Verification ? "save.verify" : "save.io")),
                "injected save failure diagnostic " + failurePoint);
            Check(File.ReadAllBytes(tempProject).SequenceEqual(bytes), "injected save failure retains destination bytes " + failurePoint);
            Check(failureSession.Snapshot.Revision == failureRevision && failureSession.Snapshot.IsDirty
                && failureSession.Snapshot.Document!.Rooms[0].DisplayLabel == "Pending label survives failed save",
                "injected save failure retains dirty session " + failurePoint);
            Check(Directory.GetFiles(tempDirectory, "*.tmp").Length == 0, "injected save failure cleans temporary file " + failurePoint);
        }
        var externallyChanged = bytes.Concat(Encoding.UTF8.GetBytes(" \r\n")).ToArray();
        File.WriteAllBytes(tempProject, externallyChanged);
        Check(Codec.ReadAndValidate(externallyChanged).Success, "noncanonical whitespace remains readable");
        var rejectedExternalSave = AtomicProjectFileStore.Save(tempProject, bytes, stored.Value, explicitOverwrite: false, Codec);
        Check(!rejectedExternalSave.Success && rejectedExternalSave.Diagnostics.Any(d => d.Code == "save.external-change"), "external disk edit detected");
        Check(AtomicProjectFileStore.ReadCapped(tempProject).SequenceEqual(externallyChanged), "external file retained on rejected save");
        File.Delete(tempProject);
        Directory.Delete(tempDirectory);
        var read = Codec.ReadAndValidate(bytes);
        Check(read.Success && read.Value != null, "read and validate project");
        Check(read.Value != null && Codec.WriteCanonical(read.Value).SequenceEqual(bytes), "canonical round trip");
        Check(read.Value?.Rooms.Select(r => r.Id).SequenceEqual(document.Rooms.Select(r => r.Id)) == true, "identity survives round trip");
        Check(read.Value?.Rooms.Select(r => GeometryText(r.Polygon)).SequenceEqual(document.Rooms.Select(r => GeometryText(r.Polygon))) == true, "geometry survives round trip");
        var unavailableOrigin = new GenerationOrigin("org.example.external", 7, document.Origin.RulesRevision,
            document.Origin.DungeonTypeId, document.Origin.Seed, document.Origin.RequestDigest,
            document.Origin.PackLockFingerprint, document.Origin.GenerationResultDigest);
        var unavailableGeneratorDocument = document.WithOrigin(unavailableOrigin);
        var unavailableGeneratorRead = Codec.ReadAndValidate(Codec.WriteCanonical(unavailableGeneratorDocument));
        Check(unavailableGeneratorRead.Success && unavailableGeneratorRead.Value != null, "materialized project opens with unavailable generator provenance");
        Check(!Projects.AssessCompatibility(unavailableGeneratorDocument, pack).CanRegenerate, "unavailable generator disables regeneration");
        var duplicate = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(bytes).Replace("\"schemaVersion\":1,", "\"schemaVersion\":1,\"schemaVersion\":1,", StringComparison.Ordinal));
        Check(!Codec.ReadAndValidate(duplicate).Success, "duplicate fields rejected");
        var unknown = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(bytes).TrimEnd('}') + ",\"newField\":true}");
        Check(!Codec.ReadAndValidate(unknown).Success, "unknown fields rejected");

        var disjointEdges = new List<ConnectionModel>();
        foreach (var candidate in document.Connections)
        {
            if (disjointEdges.All(edge => edge.FromRoomId != candidate.FromRoomId && edge.FromRoomId != candidate.ToRoomId
                && edge.ToRoomId != candidate.FromRoomId && edge.ToRoomId != candidate.ToRoomId))
                disjointEdges.Add(candidate);
            if (disjointEdges.Count == 2) break;
        }
        Check(disjointEdges.Count == 2, "find disjoint edges for delimiter-collision fixture");
        var collidingLogicalIds = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [disjointEdges[0].FromRoomId] = "a",
            [disjointEdges[0].ToRoomId] = "b\0c",
            [disjointEdges[1].FromRoomId] = "a\0b",
            [disjointEdges[1].ToRoomId] = "c"
        };
        var logicalPairCollision = RemapRoomIds(document, collidingLogicalIds);
        Check(DungeonValidator.Validate(logicalPairCollision).Count == 0, "distinct logical room pairs remain distinct with embedded NULs");

        var reservedRooms = collidingLogicalIds.Keys.ToHashSet(StringComparer.Ordinal);
        var availableDoors = document.Doors.Where(door => !reservedRooms.Contains(door.RoomId)).ToArray();
        DoorModel? firstPairDoor = null;
        DoorModel? secondPairDoor = null;
        for (var i = 0; i < availableDoors.Length && secondPairDoor == null; i++)
        for (var j = i + 1; j < availableDoors.Length; j++)
            if (availableDoors[i].RoomId != availableDoors[j].RoomId && availableDoors[i].CorridorId != availableDoors[j].CorridorId)
            { firstPairDoor = availableDoors[i]; secondPairDoor = availableDoors[j]; break; }
        Check(firstPairDoor != null && secondPairDoor != null, "find distinct room/corridor pairs for delimiter-collision fixture");
        var collidingDoorRoomIds = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [firstPairDoor!.RoomId] = "r",
            [secondPairDoor!.RoomId] = "r\0s"
        };
        var collidingDoorCorridorIds = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [firstPairDoor.CorridorId] = "s\0t",
            [secondPairDoor.CorridorId] = "t"
        };
        var doorPairCollision = RemapRoomAndCorridorIds(document, collidingDoorRoomIds, collidingDoorCorridorIds);
        Check(DungeonValidator.Validate(doorPairCollision).Count == 0, "distinct room/corridor pairs remain distinct with embedded NULs");

        var firstDoor = document.Doors[0];
        var brokenDoor = new DoorModel(firstDoor.Id, firstDoor.RoomId, firstDoor.CorridorId, firstDoor.FloorId,
            new PointCm(firstDoor.A.X + 1, firstDoor.A.Y), firstDoor.B, firstDoor.DoorDefinitionId);
        Check(DungeonValidator.Validate(Copy(document, doors: document.Doors.Select(d => d.Id == brokenDoor.Id ? brokenDoor : d))).Count > 0, "misaligned door rejected");
        var narrowEnd = firstDoor.A.X == firstDoor.B.X
            ? new PointCm(firstDoor.B.X, firstDoor.A.Y + DocumentLimits.MinimumPassageWidthCm - 1)
            : new PointCm(firstDoor.A.X + DocumentLimits.MinimumPassageWidthCm - 1, firstDoor.B.Y);
        var narrowDoor = new DoorModel(firstDoor.Id, firstDoor.RoomId, firstDoor.CorridorId, firstDoor.FloorId,
            firstDoor.A, narrowEnd, firstDoor.DoorDefinitionId);
        Check(DungeonValidator.Validate(Copy(document, doors: document.Doors.Select(door => door.Id == narrowDoor.Id ? narrowDoor : door)))
            .Any(e => e.Code == "door.width"), "door below minimum width rejected");
        var overlappingDoor = new DoorModel("door-overlap-test", firstDoor.RoomId, firstDoor.CorridorId, firstDoor.FloorId,
            firstDoor.A, firstDoor.B, firstDoor.DoorDefinitionId);
        Check(DungeonValidator.Validate(Copy(document, doors: document.Doors.Concat(new[] { overlappingDoor })))
            .Any(e => e.Code == "door.duplicate"), "overlapping duplicate door rejected");
        var firstConnection = document.Connections[0];
        var alternativeConnection = document.Connections.First(connection => connection.Id != firstConnection.Id
            && connection.FromRoomId != firstConnection.FromRoomId && connection.FromRoomId != firstConnection.ToRoomId
            && connection.ToRoomId != firstConnection.FromRoomId && connection.ToRoomId != firstConnection.ToRoomId);
        var falsePhysicalEdge = new ConnectionModel(firstConnection.Id, alternativeConnection.FromRoomId, alternativeConnection.ToRoomId);
        Check(DungeonValidator.Validate(Copy(document, connections: document.Connections.Select(connection =>
            connection.Id == firstConnection.Id ? falsePhysicalEdge : connection))).Any(e => e.Code == "physical.edge-mismatch"),
            "logical edge inconsistent with physical door endpoints rejected");
        var roomA = document.Rooms[0];
        var roomB = document.Rooms[1];
        var roomABox = Box(roomA.Polygon);
        var roomBBox = Box(roomB.Polygon);
        var roomOverlap = Copy(document, rooms: document.Rooms.Select(room => room.Id == roomB.Id ? WithPolygon(room, roomA.Polygon) : room));
        Check(DungeonValidator.Validate(roomOverlap).Any(e => e.Code == "geometry.rooms-touch"), "overlapping rooms rejected");
        var roomTouch = Rect(roomABox.MaxX, roomABox.MinY, roomABox.MaxX + roomBBox.MaxX - roomBBox.MinX,
            roomABox.MinY + roomBBox.MaxY - roomBBox.MinY);
        Check(DungeonValidator.Validate(Copy(document, rooms: document.Rooms.Select(room => room.Id == roomB.Id ? WithPolygon(room, roomTouch) : room)))
            .Any(e => e.Code == "geometry.rooms-touch"), "edge-touching rooms rejected");
        var roomCornerTouch = Rect(roomABox.MaxX, roomABox.MaxY, roomABox.MaxX + roomBBox.MaxX - roomBBox.MinX,
            roomABox.MaxY + roomBBox.MaxY - roomBBox.MinY);
        Check(DungeonValidator.Validate(Copy(document, rooms: document.Rooms.Select(room => room.Id == roomB.Id ? WithPolygon(room, roomCornerTouch) : room)))
            .Any(e => e.Code == "geometry.rooms-touch"), "corner-only touching rooms rejected");
        var badRing = new PolygonCm(roomA.Polygon.Vertices.Reverse());
        Check(DungeonValidator.Validate(Copy(document, rooms: document.Rooms.Select(room => room.Id == roomA.Id ? WithPolygon(room, badRing) : room)))
            .Any(e => e.Code == "geometry.ring"), "non-normalized room ring rejected");
        var outOfBoundsRoom = Rect(DocumentLimits.MaxCoordinateCm + 1, 0, DocumentLimits.MaxCoordinateCm + 501, 500);
        Check(DungeonValidator.Validate(Copy(document, rooms: document.Rooms.Select(room => room.Id == roomA.Id ? WithPolygon(room, outOfBoundsRoom) : room)))
            .Any(e => e.Code == "geometry.bounds"), "room beyond coordinate limits rejected");
        var firstCorridor = document.Corridors[0];
        var secondCorridor = document.Corridors[1];
        Check(DungeonValidator.Validate(Copy(document, rooms: document.Rooms.Select(room => room.Id == roomA.Id ? WithPolygon(room, firstCorridor.Polygon) : room)))
            .Any(e => e.Code == "geometry.corridor-overlap"), "corridor interior overlapping a room rejected");
        Check(DungeonValidator.Validate(Copy(document, corridors: document.Corridors.Select(corridor => corridor.Id == secondCorridor.Id
            ? WithPolygon(corridor, firstCorridor.Polygon) : corridor))).Any(e => e.Code == "geometry.corridors-touch"), "overlapping corridors rejected");
        var badCorridorRing = new PolygonCm(firstCorridor.Polygon.Vertices.Reverse());
        Check(DungeonValidator.Validate(Copy(document, corridors: document.Corridors.Select(corridor => corridor.Id == firstCorridor.Id
            ? WithPolygon(corridor, badCorridorRing) : corridor))).Any(e => e.Code == "geometry.ring"), "non-normalized corridor ring rejected");
        Check(DungeonValidator.Validate(Copy(document, floors: document.Floors.Concat(new[] { new FloorModel("floor-extra", 1, "Upper") })))
            .Any(e => e.Code == "floor.count"), "unsupported multiple-floor project rejected");
        Check(DungeonValidator.Validate(Copy(document, geometryProfile: "unsupported-profile/v2"))
            .Any(e => e.Code == "geometry.unsupported"), "unsupported geometry profile rejected");
        Check(DungeonValidator.Validate(Copy(document, corridors: document.Corridors.Skip(1))).Count > 0, "missing physical corridor rejected");
        Check(DungeonValidator.Validate(Copy(document, rooms: document.Rooms.Concat(new[] { document.Rooms[0] }))).Count > 0, "duplicate room identities rejected without validator failure");

        var session = new EditorSession(Codec);
        Check(session.Replace(0, document, asSaved: true).Success, "session open");
        var room = document.Rooms[0];
        var applied = session.Apply(session.Snapshot.Revision, new EditRoomLabelCommand(room.Id, "Crypt \"Étage\"\nwest"));
        Check(applied.Success && session.Snapshot.IsDirty, "label edit is dirty");
        Check(Encoding.UTF8.GetString(Codec.WriteCanonical(session.Snapshot.Document!)).Contains("\\u000a", StringComparison.Ordinal), "canonical control escaping");
        Check(session.Undo(session.Snapshot.Revision).Success && !session.Snapshot.IsDirty, "undo returns to saved state");
        Check(session.Redo(session.Snapshot.Revision).Success && session.Snapshot.IsDirty, "redo reapplies edit");
        var edited = session.Snapshot.Document!;
        session.MarkSaved(edited);
        Check(!session.Snapshot.IsDirty, "save marks the exact snapshot clean");
        var revision = session.Snapshot.Revision;
        Check(!session.Apply(revision - 1, new EditRoomLabelCommand(room.Id, "stale")).Success, "stale edit rejected");
        Check(session.Snapshot.Document!.Rooms.Single(r => r.Id == room.Id).DisplayLabel == "Crypt \"Étage\"\nwest", "stale edit leaves state unchanged");
        Check(Projects.AssessCompatibility(document, pack).CanRegenerate, "matching provenance allows regeneration");
        var editedDocument = document.WithRoomLabelOverride(document.Rooms[0].Id, "Edited label");
        Check(editedDocument.Origin.GenerationResultDigest == document.Origin.GenerationResultDigest, "label edit preserves generation result digest");
        Check(Projects.AssessCompatibility(editedDocument, pack).CanRegenerate, "authored label does not break generator provenance");
        var altered = new GenerationOrigin(document.Origin.GeneratorId, document.Origin.GeneratorVersion, document.Origin.RulesRevision,
            document.Origin.DungeonTypeId, document.Origin.Seed, new string('0', 64), document.Origin.PackLockFingerprint, document.Origin.GenerationResultDigest);
        Check(!Projects.AssessCompatibility(document.WithOrigin(altered), pack).CanRegenerate, "provenance mismatch blocks regeneration");
        var beforeFailedOpen = session.Snapshot.Document;
        Check(!Codec.ReadAndValidate(Encoding.UTF8.GetBytes("{\"format\":\"bad\"}")).Success, "malformed document rejected");
        Check(ReferenceEquals(beforeFailedOpen, session.Snapshot.Document), "failed open preserves current session");
        var cryptAssertions = CryptGenerationTests.Run(pack, Projects, Codec);
        ValidateNetworkGeneration(pack);
        ValidateSpatialGeneration(pack);
        ValidateEditableCorridorPaths(pack);
        ValidateSplineCorridorRoutes(pack);
        Console.WriteLine("PASS: " + assertions + " legacy assertions; " + cryptAssertions
            + " Crypt assertions; 201 legacy seeds; 5 legacy + 2 network + 4 Crypt golden files; "
            + "spatial v2 profiles and spline routes validated; pack " + pack.PackHash);
        return 0;
    }

    private static DungeonDocument Generate(long seed, LoadedCorePack pack)
    {
        var result = Projects.Generate(seed, pack);
        Check(result.Success && result.Value != null, "generate " + seed);
        return result.Value!;
    }

    private static void ValidateNetworkGeneration(LoadedCorePack pack)
    {
        foreach (var profile in new[] { DungeonGenerationProfile.Branching, DungeonGenerationProfile.Looped })
        {
            var name = profile == DungeonGenerationProfile.Branching ? "Branching-42.dungeon.json" : "Looped-42.dungeon.json";
            var fixturePath = Path.Combine(AppContext.BaseDirectory, "Golden", "Network", name);
            Check(File.Exists(fixturePath), "network golden fixture exists " + name);
            var generatedGolden = Projects.Generate(42, pack, profile);
            Check(generatedGolden.Success && generatedGolden.Value != null, "network golden generation " + profile);
            Check(Codec.WriteCanonical(generatedGolden.Value!).SequenceEqual(File.ReadAllBytes(fixturePath)),
                "network canonical golden bytes " + profile);

            var outputHashes = new HashSet<string>(StringComparer.Ordinal);
            var layouts = new HashSet<string>(StringComparer.Ordinal);
            var polygonSeeds = new List<long>();
            for (var seed = -10; seed <= 10; seed++)
            {
                var firstResult = Projects.Generate(seed, pack, profile);
                var repeatResult = Projects.Generate(seed, pack, profile);
                Check(firstResult.Success && firstResult.Value != null, "network generation " + profile + " seed " + seed
                    + ": " + string.Join("; ", firstResult.Diagnostics));
                Check(repeatResult.Success && repeatResult.Value != null, "network repeated generation " + profile + " seed " + seed
                    + ": " + string.Join("; ", repeatResult.Diagnostics));
                var document = firstResult.Value!;
                Check(DungeonValidator.Validate(document).Count == 0, "network geometry validator " + profile + " seed " + seed);
                Check(LogicalReachable(document), "network logical connectivity " + profile + " seed " + seed);
                Check(PhysicalReachable(document), "network physical connectivity " + profile + " seed " + seed);
                Check(document.Origin.GeneratorId == NetworkDungeonGenerator.GeneratorId(profile), "network provenance " + profile);
                Check(document.Connections.Count == document.Rooms.Count - 1
                    + (profile == DungeonGenerationProfile.Looped ? 1 : 0), "network profile edge count " + profile + " seed " + seed);
                Check(DungeonGraphTopology.CycleRank(document)
                    == (profile == DungeonGenerationProfile.Looped ? 1 : 0),
                    "network multigraph cycle rank " + profile + " seed " + seed);
                if (document.SchemaVersion == 2) polygonSeeds.Add(seed);
                Check(document.Corridors.Count == document.Connections.Count
                    && document.Doors.Count == document.Connections.Count * 2, "network passage and door counts " + profile + " seed " + seed);
                if (profile == DungeonGenerationProfile.Branching)
                    Check(document.Rooms.Any(room => document.Connections.Count(edge => edge.FromRoomId == room.Id || edge.ToRoomId == room.Id) >= 3),
                        "network branching degree " + seed);
                else
                    Check(document.Connections.Count - document.Rooms.Count + 1 == 1, "network single-cycle profile " + seed);

                var firstBytes = Codec.WriteCanonical(document);
                var repeatBytes = Codec.WriteCanonical(repeatResult.Value!);
                Check(firstBytes.SequenceEqual(repeatBytes), "network repeat canonical bytes " + profile + " seed " + seed);
                outputHashes.Add(DeterministicEncoding.Hex(DeterministicEncoding.HashRaw(firstBytes)));
                layouts.Add(string.Join("|", document.Rooms.OrderBy(room => room.Id, StringComparer.Ordinal)
                    .Select(room => GeometryText(room.Polygon))));
            }
            Check(outputHashes.Count == 21, "network seed outputs vary " + profile);
            Check(layouts.Count > 15, "network room placement varies " + profile);
            var expectedPolygonSeeds = profile == DungeonGenerationProfile.Branching
                ? new long[] { -9 } : new long[] { -2 };
            Check(polygonSeeds.SequenceEqual(expectedPolygonSeeds), "network fallback route seeds " + profile);
        }

        foreach (var profile in new[] { DungeonGenerationProfile.Branching, DungeonGenerationProfile.Looped })
        {
            var generated = Projects.Generate(42, pack, profile);
            Check(generated.Success && generated.Value != null, "network roundtrip source " + profile);
            var bytes = Codec.WriteCanonical(generated.Value!);
            var loaded = Projects.Read(bytes);
            Check(loaded.Success && loaded.Value != null, "network roundtrip read " + profile);
            Check(loaded.Value != null && Codec.WriteCanonical(loaded.Value).SequenceEqual(bytes), "network roundtrip bytes " + profile);
            Check(Projects.AssessCompatibility(loaded.Value!, pack).CanRegenerate, "network regeneration compatibility " + profile);
            var regenerated = Projects.Regenerate(loaded.Value!, pack);
            Check(regenerated.Success && regenerated.Value != null
                && Codec.WriteCanonical(regenerated.Value).SequenceEqual(bytes), "network provenance regeneration " + profile);
        }
    }

    private static void ValidateSpatialGeneration(LoadedCorePack pack)
    {
        var hashes = new HashSet<string>(StringComparer.Ordinal);
        var layouts = new HashSet<string>(StringComparer.Ordinal);
        var hasL = false; var hasT = false; var hasWideRoom = false;
        foreach (var profile in new[] { DungeonGenerationProfile.Branching, DungeonGenerationProfile.Looped })
        for (var seed = 0; seed < 12; seed++)
        {
            var first = Projects.GenerateSpatial(seed, pack, profile);
            var repeated = Projects.GenerateSpatial(seed, pack, profile);
            Check(first.Success && first.Value != null, "spatial profile generation " + profile + " seed " + seed
                + ": " + string.Join("; ", first.Diagnostics));
            Check(repeated.Success && repeated.Value != null, "spatial repeated generation " + profile + " seed " + seed);
            var document = first.Value!;
            Check(document.Origin.GeneratorId == SpatialNetworkDungeonGenerator.GeneratorId(profile)
                && document.Origin.GeneratorVersion == SpatialNetworkDungeonGenerator.GeneratorVersion,
                "spatial profile provenance " + profile + " seed " + seed);
            Check(document.SchemaVersion == 2 && document.GeometryProfile == "simple-polygon-single-floor/v1",
                "spatial polygon document profile " + profile + " seed " + seed);
            Check(DungeonValidator.Validate(document).Count == 0, "spatial physical validation " + profile + " seed " + seed);
            Check(PhysicalReachable(document) && LogicalReachable(document), "spatial connectivity " + profile + " seed " + seed);
            Check(document.Connections.Count == document.Rooms.Count - 1
                + (profile == DungeonGenerationProfile.Looped ? 1 : 0), "spatial edge count " + profile + " seed " + seed);
            Check(DungeonGraphTopology.CycleRank(document)
                == (profile == DungeonGenerationProfile.Looped ? 1 : 0),
                "spatial multigraph cycle rank " + profile + " seed " + seed);
            Check(document.Doors.Count == document.Connections.Count * 2,
                "spatial paired portals " + profile + " seed " + seed);
            Check(document.Rooms.All(room => PolygonGeometry.IsCanonical(room.Polygon) && PolygonGeometry.IsSimple(room.Polygon)),
                "spatial simple room rings " + profile + " seed " + seed);
            if (profile == DungeonGenerationProfile.Branching)
                Check(document.Rooms.Any(room => document.Connections.Count(edge => edge.FromRoomId == room.Id || edge.ToRoomId == room.Id) >= 3),
                    "spatial branch degree " + seed);
            else
                Check(document.Connections.Count - document.Rooms.Count + 1 == 1, "spatial one-cycle topology " + seed);

            var scene = DungeonSceneBuilder.Build(document);
            Check(scene.Labels.All(label => PolygonGeometry.PointLocation(
                document.Rooms.Single(room => room.Id == label.RoomId).Polygon, label.Center) == 1),
                "spatial labels inside room geometry " + profile + " seed " + seed);
            foreach (var room in document.Rooms)
            {
                hasL |= room.Polygon.Vertices.Count == 6;
                hasT |= room.Polygon.Vertices.Count == 8;
                var width = room.Polygon.Vertices.Max(point => point.X) - room.Polygon.Vertices.Min(point => point.X);
                var height = room.Polygon.Vertices.Max(point => point.Y) - room.Polygon.Vertices.Min(point => point.Y);
                hasWideRoom |= room.Polygon.Vertices.Count == 4 && (long)width * height >= 1_500_000;
            }
            var bytes = Codec.WriteCanonical(document);
            Check(bytes.SequenceEqual(Codec.WriteCanonical(repeated.Value!)),
                "spatial deterministic canonical bytes " + profile + " seed " + seed);
            hashes.Add(DeterministicEncoding.Hex(DeterministicEncoding.HashRaw(bytes)));
            layouts.Add(string.Join("|", document.Rooms.OrderBy(room => room.Id, StringComparer.Ordinal)
                .Select(room => GeometryText(room.Polygon))));
        }
        Check(hashes.Count == 24 && layouts.Count == 24, "spatial profiles vary across seeds");
        Check(hasL && hasT && hasWideRoom, "spatial corpus includes L, T and large rectangular rooms");

        foreach (var profile in new[] { DungeonGenerationProfile.Branching, DungeonGenerationProfile.Looped })
        {
            var generated = Projects.GenerateSpatial(42, pack, profile);
            Check(generated.Success && generated.Value != null, "spatial persistence source " + profile);
            if (generated.Value != null)
            {
                var digest = DeterministicEncoding.Hex(DeterministicEncoding.HashRaw(Codec.WriteCanonical(generated.Value)));
                var expectedDigest = profile == DungeonGenerationProfile.Branching
                    ? SpatialV2BranchingSeed42Sha256
                    : SpatialV2LoopedSeed42Sha256;
                Check(digest == expectedDigest, $"spatial v2 baseline from 3ba5ba10 {profile} seed 42 ({digest})");
            }
            var bytes = Projects.SaveBytes(generated.Value!);
            var loaded = Projects.Read(bytes);
            Check(loaded.Success && loaded.Value != null, "spatial persistence reload " + profile);
            Check(loaded.Value != null && Codec.WriteCanonical(loaded.Value).SequenceEqual(bytes),
                "spatial exact canonical round trip " + profile);
            Check(Projects.AssessCompatibility(loaded.Value!, pack).CanRegenerate, "spatial provenance compatibility " + profile);
            var regenerated = Projects.Regenerate(loaded.Value!, pack);
            Check(regenerated.Success && regenerated.Value != null
                && Codec.WriteCanonical(regenerated.Value).SequenceEqual(bytes), "spatial exact regeneration " + profile);
        }
    }

    private static void ValidateEditableCorridorPaths(LoadedCorePack pack)
    {
        var sourceResult = Projects.GenerateSpatial(42, pack, DungeonGenerationProfile.Looped);
        Check(sourceResult.Success && sourceResult.Value != null, "corridor path edit source generation");
        var source = sourceResult.Value!;
        var routeCandidate = source.Connections
            .Select(connection => (Connection: connection, HasPath: CorridorRouteGeometry.TryGetCenterLine(source, connection, out var path), Path: path))
            .FirstOrDefault(item => item.HasPath && item.Path.Count >= 4);
        Check(routeCandidate.Connection != null, "spatial source contains a movable orthogonal passage segment");
        if (routeCandidate.Connection == null) return;

        var session = new EditorSession(Codec);
        Check(session.Replace(session.Snapshot.Revision, source, asSaved: true).Success, "corridor route edit session source");
        var bends = routeCandidate.Path.Skip(1).Take(routeCandidate.Path.Count - 2).ToArray();
        var manual = session.Apply(session.Snapshot.Revision,
            new SetCorridorRouteCommand(routeCandidate.Connection.Id, bends));
        Check(manual.Success && manual.Value?.Document?.SchemaVersion == 3, "manual route promotes authoring document to schema v3");
        Check(manual.Value?.Document?.Corridors.Single(item => item.ConnectionId == routeCandidate.Connection.Id).Route.Mode
            == CorridorRouteMode.Manual, "manual path mode committed");
        var manualBytes = Codec.WriteCanonical(manual.Value!.Document!);
        var manualRead = Codec.ReadAndValidate(manualBytes);
        Check(manualRead.Success && manualRead.Value != null, "manual route persistence read");
        Check(manualRead.Value != null && Codec.WriteCanonical(manualRead.Value).SequenceEqual(manualBytes),
            "manual route exact canonical save/reopen");

        var duplicateRouteJson = JsonNode.Parse(Encoding.UTF8.GetString(manualBytes))!.AsObject();
        var routeCorridors = duplicateRouteJson["corridors"]!.AsArray();
        var duplicateCorridor = routeCorridors.Select(item => item!.AsObject())
            .Single(item => item["connectionId"]!.GetValue<string>() == routeCandidate.Connection.Id).DeepClone().AsObject();
        duplicateCorridor["id"] = "second-corridor-for-route-validation";
        routeCorridors.Add(duplicateCorridor);
        var duplicateRead = Codec.ReadAndValidate(Encoding.UTF8.GetBytes(duplicateRouteJson.ToJsonString()));
        Check(!duplicateRead.Success && duplicateRead.Diagnostics.Count > 0,
            "malformed duplicate schema-v3 corridor returns diagnostics instead of throwing");

        var untouchedLegacyBytes = Codec.WriteCanonical(source);
        var untouchedLegacyRead = Codec.ReadAndValidate(untouchedLegacyBytes);
        Check(untouchedLegacyRead.Success && untouchedLegacyRead.Value != null
            && Codec.WriteCanonical(untouchedLegacyRead.Value).SequenceEqual(untouchedLegacyBytes),
            "unaltered generated schema-v2 projects retain their canonical geometry through reopen");

        var editedLegacy = source.WithRoomLabelOverride(source.Rooms[0].Id, "Edited legacy project");
        var editedLegacyRead = Codec.ReadAndValidate(Codec.WriteCanonical(editedLegacy));
        Check(editedLegacyRead.Success && editedLegacyRead.Value != null
            && editedLegacyRead.Value.Corridors.All(item => item.Route.Mode == CorridorRouteMode.Fixed),
            "edited legacy schema-v2 routes stay fixed when route ownership is not proven by the generation digest");

        var invalidBend = new[] { new PointCm(routeCandidate.Path[0].X + 50, routeCandidate.Path[0].Y + 25) };
        var revisionBeforeInvalid = session.Snapshot.Revision;
        var rejected = session.Apply(revisionBeforeInvalid, new SetCorridorRouteCommand(routeCandidate.Connection.Id, invalidBend));
        Check(!rejected.Success && session.Snapshot.Revision == revisionBeforeInvalid,
            "diagonal passage route is rejected without changing revision");

        var movableSegment = -1;
        var moveX = 0;
        var moveY = 0;
        for (var segment = 1; segment < routeCandidate.Path.Count - 2 && movableSegment < 0; segment++)
        {
            var vertical = routeCandidate.Path[segment].X == routeCandidate.Path[segment + 1].X;
            foreach (var delta in new[] { -100, -50, 50, 100, 200, -200, 400, -400 })
            {
                var dx = vertical ? delta : 0;
                var dy = vertical ? 0 : delta;
                var move = EditorCommandPreview.Apply(manual.Value!.Document!,
                    new MoveCorridorSegmentCommand(routeCandidate.Connection.Id, segment, dx, dy));
                if (!move.Success || move.Value == null) continue;
                movableSegment = segment;
                moveX = dx;
                moveY = dy;
                break;
            }
        }
        Check(movableSegment >= 0, "an interior path segment moves through the physical validators");
        if (movableSegment < 0) return;
        var moved = session.Apply(session.Snapshot.Revision,
            new MoveCorridorSegmentCommand(routeCandidate.Connection.Id, movableSegment, moveX, moveY));
        Check(moved.Success && moved.Value?.Document?.Corridors.Single(item => item.ConnectionId == routeCandidate.Connection.Id)
            .Route.Mode == CorridorRouteMode.Manual, "validated direct path segment move commits");
        var movedBytes = Codec.WriteCanonical(moved.Value!.Document!);
        Check(session.Undo(session.Snapshot.Revision).Success
            && Codec.WriteCanonical(session.Snapshot.Document!).SequenceEqual(manualBytes), "corridor path edit undo restores exact manual path");
        Check(session.Redo(session.Snapshot.Revision).Success
            && Codec.WriteCanonical(session.Snapshot.Document!).SequenceEqual(movedBytes), "corridor path edit redo restores exact moved path");

        var roomId = routeCandidate.Connection.FromRoomId;
        var blockedRoomMove = EditorCommandPreview.Apply(session.Snapshot.Document!, new MoveRoomCommand(roomId, 5_000, 0));
        Check(!blockedRoomMove.Success && blockedRoomMove.Diagnostics.Any(item => item.Code == "route.protected"),
            "room edits do not silently reroute manually edited corridors ("
                + string.Join("; ", blockedRoomMove.Diagnostics) + ")");
    }

    private static void ValidateSplineCorridorRoutes(LoadedCorePack pack)
    {
        var source = Generate(42, pack);
        var sourceBytes = Codec.WriteCanonical(source);
        (ConnectionModel Connection, IReadOnlyList<CubicBezierSegment> Segments, DungeonDocument Document)? accepted = null;
        foreach (var connection in source.Connections.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            var corridor = source.Corridors.Single(item => item.ConnectionId == connection.Id);
            var fromDoor = source.Doors.Single(item => item.CorridorId == corridor.Id && item.RoomId == connection.FromRoomId);
            var toDoor = source.Doors.Single(item => item.CorridorId == corridor.Id && item.RoomId == connection.ToRoomId);
            var fromRoom = source.Rooms.Single(item => item.Id == connection.FromRoomId);
            var toRoom = source.Rooms.Single(item => item.Id == connection.ToRoomId);
            if (!TestOutwardNormal(fromRoom, fromDoor, out var fromNormalX, out var fromNormalY)
                || !TestOutwardNormal(toRoom, toDoor, out var toNormalX, out var toNormalY)) continue;
            var start = new PointHalfCm(fromDoor.A.X + fromDoor.B.X, fromDoor.A.Y + fromDoor.B.Y);
            var end = new PointHalfCm(toDoor.A.X + toDoor.B.X, toDoor.A.Y + toDoor.B.Y);
            var deltaX = (long)end.X2 - start.X2;
            var deltaY = (long)end.Y2 - start.Y2;
            if ((deltaX == 0) == (deltaY == 0)) continue;
            var directionX = Math.Sign(deltaX);
            var directionY = Math.Sign(deltaY);
            var dotFrom = directionX * fromNormalX + directionY * fromNormalY;
            var dotTo = directionX * toNormalX + directionY * toNormalY;
            if (dotFrom <= 0 || dotTo >= 0) continue;
            if (deltaX != 0 && (fromNormalY != 0 || toNormalY != 0)
                || deltaY != 0 && (fromNormalX != 0 || toNormalX != 0)) continue;

            var distance = Math.Abs(deltaX != 0 ? deltaX : deltaY);
            if (distance < 800) continue;
            var lead = (int)Math.Min(400, Math.Max(100, distance / 4));
            var knotTangent = (int)Math.Max(100, distance / 4);
            var midpointX = checked((int)(start.X2 + deltaX / 2));
            var midpointY = checked((int)(start.Y2 + deltaY / 2));
            foreach (var bow in new[] { 300, -300, 600, -600, 900, -900 })
            {
                var knot = deltaX != 0
                    ? new PointHalfCm(midpointX, checked(midpointY + bow))
                    : new PointHalfCm(checked(midpointX + bow), midpointY);
                var tangentX = directionX * lead;
                var tangentY = directionY * lead;
                var knotX = directionX * knotTangent;
                var knotY = directionY * knotTangent;
                var segments = new[]
                {
                    new CubicBezierSegment(start,
                        new PointHalfCm(checked(start.X2 + tangentX), checked(start.Y2 + tangentY)),
                        new PointHalfCm(checked(knot.X2 - knotX), checked(knot.Y2 - knotY)), knot),
                    new CubicBezierSegment(knot,
                        new PointHalfCm(checked(knot.X2 + knotX), checked(knot.Y2 + knotY)),
                        new PointHalfCm(checked(end.X2 - tangentX), checked(end.Y2 - tangentY)), end)
                };
                var preview = EditorCommandPreview.Apply(source, new SetSplineCorridorRouteCommand(connection.Id, segments));
                if (!preview.Success || preview.Value == null) continue;
                accepted = (connection, segments, preview.Value);
                break;
            }
            if (accepted != null) break;
        }

        Check(accepted != null, "a bounded curved route fits the generated authoring geometry");
        if (accepted == null) return;
        var selected = accepted.Value;
        var selectedCorridor = selected.Document.Corridors.Single(item => item.ConnectionId == selected.Connection.Id);
        Check(selected.Document.SchemaVersion == 4 && selectedCorridor.Route.Mode == CorridorRouteMode.Spline,
            "spline command promotes only the edited project to schema v4");
        Check(selectedCorridor.Polygon.Vertices.Count > 4 && PolygonGeometry.IsSimple(selectedCorridor.Polygon),
            "spline materializes a simple physical polygon footprint");
        var fromDoorSelected = selected.Document.Doors.Single(item => item.CorridorId == selectedCorridor.Id && item.RoomId == selected.Connection.FromRoomId);
        var toDoorSelected = selected.Document.Doors.Single(item => item.CorridorId == selectedCorridor.Id && item.RoomId == selected.Connection.ToRoomId);
        Check(PolygonGeometry.IsSubsegmentOfBoundary(selectedCorridor.Polygon, fromDoorSelected.A, fromDoorSelected.B)
            && PolygonGeometry.IsSubsegmentOfBoundary(selectedCorridor.Polygon, toDoorSelected.A, toDoorSelected.B),
            "spline footprint preserves exact full-width portal caps");

        (ConnectionModel Connection, DungeonDocument Document)? oneSpanSpline = null;
        foreach (var connection in source.Connections.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            if (!SplineRouteGeometry.TryCreateInitialRoute(source, connection, out var initialSpans, out _)
                || initialSpans.Count != 1) continue;
            var initialPreview = EditorCommandPreview.Apply(source,
                new SetSplineCorridorRouteCommand(connection.Id, initialSpans));
            if (!initialPreview.Success || initialPreview.Value == null) continue;
            oneSpanSpline = (connection, initialPreview.Value);
            break;
        }
        Check(oneSpanSpline != null, "a valid new passage can start as a two-anchor, one-span spline");
        if (oneSpanSpline is { } simpleSpline)
        {
            var oneSpanRoute = simpleSpline.Document.Corridors.Single(item =>
                item.ConnectionId == simpleSpline.Connection.Id).Route;
            var oneSpanInsertion = EditorCommandPreview.Apply(simpleSpline.Document,
                new InsertSplineAnchorCommand(simpleSpline.Connection.Id, 0));
            Check(oneSpanRoute.SplineSegments.Count == 1
                && oneSpanInsertion.Success && oneSpanInsertion.Value != null
                && oneSpanInsertion.Value.Corridors.Single(item => item.ConnectionId == simpleSpline.Connection.Id)
                    .Route.SplineSegments.Count == 2
                && DungeonValidator.Validate(oneSpanInsertion.Value).Count == 0,
                "inserting on a new two-anchor spline creates a valid multi-span route");
        }

        var knotForWidth = selected.Segments[0].End;
        var nearKnotOffsets = selectedCorridor.Polygon.Vertices
            .Where(point => Math.Abs((long)point.X * 2 - knotForWidth.X2) <= 1_000)
            .Select(point => (long)point.Y * 2 - knotForWidth.Y2).ToArray();
        Check(nearKnotOffsets.Any(offset => offset >= 200) && nearKnotOffsets.Any(offset => offset <= -200),
            "swept footprint preserves at least 200 cm across the curved centerline");
        var widthSamples = new List<(double X, double Y)>();
        foreach (var segment in selected.Segments)
        foreach (var parameter in new[] { 0.02, 0.05, 0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8, 0.9, 0.95, 0.98 })
        {
            var centerline = EvaluateCubic(segment, parameter);
            var inverse = 1 - parameter;
            var tangentX = 3 * (inverse * inverse * (segment.Control1.X2 - segment.Start.X2)
                + 2 * inverse * parameter * (segment.Control2.X2 - segment.Control1.X2)
                + parameter * parameter * (segment.End.X2 - segment.Control2.X2));
            var tangentY = 3 * (inverse * inverse * (segment.Control1.Y2 - segment.Start.Y2)
                + 2 * inverse * parameter * (segment.Control2.Y2 - segment.Control1.Y2)
                + parameter * parameter * (segment.End.Y2 - segment.Control2.Y2));
            var tangentLength = Math.Sqrt(tangentX * tangentX + tangentY * tangentY);
            if (tangentLength < 1e-8) continue;
            var normalX = -tangentY / tangentLength;
            var normalY = tangentX / tangentLength;
            widthSamples.Add(centerline);
            var measuredWidth = MeasurePolygonWidthAcrossNormal(selectedCorridor.Polygon,
                centerline.X / 2, centerline.Y / 2, normalX, normalY);
            Check(measuredWidth >= DocumentLimits.MinimumPassageWidthCm - 1e-7,
                $"independent full-curve cross-section retains at least 200 cm at span {Array.IndexOf(selected.Segments.ToArray(), segment)} t={parameter.ToString(CultureInfo.InvariantCulture)} (width={measuredWidth:F4} cm)");
        }
        Check(widthSamples.Count >= selected.Segments.Count * 10,
            "independent minimum-width verification samples every spline span away from its endpoints");

        var inserted = EditorCommandPreview.Apply(selected.Document,
            new InsertSplineAnchorCommand(selected.Connection.Id, 0));
        Check(inserted.Success && inserted.Value != null
            && inserted.Value.Corridors.Single(item => item.ConnectionId == selected.Connection.Id).Route.SplineSegments.Count
                == selected.Segments.Count + 1,
            "midpoint insertion adds an anchor through the ordinary physical validator: "
                + string.Join("; ", inserted.Diagnostics.Select(item => item.Message)));
        if (inserted.Success && inserted.Value != null)
        {
            var insertedRoute = inserted.Value.Corridors.Single(item => item.ConnectionId == selected.Connection.Id).Route.SplineSegments;
            var incomingX = (long)insertedRoute[0].End.X2 - insertedRoute[0].Control2.X2;
            var incomingY = (long)insertedRoute[0].End.Y2 - insertedRoute[0].Control2.Y2;
            var outgoingX = (long)insertedRoute[1].Control1.X2 - insertedRoute[1].Start.X2;
            var outgoingY = (long)insertedRoute[1].Control1.Y2 - insertedRoute[1].Start.Y2;
            Check(incomingX * outgoingY - incomingY * outgoingX == 0
                && incomingX * outgoingX + incomingY * outgoingY > 0,
                "inserted cubic subdivision keeps exact forward tangent continuity");
            Check(insertedRoute[2].Equals(selected.Segments[1]),
                "insertion preserves every span after the selected span exactly");

            var movedAnchor = EditorCommandPreview.Apply(inserted.Value,
                new MoveSplineAnchorCommand(selected.Connection.Id, 1, 20, 0));
            Check(movedAnchor.Success && movedAnchor.Value != null
                && movedAnchor.Value.Corridors.Single(item => item.ConnectionId == selected.Connection.Id)
                    .Route.SplineSegments.Count == insertedRoute.Count,
                "interior anchor movement commits only a physically valid constrained candidate");

            var removed = EditorCommandPreview.Apply(inserted.Value,
                new DeleteSplineAnchorCommand(selected.Connection.Id, 1));
            Check(removed.Success && removed.Value != null
                && removed.Value.Corridors.Single(item => item.ConnectionId == selected.Connection.Id).Route.SplineSegments.Count
                    == selected.Segments.Count,
                "a newly inserted anchor can be removed by a bounded local refit: "
                    + string.Join("; ", removed.Diagnostics.Select(item => item.Message)));
            if (removed.Success && removed.Value != null)
                Check(removed.Value.Corridors.Single(item => item.ConnectionId == selected.Connection.Id)
                        .Route.SplineSegments[^1].Equals(selected.Segments[^1]),
                    "deletion preserves unrelated downstream spans exactly");

            var anchorSession = new EditorSession(Codec);
            Check(anchorSession.Replace(0, selected.Document, asSaved: true).Success,
                "anchor operation undo fixture opens");
            var beforeAnchorEdit = Codec.WriteCanonical(anchorSession.Snapshot.Document!);
            var insertedCommit = anchorSession.Apply(anchorSession.Snapshot.Revision,
                new InsertSplineAnchorCommand(selected.Connection.Id, 0));
            Check(insertedCommit.Success && anchorSession.Snapshot.Revision == 2,
                "one direct insertion creates one editor revision");
            var afterAnchorEdit = Codec.WriteCanonical(anchorSession.Snapshot.Document!);
            Check(anchorSession.Undo(anchorSession.Snapshot.Revision).Success
                && Codec.WriteCanonical(anchorSession.Snapshot.Document!).SequenceEqual(beforeAnchorEdit),
                "inserted spline anchor undo restores exact canonical bytes");
            Check(anchorSession.Redo(anchorSession.Snapshot.Revision).Success
                && Codec.WriteCanonical(anchorSession.Snapshot.Document!).SequenceEqual(afterAnchorEdit),
                "inserted spline anchor redo restores exact canonical bytes");
        }

        var nonMidpointSource = new CubicBezierSegment(new PointHalfCm(0, 0),
            new PointHalfCm(512, 0), new PointHalfCm(1_024, 512), new PointHalfCm(1_536, 512));
        foreach (var (numerator, denominator) in new[]
                 {
                     (3, 8), (5, 8), (1, 4), (3, 4), (1, 8), (7, 8)
                 })
        {
            var split = SplitCubicAtParameterForTest(nonMidpointSource, numerator, denominator);
            var deletionSucceeded = SplineRouteGeometry.TryDeleteAnchor(split, 1,
                out var refitted, out var deletionError);
            Check(deletionSucceeded && refitted.Count == 1,
                $"Remove Point reverses the supported {numerator}/{denominator} split: {deletionError}");
            if (deletionSucceeded && refitted.Count == 1)
                Check(refitted[0].Start.Equals(nonMidpointSource.Start)
                    && refitted[0].Control1.Equals(nonMidpointSource.Control1)
                    && refitted[0].Control2.Equals(nonMidpointSource.Control2)
                    && refitted[0].End.Equals(nonMidpointSource.End),
                    $"removing a {numerator}/{denominator} fallback restores the exact source cubic");
        }

        if (selected.Segments.Count > 1)
        {
            var afterSelectedAnchor = EditorCommandPreview.Apply(selected.Document,
                new InsertSplineAnchorCommand(selected.Connection.Id, 1));
            Check(afterSelectedAnchor.Success && afterSelectedAnchor.Value != null,
                "inserting after an explicitly selected intermediate anchor validates the next span: "
                    + string.Join("; ", afterSelectedAnchor.Diagnostics));
            if (afterSelectedAnchor.Success && afterSelectedAnchor.Value != null)
            {
                var originalSegments = selected.Segments;
                var splitSegments = afterSelectedAnchor.Value.Corridors
                    .Single(item => item.ConnectionId == selected.Connection.Id).Route.SplineSegments;
                Check(splitSegments[0].Equals(originalSegments[0])
                    && splitSegments.Skip(3).SequenceEqual(originalSegments.Skip(2)),
                    "anchor-based insertion preserves all unrelated spans exactly");
                var originalSamples = Enumerable.Range(0, 1_025)
                    .Select(sample => EvaluateCubic(originalSegments[1], sample / 1_024d)).ToArray();
                var splitSamples = new List<(double X, double Y)>();
                for (var sample = 0; sample <= 1_024; sample++)
                {
                    var parameter = sample / 1_024d;
                    splitSamples.Add(EvaluateCubic(splitSegments[1], parameter));
                    splitSamples.Add(EvaluateCubic(splitSegments[2], parameter));
                }
                static double MaxNearestDistance(IEnumerable<(double X, double Y)> source,
                    IReadOnlyList<(double X, double Y)> target)
                {
                    var maximumSquared = 0d;
                    foreach (var point in source)
                    {
                        var nearestSquared = double.PositiveInfinity;
                        foreach (var candidate in target)
                        {
                            var dx = point.X - candidate.X;
                            var dy = point.Y - candidate.Y;
                            nearestSquared = Math.Min(nearestSquared, dx * dx + dy * dy);
                        }
                        maximumSquared = Math.Max(maximumSquared, nearestSquared);
                    }
                    return Math.Sqrt(maximumSquared);
                }
                var maximumDeviationHalfUnits = Math.Max(MaxNearestDistance(originalSamples, splitSamples),
                    MaxNearestDistance(splitSamples, originalSamples));
                Check(maximumDeviationHalfUnits <= 10.001,
                    $"anchor insertion preserves the selected curve within the 5 cm bound (max={maximumDeviationHalfUnits / 2:F3} cm)");
            }
        }

        var endpointDelete = EditorCommandPreview.Apply(selected.Document,
            new DeleteSplineAnchorCommand(selected.Connection.Id, 0));
        Check(!endpointDelete.Success && endpointDelete.Diagnostics.Any(item => item.Code == "route.spline-anchor-delete"),
            "the Core contract refuses to delete the fixed source portal anchor");
        var finalEndpointDelete = EditorCommandPreview.Apply(selected.Document,
            new DeleteSplineAnchorCommand(selected.Connection.Id, selected.Segments.Count));
        Check(!finalEndpointDelete.Success && finalEndpointDelete.Diagnostics.Any(item => item.Code == "route.spline-anchor-delete"),
            "the Core contract refuses to delete the fixed target portal anchor");
        var firstMaterialized = SplineRouteGeometry.TryMaterialize(source, selected.Connection, selected.Segments,
            out var firstFootprint, out var firstError);
        var secondMaterialized = SplineRouteGeometry.TryMaterialize(source, selected.Connection, selected.Segments,
            out var secondFootprint, out var secondError);
        Check(firstMaterialized && secondMaterialized
            && firstFootprint.Vertices.SequenceEqual(secondFootprint.Vertices)
            && firstFootprint.Vertices.SequenceEqual(selectedCorridor.Polygon.Vertices),
            "fixed-point spline materialization is deterministic and matches the committed footprint ("
                + firstError + "; " + secondError + ")");
        Check(!CorridorRouteGeometry.TryGetCenterLine(selected.Document, selected.Connection, out _),
            "orthogonal centerline helpers do not interpret spline controls as bends");

        var routeStart = selected.Segments[0].Start;
        var routeEnd = selected.Segments[selected.Segments.Count - 1].End;
        var axisX = Math.Sign(routeEnd.X2 - routeStart.X2);
        var axisY = Math.Sign(routeEnd.Y2 - routeStart.Y2);
        var routeDistance = Math.Abs((long)routeEnd.X2 - routeStart.X2) + Math.Abs((long)routeEnd.Y2 - routeStart.Y2);
        var routeKnotTangent = (int)Math.Max(100, routeDistance / 4);
        var routeMidpoint = new PointHalfCm((routeStart.X2 + routeEnd.X2) / 2, (routeStart.Y2 + routeEnd.Y2) / 2);
        var tightKnot = axisX != 0
            ? new PointHalfCm(routeMidpoint.X2, routeMidpoint.Y2 + 6_000)
            : new PointHalfCm(routeMidpoint.X2 + 6_000, routeMidpoint.Y2);
        var tightSegments = new[]
        {
            new CubicBezierSegment(routeStart,
                new PointHalfCm(routeStart.X2 + axisX * 400, routeStart.Y2 + axisY * 400),
                new PointHalfCm(tightKnot.X2 - axisX * routeKnotTangent, tightKnot.Y2 - axisY * routeKnotTangent), tightKnot),
            new CubicBezierSegment(tightKnot,
                new PointHalfCm(tightKnot.X2 + axisX * routeKnotTangent, tightKnot.Y2 + axisY * routeKnotTangent),
                new PointHalfCm(routeEnd.X2 - axisX * 400, routeEnd.Y2 - axisY * 400), routeEnd)
        };
        Check(!SplineRouteGeometry.TryMaterialize(source, selected.Connection, tightSegments, out _, out var tightError)
            && tightError.Contains("curvature", StringComparison.OrdinalIgnoreCase),
            "too-tight spline curvature is rejected before offset geometry folds");

        var reverseKnot = routeMidpoint;
        var detectedSelfIntersection = false;
        foreach (var tangent in new[]
        {
            (-800, 0), (-800, 300), (-600, 600), (-400, 600), (-200, 600), (0, 600),
            (200, 600), (400, 600), (600, 300), (-800, -600), (-400, -600), (0, -600)
        })
        {
            var tangentX = axisX * tangent.Item1 - axisY * tangent.Item2;
            var tangentY = axisY * tangent.Item1 + axisX * tangent.Item2;
            var crossingSegments = new[]
            {
                new CubicBezierSegment(routeStart,
                    new PointHalfCm(routeStart.X2 + axisX * 400, routeStart.Y2 + axisY * 400),
                    new PointHalfCm(reverseKnot.X2 - tangentX, reverseKnot.Y2 - tangentY), reverseKnot),
                new CubicBezierSegment(reverseKnot,
                    new PointHalfCm(reverseKnot.X2 + tangentX, reverseKnot.Y2 + tangentY),
                    new PointHalfCm(routeEnd.X2 - axisX * 400, routeEnd.Y2 - axisY * 400), routeEnd)
            };
            if (!SplineRouteGeometry.TryMaterialize(source, selected.Connection, crossingSegments, out _, out var crossingError)
                && crossingError.Contains("centerline", StringComparison.OrdinalIgnoreCase))
            {
                detectedSelfIntersection = true;
                break;
            }
        }
        Check(detectedSelfIntersection, "self-crossing spline centerlines are rejected with a geometry diagnostic");

        var bytes = Codec.WriteCanonical(selected.Document);
        var reopened = Codec.ReadAndValidate(bytes);
        Check(reopened.Success && reopened.Value != null && Codec.WriteCanonical(reopened.Value).SequenceEqual(bytes)
            && reopened.Value.Corridors.Single(item => item.ConnectionId == selected.Connection.Id).Route.SplineSegments.Count == selected.Segments.Count,
            "schema-v4 spline project saves and reopens exactly");

        var session = new EditorSession(Codec);
        Check(session.Replace(0, source, asSaved: true).Success, "spline edit session opens the unchanged schema-v2 source");
        var commit = session.Apply(session.Snapshot.Revision,
            new SetSplineCorridorRouteCommand(selected.Connection.Id, selected.Segments));
        Check(commit.Success && session.Snapshot.Document?.SchemaVersion == 4, "validated spline command commits atomically");
        var committedBytes = Codec.WriteCanonical(session.Snapshot.Document!);
        Check(session.Undo(session.Snapshot.Revision).Success
            && Codec.WriteCanonical(session.Snapshot.Document!).SequenceEqual(sourceBytes), "spline route undo restores exact source bytes");
        Check(session.Redo(session.Snapshot.Revision).Success
            && Codec.WriteCanonical(session.Snapshot.Document!).SequenceEqual(committedBytes), "spline route redo restores exact authored controls");

        var sourceNormalRoom = source.Rooms.Single(room => room.Id == selected.Connection.FromRoomId);
        Check(TestOutwardNormal(sourceNormalRoom, fromDoorSelected, out var sourceNormalX, out var sourceNormalY),
            "spline source portal has a supported endpoint normal for control editing");
        var endpointDeltaX2 = checked((int)Math.Sign(sourceNormalX) * 100);
        var endpointDeltaY2 = checked((int)Math.Sign(sourceNormalY) * 100);
        var endpointMove = new MoveSplineControlPointCommand(selected.Connection.Id, 0, 1,
            endpointDeltaX2, endpointDeltaY2);
        var endpointPreview = EditorCommandPreview.Apply(session.Snapshot.Document!, endpointMove);
        Check(endpointPreview.Success && endpointPreview.Value != null,
            "valid endpoint tangent-handle movement rematerializes a physical corridor");
        if (endpointPreview.Success && endpointPreview.Value != null)
        {
            var movedRoute = endpointPreview.Value.Corridors.Single(item => item.ConnectionId == selected.Connection.Id).Route;
            Check(movedRoute.SplineSegments[0].Control1 != selected.Segments[0].Control1,
                "endpoint tangent handle follows its fixed outward portal normal");
            Check(movedRoute.SplineSegments[0].Start == selected.Segments[0].Start
                && movedRoute.SplineSegments[^1].End == selected.Segments[^1].End,
                "spline control editing keeps both portal-center endpoints fixed");
            var commitControl = session.Apply(session.Snapshot.Revision, endpointMove);
            Check(commitControl.Success && session.Snapshot.CanUndo, "spline control edit commits as one undoable command");
            var movedBytes = Codec.WriteCanonical(session.Snapshot.Document!);
            Check(session.Undo(session.Snapshot.Revision).Success
                && Codec.WriteCanonical(session.Snapshot.Document!).SequenceEqual(committedBytes),
                "spline control undo restores exact canonical bytes");
            Check(session.Redo(session.Snapshot.Revision).Success
                && Codec.WriteCanonical(session.Snapshot.Document!).SequenceEqual(movedBytes),
                "spline control redo restores exact canonical bytes");

            var movedCurrent = session.Snapshot.Document!;
            var pairedCandidate = new[] { (0, 20), (0, -20), (20, 0), (-20, 0) }
                .Select(delta => EditorCommandPreview.Apply(movedCurrent,
                    new MoveSplineControlPointCommand(selected.Connection.Id, 0, 2, delta.Item1, delta.Item2)))
                .FirstOrDefault(result => result.Success && result.Value != null);
            Check(pairedCandidate?.Value != null,
                "an interior spline join exposes a physically valid paired-tangent adjustment");
            if (pairedCandidate?.Value != null)
            {
                var pairedSpans = pairedCandidate.Value.Corridors.Single(item => item.ConnectionId == selected.Connection.Id).Route.SplineSegments;
                var knot = pairedSpans[0].End;
                var incomingX = (long)knot.X2 - pairedSpans[0].Control2.X2;
                var incomingY = (long)knot.Y2 - pairedSpans[0].Control2.Y2;
                var outgoingX = (long)pairedSpans[1].Control1.X2 - knot.X2;
                var outgoingY = (long)pairedSpans[1].Control1.Y2 - knot.Y2;
                Check(incomingX * outgoingY - incomingY * outgoingX == 0
                    && incomingX * outgoingX + incomingY * outgoingY > 0,
                    "editing either shared-knot handle preserves forward G1 continuity");

                var originalJoin = movedCurrent.Corridors.Single(item => item.ConnectionId == selected.Connection.Id).Route.SplineSegments;
                var horizontalTangent = originalJoin[0].Control2.Y2 == knot.Y2;
                var brokenDeltas = horizontalTangent
                    ? new[] { (0, 20), (0, -20) }
                    : new[] { (20, 0), (-20, 0) };
                var brokenCandidate = brokenDeltas.Select(delta => EditorCommandPreview.Apply(movedCurrent,
                        new MoveSplineControlPointCommand(selected.Connection.Id, 0, 2,
                            delta.Item1, delta.Item2, breakTangent: true)))
                    .FirstOrDefault(result => result.Success && result.Value != null);
                Check(brokenCandidate?.Value != null,
                    "a Shift-style broken-tangent edit remains physically valid for a nearby handle move");
                if (brokenCandidate?.Value != null)
                {
                    var brokenSpans = brokenCandidate.Value.Corridors.Single(item => item.ConnectionId == selected.Connection.Id)
                        .Route.SplineSegments;
                    Check(brokenSpans[0].Control2 != originalJoin[0].Control2
                        && brokenSpans[1].Control1 == originalJoin[1].Control1,
                        "breaking a join tangent moves only the selected handle and preserves the paired handle");
                    var brokenIncomingX = (long)knot.X2 - brokenSpans[0].Control2.X2;
                    var brokenIncomingY = (long)knot.Y2 - brokenSpans[0].Control2.Y2;
                    var brokenOutgoingX = (long)brokenSpans[1].Control1.X2 - knot.X2;
                    var brokenOutgoingY = (long)brokenSpans[1].Control1.Y2 - knot.Y2;
                    Check(brokenIncomingX * brokenOutgoingY - brokenIncomingY * brokenOutgoingX != 0,
                        "the optional broken-tangent gesture records a genuine corner in schema-4 controls");
                }
            }
        }

        var beforeInvalidControl = Codec.WriteCanonical(session.Snapshot.Document!);
        var invalidControlRevision = session.Snapshot.Revision;
        var invalidControl = session.Apply(invalidControlRevision,
            new MoveSplineControlPointCommand(selected.Connection.Id, 0, 1, int.MaxValue, int.MaxValue));
        Check(!invalidControl.Success && session.Snapshot.Revision == invalidControlRevision
            && Codec.WriteCanonical(session.Snapshot.Document!).SequenceEqual(beforeInvalidControl),
            "out-of-range spline control edits reject atomically without changing the session");

        var invalidSegments = selected.Segments.ToArray();
        var firstSegment = invalidSegments[0];
        invalidSegments[0] = new CubicBezierSegment(new PointHalfCm(firstSegment.Start.X2 + 1, firstSegment.Start.Y2),
            firstSegment.Control1, firstSegment.Control2, firstSegment.End);
        var revision = session.Snapshot.Revision;
        var invalidEdit = session.Apply(revision, new SetSplineCorridorRouteCommand(selected.Connection.Id, invalidSegments));
        Check(!invalidEdit.Success && session.Snapshot.Revision == revision,
            "invalid spline endpoint edit is rejected without changing the session revision");
        var orthogonalReplacement = EditorCommandPreview.Apply(session.Snapshot.Document!,
            new SetCorridorRouteCommand(selected.Connection.Id, Array.Empty<PointCm>()));
        Check(!orthogonalReplacement.Success && orthogonalReplacement.Diagnostics.Any(item => item.Code == "route.spline-command-required"),
            "legacy orthogonal edit cannot replace an authored spline implicitly");
        var json = JsonNode.Parse(Encoding.UTF8.GetString(bytes))!.AsObject();
        var splineRoute = json["corridors"]!.AsArray().Select(item => item!.AsObject())
            .Single(item => item["connectionId"]!.GetValue<string>() == selected.Connection.Id)["route"]!.AsObject();
        var jsonStart = splineRoute["segments"]!.AsArray()[0]!["start"]!.AsObject();
        jsonStart["x2"] = jsonStart["x2"]!.GetValue<int>() + 1;
        var invalidProject = Codec.ReadAndValidate(Encoding.UTF8.GetBytes(json.ToJsonString()));
        Check(!invalidProject.Success && invalidProject.Diagnostics.Count > 0,
            "malformed spline project data returns validation diagnostics");

        var collisionKnot = selected.Segments[0].End;
        var obstacleCenterX = (collisionKnot.X2 + 1) / 2;
        var obstacleCenterY = (collisionKnot.Y2 + 1) / 2;
        var obstacle = new RoomModel("spline-obstacle", source.Floors[0].Id,
            Rect(obstacleCenterX - 150, obstacleCenterY - 150, obstacleCenterX + 150, obstacleCenterY + 150),
            RoomRole.Room, null, "studio.room/manual", new RoomContent("Spline obstacle", Array.Empty<string>()), null);
        var obstructed = source.WithEditingState(source.Rooms.Append(obstacle), source.EntryRoomId, source.ExitRoomId,
            source.Connections, source.Corridors, source.Doors, source.SchemaVersion, source.GeometryProfile, source.DocumentState);
        var collision = EditorCommandPreview.Apply(obstructed,
            new SetSplineCorridorRouteCommand(selected.Connection.Id, selected.Segments));
        Check(!collision.Success && collision.Diagnostics.Any(item => item.Code == "geometry.false-contact"),
            "whole-document validation rejects a spline footprint colliding with a room");

        ValidateSplinePortalEditing(pack);
    }

    private static void ValidateSplinePortalEditing(LoadedCorePack pack)
    {
        var source = CreateParallelPortalEditingDocument(pack);
        var sourceErrors = DungeonValidator.Validate(source);
        Check(sourceErrors.Count == 0,
            "parallel portal-edit fixture begins with two physically valid independent passages: "
            + string.Join("; ", sourceErrors));
        var fromRoomId = source.Rooms[0].Id;
        var toRoomId = source.Rooms[1].Id;
        var splineConnection = source.Connections.Single(item => item.Id == "spline-parallel-a");
        var splineCorridor = source.Corridors.Single(item => item.ConnectionId == splineConnection.Id);
        var initialSegments = new[]
        {
            new CubicBezierSegment(new PointHalfCm(2_000, 4_000), new PointHalfCm(5_000, 4_000),
                new PointHalfCm(7_000, 4_000), new PointHalfCm(10_000, 4_000)),
            new CubicBezierSegment(new PointHalfCm(10_000, 4_000), new PointHalfCm(13_000, 4_000),
                new PointHalfCm(15_000, 4_000), new PointHalfCm(18_000, 4_000))
        };
        var splineResult = EditorCommandPreview.Apply(source,
            new SetSplineCorridorRouteCommand(splineConnection.Id, initialSegments));
        var materialized = SplineRouteGeometry.TryMaterialize(source, splineConnection, initialSegments,
            out var materializedPolygon, out var materializeError);
        var siblingPolygon = source.Corridors.Single(item => item.ConnectionId == "spline-parallel-b").Polygon;
        Check(splineResult.Success && splineResult.Value != null,
            "two-span route fits the isolated physical passage and paired endpoint portals: "
            + string.Join("; ", splineResult.Diagnostics)
            + $"; materialize={materialized} ({materializeError}), spline={GeometryText(materializedPolygon)}, sibling={GeometryText(siblingPolygon)}");
        if (!splineResult.Success || splineResult.Value == null) return;
        var splineDocument = splineResult.Value;
        var sCurveSegments = new[]
        {
            new CubicBezierSegment(new PointHalfCm(2_000, 4_000), new PointHalfCm(3_300, 4_000),
                new PointHalfCm(4_700, 6_000), new PointHalfCm(6_000, 6_000)),
            new CubicBezierSegment(new PointHalfCm(6_000, 6_000), new PointHalfCm(8_000, 6_000),
                new PointHalfCm(10_000, 2_000), new PointHalfCm(12_000, 2_000)),
            new CubicBezierSegment(new PointHalfCm(12_000, 2_000), new PointHalfCm(14_000, 2_000),
                new PointHalfCm(16_700, 4_000), new PointHalfCm(18_000, 4_000))
        };
        var sCurveResult = EditorCommandPreview.Apply(source,
            new SetSplineCorridorRouteCommand(splineConnection.Id, sCurveSegments));
        Check(sCurveResult.Success && sCurveResult.Value != null,
            "a three-span S-shaped route materializes as a physically validated passage: "
            + string.Join("; ", sCurveResult.Diagnostics));
        if (sCurveResult.Success && sCurveResult.Value != null)
        {
            var sCurveRoute = sCurveResult.Value.Corridors.Single(item => item.ConnectionId == splineConnection.Id).Route;
            Check(sCurveRoute.SplineSegments.Count == 3
                && sCurveRoute.SplineSegments[0].End.Y2 > 4_000
                && sCurveRoute.SplineSegments[1].End.Y2 < 4_000,
                "the S-shaped route retains connected anchors on opposite sides of its endpoint baseline");
            Check(DungeonValidator.Validate(sCurveResult.Value).Count == 0,
                "the multi-bend S-shaped footprint passes whole-document physical validation");

            var sCurveRemoval = EditorCommandPreview.Apply(sCurveResult.Value,
                new DeleteSplineAnchorCommand(splineConnection.Id, 1));
            Check(sCurveRemoval.Success && sCurveRemoval.Value != null
                && sCurveRemoval.Value.Corridors.Single(item => item.ConnectionId == splineConnection.Id)
                    .Route.SplineSegments.Count == sCurveSegments.Length - 1,
                "a strongly curved S-curve permits intermediate-anchor removal without a 5 cm shape gate");
            Check(DungeonValidator.Validate(sCurveRemoval.Value!).Count == 0,
                "a refit that passes physical validation remains accepted by the strict editing path");
        }
        var originalBytes = Codec.WriteCanonical(splineDocument);
        var originalRoute = splineDocument.Corridors.Single(item => item.ConnectionId == splineConnection.Id).Route;
        var parallelBefore = splineDocument.Corridors.Single(item => item.ConnectionId == "spline-parallel-b");
        var sourceDoor = splineDocument.Doors.Single(item => item.CorridorId == splineCorridor.Id && item.RoomId == fromRoomId);
        var sourceSession = new EditorSession(Codec);
        Check(sourceSession.Replace(0, splineDocument, asSaved: true).Success,
            "parallel spline fixture opens in an editor session");
        var sourceRelocation = sourceSession.Apply(sourceSession.Snapshot.Revision,
            new RelocatePortalCommand(splineConnection.Id, sourceDoor.Id, new PointCm(500, 0)));
        Check(sourceRelocation.Success, "source spline portal adapts to another valid room wall when the curve remains valid");
        if (sourceRelocation.Success && sourceRelocation.Value?.Document is { } sourceMoved)
        {
            var movedRoute = sourceMoved.Corridors.Single(item => item.ConnectionId == splineConnection.Id).Route;
            Check(movedRoute.SplineSegments[0].Start != originalRoute.SplineSegments[0].Start
                && movedRoute.SplineSegments[0].Control1 != originalRoute.SplineSegments[0].Control1,
                "source relocation changes only the endpoint and adjacent tangent handle");
            Check(movedRoute.SplineSegments[0].Control2 == originalRoute.SplineSegments[0].Control2
                && movedRoute.SplineSegments[0].End == originalRoute.SplineSegments[0].End
                && movedRoute.SplineSegments.Skip(1).SequenceEqual(originalRoute.SplineSegments.Skip(1)),
                "source relocation preserves every other authored control point exactly");
            Check(sourceMoved.Corridors.Single(item => item.ConnectionId == "spline-parallel-b").Polygon.Vertices
                .SequenceEqual(parallelBefore.Polygon.Vertices),
                "editing one parallel connection leaves its sibling physical passage unchanged");
            Check(DungeonValidator.Validate(sourceMoved).Count == 0,
                "source portal adaptation preserves whole-document physical validity");
            var movedBytes = Codec.WriteCanonical(sourceMoved);
            Check(sourceSession.Undo(sourceSession.Snapshot.Revision).Success
                && Codec.WriteCanonical(sourceSession.Snapshot.Document!).SequenceEqual(originalBytes),
                "source portal relocation undo restores the exact parallel project");
            Check(sourceSession.Redo(sourceSession.Snapshot.Revision).Success
                && Codec.WriteCanonical(sourceSession.Snapshot.Document!).SequenceEqual(movedBytes),
                "source portal relocation redo restores the adapted curve");
        }

        var targetDoor = splineDocument.Doors.Single(item => item.CorridorId == splineCorridor.Id && item.RoomId == toRoomId);
        var targetMoved = EditorCommandPreview.Apply(splineDocument,
            new RelocatePortalCommand(splineConnection.Id, targetDoor.Id, new PointCm(9_500, 0)));
        Check(targetMoved.Success && targetMoved.Value != null,
            "target spline portal adapts independently to another valid room wall");
        if (targetMoved.Success && targetMoved.Value != null)
        {
            var movedRoute = targetMoved.Value.Corridors.Single(item => item.ConnectionId == splineConnection.Id).Route;
            Check(movedRoute.SplineSegments[1].End != originalRoute.SplineSegments[1].End
                && movedRoute.SplineSegments[1].Control2 != originalRoute.SplineSegments[1].Control2,
                "target relocation changes only the target endpoint and adjacent tangent handle");
            Check(movedRoute.SplineSegments.Take(1).SequenceEqual(originalRoute.SplineSegments.Take(1))
                && movedRoute.SplineSegments[1].Control1 == originalRoute.SplineSegments[1].Control1,
                "target relocation preserves all nonendpoint authored controls exactly");
            Check(DungeonValidator.Validate(targetMoved.Value).Count == 0,
                "target portal adaptation preserves whole-document physical validity");
        }

        var repairedRelocation = EditorCommandPreview.Apply(splineDocument,
            new RelocatePortalCommand(splineConnection.Id, sourceDoor.Id, new PointCm(500, 6_000)));
        Check(repairedRelocation.Success && repairedRelocation.Value != null,
            "when local portal adaptation intersects the parallel passage, bounded obstacle-aware spline repair finds a valid alternative: "
            + string.Join("; ", repairedRelocation.Diagnostics));
        if (repairedRelocation.Success && repairedRelocation.Value != null)
        {
            var repaired = repairedRelocation.Value;
            var repairedDoor = repaired.Doors.Single(item => item.Id == sourceDoor.Id);
            var repairedRoute = repaired.Corridors.Single(item => item.ConnectionId == splineConnection.Id).Route;
            Check((repairedDoor.A.X + repairedDoor.B.X) / 2 == 500
                && (repairedDoor.A.Y + repairedDoor.B.Y) / 2 == 6_000,
                "accepted portal repair preserves the exact requested source portal position");
            Check(repairedRoute.Mode == CorridorRouteMode.Spline
                && repairedRoute.SplineSegments.Count <= SplineRouteGeometry.MaximumSpans
                && !repairedRoute.SplineSegments.SequenceEqual(originalRoute.SplineSegments),
                "obstacle-aware repair produces a bounded replacement spline while preserving passage identity");
            Check(DungeonValidator.Validate(repaired).Count == 0
                && repaired.Corridors.Single(item => item.ConnectionId == "spline-parallel-b").Polygon.Vertices
                    .SequenceEqual(parallelBefore.Polygon.Vertices),
                "bounded repair is fully validated and leaves the parallel passage unchanged");
        }

        var beforeInvalidRelocation = Codec.WriteCanonical(splineDocument);
        var invalidSession = new EditorSession(Codec);
        Check(invalidSession.Replace(0, splineDocument, asSaved: true).Success,
            "invalid relocation test opens the original spline project");
        var invalidRevision = invalidSession.Snapshot.Revision;
        var siblingSourceDoor = splineDocument.Doors.Single(item =>
            item.CorridorId == splineDocument.Corridors.Single(corridor => corridor.ConnectionId == "spline-parallel-b").Id
            && item.RoomId == fromRoomId);
        var invalidRelocation = invalidSession.Apply(invalidRevision,
            new RelocatePortalCommand(splineConnection.Id, sourceDoor.Id,
                new PointCm((siblingSourceDoor.A.X + siblingSourceDoor.B.X) / 2,
                    (siblingSourceDoor.A.Y + siblingSourceDoor.B.Y) / 2)));
        Check(!invalidRelocation.Success && invalidSession.Snapshot.Revision == invalidRevision
            && Codec.WriteCanonical(invalidSession.Snapshot.Document!).SequenceEqual(beforeInvalidRelocation),
            "a colliding spline portal relocation rejects atomically without changing any project bytes");
    }

    private static DungeonDocument CreateParallelPortalEditingDocument(LoadedCorePack pack)
    {
        var generated = Projects.Generate(42, pack);
        if (!generated.Success || generated.Value == null)
            throw new InvalidOperationException("Could not prepare the parallel portal-edit source document.");
        var basis = generated.Value;
        var roomA = basis.Rooms[0];
        var roomB = basis.Rooms[1];
        var rooms = new[]
        {
            new RoomModel(roomA.Id, basis.Floors[0].Id, Rect(0, 0, 1_000, 6_000), RoomRole.Entrance,
                null, roomA.RoomDefinitionId, roomA.ContentSnapshot, roomA.LabelOverride),
            new RoomModel(roomB.Id, basis.Floors[0].Id, Rect(9_000, 0, 10_000, 6_000), RoomRole.Exit,
                null, roomB.RoomDefinitionId, roomB.ContentSnapshot, roomB.LabelOverride)
        };
        var lower = new ConnectionModel("spline-parallel-a", roomA.Id, roomB.Id);
        var upper = new ConnectionModel("spline-parallel-b", roomA.Id, roomB.Id);
        var corridors = new[]
        {
            new CorridorModel("spline-parallel-a-corridor", lower.Id, basis.Floors[0].Id,
                Rect(1_000, 1_900, 9_000, 2_100), CorridorRoute.Fixed()),
            new CorridorModel("spline-parallel-b-corridor", upper.Id, basis.Floors[0].Id,
                Rect(1_000, 3_900, 9_000, 4_100), CorridorRoute.Fixed())
        };
        var doorDefinition = basis.Doors[0].DoorDefinitionId;
        var doors = new[]
        {
            new DoorModel("spline-parallel-a-from", roomA.Id, corridors[0].Id, basis.Floors[0].Id,
                new PointCm(1_000, 1_900), new PointCm(1_000, 2_100), doorDefinition),
            new DoorModel("spline-parallel-a-to", roomB.Id, corridors[0].Id, basis.Floors[0].Id,
                new PointCm(9_000, 1_900), new PointCm(9_000, 2_100), doorDefinition),
            new DoorModel("spline-parallel-b-from", roomA.Id, corridors[1].Id, basis.Floors[0].Id,
                new PointCm(1_000, 3_900), new PointCm(1_000, 4_100), doorDefinition),
            new DoorModel("spline-parallel-b-to", roomB.Id, corridors[1].Id, basis.Floors[0].Id,
                new PointCm(9_000, 3_900), new PointCm(9_000, 4_100), doorDefinition)
        };
        return basis.WithEditingState(rooms, roomA.Id, roomB.Id, new[] { lower, upper }, corridors, doors,
            3, "simple-polygon-single-floor/v1", DungeonDocumentState.Validated);
    }

    private static bool TestOutwardNormal(RoomModel room, DoorModel door, out long normalX, out long normalY)
    {
        for (var index = 0; index < room.Polygon.Vertices.Count; index++)
        {
            var a = room.Polygon.Vertices[index];
            var b = room.Polygon.Vertices[(index + 1) % room.Polygon.Vertices.Count];
            if (PolygonGeometry.Cross(a, b, door.A) != 0 || PolygonGeometry.Cross(a, b, door.B) != 0
                || !PolygonGeometry.OnSegment(a, b, door.A) || !PolygonGeometry.OnSegment(a, b, door.B)) continue;
            normalX = (long)b.Y - a.Y;
            normalY = (long)a.X - b.X;
            return true;
        }
        normalX = 0;
        normalY = 0;
        return false;
    }

    private static string GeometryText(PolygonCm polygon) => string.Join(";", polygon.Vertices.Select(p => p.X + ":" + p.Y));

    private static void WriteGoldens(LoadedCorePack pack)
    {
        DirectoryInfo? projectDirectory = new DirectoryInfo(AppContext.BaseDirectory);
        while (projectDirectory != null && !File.Exists(Path.Combine(projectDirectory.FullName, "Dungeon.Tests.csproj")))
            projectDirectory = projectDirectory.Parent;
        if (projectDirectory == null) throw new DirectoryNotFoundException("Could not locate Dungeon.Tests.csproj from the test output directory.");
        var target = Path.Combine(projectDirectory.FullName, "Golden");
        Directory.CreateDirectory(target);
        foreach (var seed in new long[] { 42, -42, 0, long.MinValue, long.MaxValue })
            File.WriteAllBytes(Path.Combine(target, seed.ToString(CultureInfo.InvariantCulture) + ".dungeon.json"), Codec.WriteCanonical(Generate(seed, pack)));
        Console.WriteLine("Wrote goldens under " + target);
    }

    private static void WriteNetworkGoldens(LoadedCorePack pack)
    {
        DirectoryInfo? projectDirectory = new DirectoryInfo(AppContext.BaseDirectory);
        while (projectDirectory != null && !File.Exists(Path.Combine(projectDirectory.FullName, "Dungeon.Tests.csproj")))
            projectDirectory = projectDirectory.Parent;
        if (projectDirectory == null) throw new DirectoryNotFoundException("Could not locate Dungeon.Tests.csproj from the test output directory.");
        var target = Path.Combine(projectDirectory.FullName, "Golden", "Network");
        Directory.CreateDirectory(target);
        foreach (var profile in new[] { DungeonGenerationProfile.Branching, DungeonGenerationProfile.Looped })
        {
            var generated = Projects.Generate(42, pack, profile);
            Check(generated.Success && generated.Value != null, "generate network golden " + profile);
            var name = profile == DungeonGenerationProfile.Branching ? "Branching-42.dungeon.json" : "Looped-42.dungeon.json";
            File.WriteAllBytes(Path.Combine(target, name), Codec.WriteCanonical(generated.Value!));
        }
        Console.WriteLine("Wrote network goldens under " + target);
    }

    private static void WriteCryptGoldens(LoadedCorePack pack)
    {
        DirectoryInfo? projectDirectory = new DirectoryInfo(AppContext.BaseDirectory);
        while (projectDirectory != null && !File.Exists(Path.Combine(projectDirectory.FullName, "Dungeon.Tests.csproj")))
            projectDirectory = projectDirectory.Parent;
        if (projectDirectory == null) throw new DirectoryNotFoundException("Could not locate Dungeon.Tests.csproj from the test output directory.");
        var target = Path.Combine(projectDirectory.FullName, "Golden", "Crypt");
        if (Directory.Exists(target) && Directory.EnumerateFiles(target, "*", SearchOption.AllDirectories).Any())
            throw new IOException("Crypt golden directory already contains files; refusing to overwrite frozen fixtures.");
        Directory.CreateDirectory(target);
        foreach (var seed in new long[] { 42, -42, long.MinValue, long.MaxValue })
        {
            var generated = Projects.GenerateCrypt(seed, pack);
            if (!generated.Success || generated.Value == null)
                throw new InvalidOperationException("Crypt golden generation failed for " + seed.ToString(CultureInfo.InvariantCulture)
                    + ": " + string.Join("; ", generated.Diagnostics));
            var bytes = Codec.WriteCanonical(generated.Value);
            var path = Path.Combine(target, seed.ToString(CultureInfo.InvariantCulture) + ".dungeon.json");
            using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            stream.Write(bytes);
            Console.WriteLine("CRYPT_GOLDEN seed=" + seed.ToString(CultureInfo.InvariantCulture)
                + " sha256=" + DeterministicEncoding.Hex(DeterministicEncoding.HashRaw(bytes))
                + " request=" + generated.Value.Origin.RequestDigest
                + " result=" + generated.Value.Origin.GenerationResultDigest);
        }
        Console.WriteLine("Wrote new Crypt v1 goldens under " + target);
    }

    private static void PrintGoldens(LoadedCorePack pack)
    {
        foreach (var seed in new long[] { 42, -42, 0, long.MinValue, long.MaxValue })
        {
            var doc = Generate(seed, pack);
            Console.WriteLine(seed + "|" + doc.Origin.RequestDigest + "|" + doc.Origin.GenerationResultDigest + "|" + doc.ProjectId
                + "|" + string.Join(",", doc.Rooms.Select(room => room.Id)));
        }
    }

    private static void PrintCryptGoldens(LoadedCorePack pack)
    {
        foreach (var seed in new long[] { 42, -42, long.MinValue, long.MaxValue })
        {
            var generated = Projects.GenerateCrypt(seed, pack);
            Check(generated.Success && generated.Value != null, "Crypt print golden generation " + seed);
            var bytes = Codec.WriteCanonical(generated.Value!);
            Console.WriteLine("Crypt v1 " + seed.ToString(CultureInfo.InvariantCulture)
                + "|" + generated.Value!.Origin.RequestDigest
                + "|" + generated.Value.Origin.GenerationResultDigest
                + "|" + DeterministicEncoding.Hex(DeterministicEncoding.HashRaw(bytes))
                + "|" + generated.Value.ProjectId
                + "|" + string.Join(",", generated.Value.Rooms.Select(room => room.Id)));
        }
    }

    private static bool PhysicalReachable(DungeonDocument doc)
    {
        var graph = doc.Rooms.ToDictionary(room => room.Id, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.Ordinal);
        foreach (var corridor in doc.Corridors)
        {
            var ids = doc.Doors.Where(door => door.CorridorId == corridor.Id).Select(door => door.RoomId).Distinct(StringComparer.Ordinal).ToArray();
            if (ids.Length != 2) return false;
            graph[ids[0]].Add(ids[1]); graph[ids[1]].Add(ids[0]);
        }
        var visited = Visit(doc.EntryRoomId, graph);
        return visited.Count == doc.Rooms.Count && visited.Contains(doc.ExitRoomId);
    }

    private static bool LogicalReachable(DungeonDocument doc)
    {
        var graph = doc.Rooms.ToDictionary(room => room.Id, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.Ordinal);
        foreach (var edge in doc.Connections) { graph[edge.FromRoomId].Add(edge.ToRoomId); graph[edge.ToRoomId].Add(edge.FromRoomId); }
        return Visit(doc.EntryRoomId, graph).Count == doc.Rooms.Count;
    }

    private static HashSet<string> Visit(string start, Dictionary<string, HashSet<string>> graph)
    {
        var found = new HashSet<string>(StringComparer.Ordinal) { start };
        var queue = new Queue<string>(); queue.Enqueue(start);
        while (queue.Count > 0) foreach (var next in graph[queue.Dequeue()]) if (found.Add(next)) queue.Enqueue(next);
        return found;
    }

    private readonly record struct Bounds(int MinX, int MinY, int MaxX, int MaxY);
    private static Bounds Box(PolygonCm polygon) => new(polygon.Vertices.Min(p=>p.X), polygon.Vertices.Min(p=>p.Y), polygon.Vertices.Max(p=>p.X), polygon.Vertices.Max(p=>p.Y));

    private static bool SceneOpeningsClear(DungeonDocument doc)
    {
        var scene = DungeonSceneBuilder.Build(doc);
        if (scene.Fills.Count != doc.Rooms.Count + doc.Corridors.Count || scene.Doors.Count != doc.Doors.Count) return false;
        foreach (var door in doc.Doors)
        {
            foreach (var owner in new[] { door.RoomId, door.CorridorId })
            {
                var horizontal = door.A.Y == door.B.Y;
                var fixedAxis = horizontal ? door.A.Y : door.A.X;
                var low = horizontal ? Math.Min(door.A.X, door.B.X) : Math.Min(door.A.Y, door.B.Y);
                var high = horizontal ? Math.Max(door.A.X, door.B.X) : Math.Max(door.A.Y, door.B.Y);
                foreach (var wall in scene.Walls.Where(w => w.OwnerId == owner))
                {
                    var sameLine = horizontal ? wall.A.Y == fixedAxis && wall.B.Y == fixedAxis : wall.A.X == fixedAxis && wall.B.X == fixedAxis;
                    if (!sameLine) continue;
                    var wallLow = horizontal ? Math.Min(wall.A.X, wall.B.X) : Math.Min(wall.A.Y, wall.B.Y);
                    var wallHigh = horizontal ? Math.Max(wall.A.X, wall.B.X) : Math.Max(wall.A.Y, wall.B.Y);
                    if (Math.Max(low, wallLow) < Math.Min(high, wallHigh)) return false;
                }
            }
        }
        return true;
    }

    private static bool SideRoomsHaveParents(DungeonDocument doc)
    {
        foreach (var room in doc.Rooms.Where(item => item.Role == RoomRole.Room))
        {
            var bounds = Box(room.Polygon);
            var centerY = ((long)bounds.MinY + bounds.MaxY) / 2;
            if (centerY == 0) continue;
            if (room.ParentRoomId == null) return false;
            var parent = doc.Rooms.SingleOrDefault(item => item.Id == room.ParentRoomId);
            if (parent == null) return false;
            var parentBounds = Box(parent.Polygon);
            if (((long)parentBounds.MinY + parentBounds.MaxY) / 2 != 0) return false;
        }
        return true;
    }

    private static bool GeometrySound(DungeonDocument doc)
    {
        foreach (var polygon in doc.Rooms.Select(r=>r.Polygon).Concat(doc.Corridors.Select(c=>c.Polygon)))
        {
            if (polygon.Vertices.Count != 4 || polygon.Vertices.Distinct().Count() != 4) return false;
            var b=Box(polygon);
            var expected=new[]{new PointCm(b.MinX,b.MinY),new PointCm(b.MaxX,b.MinY),new PointCm(b.MaxX,b.MaxY),new PointCm(b.MinX,b.MaxY)};
            if (b.MinX>=b.MaxX || b.MinY>=b.MaxY || !polygon.Vertices.SequenceEqual(expected)) return false;
        }
        foreach (var corridor in doc.Corridors)
        {
            var doors=doc.Doors.Where(d=>d.CorridorId==corridor.Id).ToArray();
            if (doors.Length!=2 || doors[0].RoomId==doors[1].RoomId) return false;
            var c=Box(corridor.Polygon);
            foreach (var door in doors)
            {
                var r=Box(doc.Rooms.Single(x=>x.Id==door.RoomId).Polygon);
                if (Math.Abs(door.A.X-door.B.X)+Math.Abs(door.A.Y-door.B.Y)<200 || !RoomWall(r,door.A,door.B) || !CorridorEnd(c,door.A,door.B)) return false;
            }
            var sides=doors.Select(d=>Side(c,d.A,d.B)).ToArray();
            if (!((sides[0]==0&&sides[1]==1)||(sides[0]==1&&sides[1]==0)||(sides[0]==2&&sides[1]==3)||(sides[0]==3&&sides[1]==2))) return false;
        }
        return true;
    }

    private static bool RoomWall(Bounds b, PointCm a, PointCm z) =>
        (a.X==z.X&&(a.X==b.MinX||a.X==b.MaxX)&&Math.Min(a.Y,z.Y)>b.MinY&&Math.Max(a.Y,z.Y)<b.MaxY)
        ||(a.Y==z.Y&&(a.Y==b.MinY||a.Y==b.MaxY)&&Math.Min(a.X,z.X)>b.MinX&&Math.Max(a.X,z.X)<b.MaxX);
    private static int Side(Bounds b, PointCm a, PointCm z) =>
        a.X==z.X&&a.X==b.MinX?0:a.X==z.X&&a.X==b.MaxX?1:a.Y==z.Y&&a.Y==b.MinY?2:a.Y==z.Y&&a.Y==b.MaxY?3:-1;
    private static bool CorridorEnd(Bounds b, PointCm a, PointCm z) => Side(b,a,z) switch
    {
        0 or 1 => Math.Min(a.Y,z.Y)==b.MinY&&Math.Max(a.Y,z.Y)==b.MaxY&&b.MaxY-b.MinY==200,
        2 or 3 => Math.Min(a.X,z.X)==b.MinX&&Math.Max(a.X,z.X)==b.MaxX&&b.MaxX-b.MinX==200,
        _ => false
    };

    private static DungeonDocument Copy(DungeonDocument d, IEnumerable<DoorModel>? doors=null, IEnumerable<CorridorModel>? corridors=null,
        IEnumerable<RoomModel>? rooms=null, IEnumerable<FloorModel>? floors=null, string? geometryProfile=null,
        IEnumerable<ConnectionModel>? connections=null) =>
        new(d.ProjectId,d.Title,d.Origin,d.PackLock,d.Appearance,floors??d.Floors,rooms??d.Rooms,d.EntryRoomId,d.ExitRoomId,connections??d.Connections,
            corridors??d.Corridors,doors??d.Doors,d.Format,d.SchemaVersion,geometryProfile??d.GeometryProfile);

    private static RoomModel WithPolygon(RoomModel room, PolygonCm polygon) => new(room.Id, room.FloorId, polygon, room.Role,
        room.ParentRoomId, room.RoomDefinitionId, room.ContentSnapshot, room.LabelOverride);

    private static CorridorModel WithPolygon(CorridorModel corridor, PolygonCm polygon) => new(corridor.Id, corridor.ConnectionId,
        corridor.FloorId, polygon);

    private static PolygonCm Rect(int minX, int minY, int maxX, int maxY) => new(new[]
    {
        new PointCm(minX, minY), new PointCm(maxX, minY), new PointCm(maxX, maxY), new PointCm(minX, maxY)
    });

    private static DungeonDocument RemapRoomIds(DungeonDocument document, IReadOnlyDictionary<string, string> roomIds) =>
        RemapRoomAndCorridorIds(document, roomIds, new Dictionary<string, string>(StringComparer.Ordinal));

    private static DungeonDocument RemapRoomAndCorridorIds(DungeonDocument document,
        IReadOnlyDictionary<string, string> roomIds, IReadOnlyDictionary<string, string> corridorIds)
    {
        string RoomId(string id) => roomIds.TryGetValue(id, out var renamed) ? renamed : id;
        string CorridorId(string id) => corridorIds.TryGetValue(id, out var renamed) ? renamed : id;
        var rooms = document.Rooms.Select(room => new RoomModel(RoomId(room.Id), room.FloorId, room.Polygon, room.Role,
            room.ParentRoomId == null ? null : RoomId(room.ParentRoomId), room.RoomDefinitionId, room.ContentSnapshot, room.LabelOverride)).ToArray();
        var connections = document.Connections.Select(connection =>
        {
            var from = RoomId(connection.FromRoomId);
            var to = RoomId(connection.ToRoomId);
            return string.CompareOrdinal(from, to) <= 0
                ? new ConnectionModel(connection.Id, from, to)
                : new ConnectionModel(connection.Id, to, from);
        }).ToArray();
        var corridors = document.Corridors.Select(corridor => new CorridorModel(CorridorId(corridor.Id),
            corridor.ConnectionId, corridor.FloorId, corridor.Polygon)).ToArray();
        var doors = document.Doors.Select(door => new DoorModel(door.Id, RoomId(door.RoomId), CorridorId(door.CorridorId),
            door.FloorId, door.A, door.B, door.DoorDefinitionId)).ToArray();
        return new DungeonDocument(document.ProjectId, document.Title, document.Origin, document.PackLock, document.Appearance,
            document.Floors, rooms, RoomId(document.EntryRoomId), RoomId(document.ExitRoomId), connections, corridors, doors,
            document.Format, document.SchemaVersion, document.GeometryProfile);
    }

    private static (double X, double Y) EvaluateCubic(CubicBezierSegment segment, double parameter)
    {
        var inverse = 1 - parameter;
        var a = inverse * inverse * inverse;
        var b = 3 * inverse * inverse * parameter;
        var c = 3 * inverse * parameter * parameter;
        var d = parameter * parameter * parameter;
        return (a * segment.Start.X2 + b * segment.Control1.X2 + c * segment.Control2.X2 + d * segment.End.X2,
            a * segment.Start.Y2 + b * segment.Control1.Y2 + c * segment.Control2.Y2 + d * segment.End.Y2);
    }

    private static CubicBezierSegment[] SplitCubicAtParameterForTest(CubicBezierSegment source,
        int numerator, int denominator)
    {
        var p01 = InterpolateForTest(source.Start, source.Control1, numerator, denominator);
        var p12 = InterpolateForTest(source.Control1, source.Control2, numerator, denominator);
        var p23 = InterpolateForTest(source.Control2, source.End, numerator, denominator);
        var p012 = InterpolateForTest(p01, p12, numerator, denominator);
        var p123 = InterpolateForTest(p12, p23, numerator, denominator);
        var knot = InterpolateForTest(p012, p123, numerator, denominator);
        var tangentX = (long)p123.X2 - p012.X2;
        var tangentY = (long)p123.Y2 - p012.Y2;
        var divisor = GreatestCommonDivisorForTest(tangentX, tangentY);
        if (divisor == 0) throw new InvalidOperationException("Test cubic has no split tangent.");
        var unitX = tangentX / divisor;
        var unitY = tangentY / divisor;
        var incomingLength = Math.Max(1, (long)Math.Round((double)divisor * numerator / denominator,
            MidpointRounding.AwayFromZero));
        var outgoingLength = Math.Max(1, (long)Math.Round((double)divisor * (denominator - numerator) / denominator,
            MidpointRounding.AwayFromZero));
        var incoming = new PointHalfCm(checked((int)(knot.X2 - unitX * incomingLength)),
            checked((int)(knot.Y2 - unitY * incomingLength)));
        var outgoing = new PointHalfCm(checked((int)(knot.X2 + unitX * outgoingLength)),
            checked((int)(knot.Y2 + unitY * outgoingLength)));
        return new[]
        {
            new CubicBezierSegment(source.Start, p01, incoming, knot),
            new CubicBezierSegment(knot, outgoing, p23, source.End)
        };
    }

    private static PointHalfCm InterpolateForTest(PointHalfCm first, PointHalfCm second,
        int numerator, int denominator) => new(
        checked((int)Math.Round((first.X2 * (double)(denominator - numerator)
            + second.X2 * (double)numerator) / denominator, MidpointRounding.AwayFromZero)),
        checked((int)Math.Round((first.Y2 * (double)(denominator - numerator)
            + second.Y2 * (double)numerator) / denominator, MidpointRounding.AwayFromZero)));

    private static long GreatestCommonDivisorForTest(long first, long second)
    {
        first = Math.Abs(first);
        second = Math.Abs(second);
        while (second != 0) (first, second) = (second, first % second);
        return first;
    }

    private static double MeasurePolygonWidthAcrossNormal(PolygonCm polygon, double centerX,
        double centerY, double normalX, double normalY)
    {
        var intersections = new List<double>();
        for (var index = 0; index < polygon.Vertices.Count; index++)
        {
            var a = polygon.Vertices[index];
            var b = polygon.Vertices[(index + 1) % polygon.Vertices.Count];
            var edgeX = (double)b.X - a.X;
            var edgeY = (double)b.Y - a.Y;
            var offsetX = a.X - centerX;
            var offsetY = a.Y - centerY;
            var denominator = normalX * edgeY - normalY * edgeX;
            if (Math.Abs(denominator) < 1e-10) continue;
            var distance = (offsetX * edgeY - offsetY * edgeX) / denominator;
            var edgeParameter = (offsetX * normalY - offsetY * normalX) / denominator;
            if (edgeParameter >= -1e-9 && edgeParameter <= 1 + 1e-9)
                intersections.Add(distance);
        }
        if (intersections.Count < 2) return 0;
        return intersections.Max() - intersections.Min();
    }

    private static void Check(bool ok, string why)
    {
        assertions++;
        if (!ok) throw new InvalidOperationException("FAIL: " + why);
    }
}
