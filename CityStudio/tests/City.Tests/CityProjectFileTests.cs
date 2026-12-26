using System.Security.Cryptography;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using City.Core;
using City.ProjectFiles;
using NUnit.Framework;

namespace City.Tests;

[TestFixture]
public sealed class CityProjectFileTests
{
    private static CityDocument Generate(long seed = 0)
    {
        var result = CityGenerator.TryGenerate(seed);
        Assert.That(result.Succeeded, Is.True, result.Error?.Message);
        return result.Document!;
    }

    private static byte[] Encode(CityDocument document)
    {
        var result = CityProjectCodec.TryEncode(document);
        Assert.That(result.Succeeded, Is.True, result.Error?.Message);
        return result.Bytes!;
    }

    [Test]
    public void Encode_decode_encode_preserves_the_exact_golden_bytes()
    {
        var first = Encode(Generate(-1));
        var decoded = CityProjectCodec.TryDecode(first);
        Assert.That(decoded.Succeeded, Is.True, decoded.Error?.Message);
        var second = Encode(decoded.Document!);
        Assert.That(second, Is.EqualTo(first));
        Assert.That(first[^1], Is.EqualTo((byte)'\n'));
        Assert.That(first, Does.Not.Contain((byte)0xef));
    }

    [Test]
    public void Separate_processes_cultures_and_working_directories_produce_identical_bytes()
    {
        var projectDirectory = Path.GetDirectoryName(Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", "City.Tests.csproj")))!;
        var studioDirectory = Directory.GetParent(projectDirectory)!.Parent!.FullName;
        var root = Path.Combine(studioDirectory, ".codex-work", "temp", "city-process-" + Guid.NewGuid().ToString("N"));
        var firstDirectory = Path.Combine(root, "process-a");
        var secondDirectory = Path.Combine(root, "process-b");
        Directory.CreateDirectory(firstDirectory);
        Directory.CreateDirectory(secondDirectory);
        var firstFile = Path.Combine(firstDirectory, "first.city.json");
        var secondFile = Path.Combine(secondDirectory, "second.city.json");
        try
        {
            RunProbe(firstDirectory, firstFile, "pt-BR");
            RunProbe(secondDirectory, secondFile, "ar-SA");
            var first = File.ReadAllBytes(firstFile);
            var second = File.ReadAllBytes(secondFile);
            Assert.That(first, Is.EqualTo(second));
            Assert.That(CityContract.Sha256Hex(first), Is.EqualTo("30d5a80a149a9eb7e712c6dc45237dd7181075f325ecc468868be45cdd296dba"));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    [Test]
    public void WriteCrossProcessProbe()
    {
        var output = Environment.GetEnvironmentVariable("CITY_PROBE_OUTPUT");
        if (string.IsNullOrEmpty(output)) return;

        var cultureName = Environment.GetEnvironmentVariable("CITY_PROBE_CULTURE") ?? "en-US";
        var oldCulture = CultureInfo.CurrentCulture;
        var oldUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            File.WriteAllBytes(output, Encode(Generate(long.MinValue)));
        }
        finally
        {
            CultureInfo.CurrentCulture = oldCulture;
            CultureInfo.CurrentUICulture = oldUiCulture;
        }
    }

    [Test]
    public void Open_does_not_regenerate_the_recorded_seed()
    {
        var original = Generate(0);
        var changedOrigin = new CityOrigin(
            CityContract.GeneratorId,
            CityContract.GeneratorVersion,
            CityContract.RulesId,
            -1,
            CityContract.ExpectedRulesSha256,
            CityContract.ComputeRequestSha256(-1));
        var withDifferentRecordedSeed = new CityDocument(
            CityContract.DocumentId(-1), changedOrigin,
            original.Intersections, original.Streets, original.Blocks, original.Lots, original.Buildings);

        var decoded = CityProjectCodec.TryDecode(EncodeUnchecked(withDifferentRecordedSeed));
        Assert.That(decoded.Succeeded, Is.True, decoded.Error?.Message);
        Assert.That(decoded.Document!.Origin!.Seed, Is.EqualTo(-1));
        Assert.That(decoded.Document.Intersections, Is.EqualTo(original.Intersections).Using<CityIntersection>((left, right) => left.Id == right.Id && left.X == right.X && left.Y == right.Y));
    }

    [Test]
    public void Duplicate_keys_are_invalid_json()
    {
        var json = Encoding.UTF8.GetString(Encode(Generate()));
        json = json.Replace("\"format\":\"simulation.city.project\"", "\"format\":\"simulation.city.project\",\"format\":\"simulation.city.project\"", StringComparison.Ordinal);
        var decoded = CityProjectCodec.TryDecode(Encoding.UTF8.GetBytes(json));
        Assert.That(decoded.Error?.Code, Is.EqualTo("city.invalid-json"));
    }

    [TestCase("not a json", "city.invalid-json")]
    [TestCase("\"root\"", "city.invalid-document")]
    public void Invalid_json_and_non_object_roots_are_rejected(string input, string code)
    {
        var decoded = CityProjectCodec.TryDecode(Encoding.UTF8.GetBytes(input));
        Assert.That(decoded.Error?.Code, Is.EqualTo(code));
    }

    [Test]
    public void Invalid_utf8_and_excessive_depth_are_rejected()
    {
        var invalidUtf8 = CityProjectCodec.TryDecode(new byte[] { 0xc3, 0x28 });
        Assert.That(invalidUtf8.Error?.Code, Is.EqualTo("city.invalid-json"));
        var tooDeep = CityProjectCodec.TryDecode(Encoding.UTF8.GetBytes("[[[[[[[[[0]]]]]]]]]]"));
        Assert.That(tooDeep.Error?.Code, Is.EqualTo("city.invalid-json"));
    }

    [TestCase("\"schemaVersion\":1", "\"schemaVersion\":\"1\"", "/schemaVersion")]
    [TestCase("\"seed\":\"0\"", "\"seed\":\"00\"", "/city/origin/seed")]
    [TestCase("\"resultSha256\":\"", "\"unexpected\":0,\"resultSha256\":\"", "/unexpected")]
    public void Wrong_types_noncanonical_seed_and_unknown_fields_are_invalid_documents(string search, string replacement, string pointer)
    {
        var json = Encoding.UTF8.GetString(Encode(Generate()));
        json = json.Replace(search, replacement, StringComparison.Ordinal);
        var decoded = CityProjectCodec.TryDecode(Encoding.UTF8.GetBytes(json));
        Assert.That(decoded.Error?.Code, Is.EqualTo("city.invalid-document"));
        Assert.That(decoded.Error?.Pointer, Is.EqualTo(pointer));
    }

    [Test]
    public void Origin_hash_mismatch_precedes_result_hash_and_array_order_must_be_canonical()
    {
        var bytes = Encode(Generate());
        var json = Encoding.UTF8.GetString(bytes);
        var badRulesHash = json.Replace(CityContract.ExpectedRulesSha256, new string('0', 64), StringComparison.Ordinal);
        var originError = CityProjectCodec.TryDecode(Encoding.UTF8.GetBytes(badRulesHash));
        Assert.That(originError.Error?.Code, Is.EqualTo("city.digest-mismatch"));
        Assert.That(originError.Error?.Pointer, Is.EqualTo("/city/origin/rulesSha256"));

        var root = JsonNode.Parse(json)!.AsObject();
        var intersections = root["city"]!["intersections"]!.AsArray();
        var first = intersections[0]!.DeepClone();
        intersections[0] = intersections[1]!.DeepClone();
        intersections[1] = first;
        var reordered = Encoding.UTF8.GetBytes(root.ToJsonString() + "\n");
        var orderError = CityProjectCodec.TryDecode(reordered);
        Assert.That(orderError.Error?.Code, Is.EqualTo("city.noncanonical"));
    }

    [Test]
    public void Duplicate_ids_and_broken_references_are_invalid_documents()
    {
        var json = Encoding.UTF8.GetString(Encode(Generate()));
        var duplicate = json.Replace("\"id\":\"n-0-1\"", "\"id\":\"n-0-0\"", StringComparison.Ordinal);
        var duplicateError = CityProjectCodec.TryDecode(Encoding.UTF8.GetBytes(duplicate));
        Assert.That(duplicateError.Error?.Code, Is.EqualTo("city.invalid-document"));

        var brokenReference = json.Replace("\"fromId\":\"n-0-0\"", "\"fromId\":\"n-9-9\"", StringComparison.Ordinal);
        var referenceError = CityProjectCodec.TryDecode(Encoding.UTF8.GetBytes(brokenReference));
        Assert.That(referenceError.Error?.Code, Is.EqualTo("city.invalid-document"));
    }

    [Test]
    public void Byte_limit_and_file_reader_limit_are_enforced()
    {
        var oversized = CityProjectCodec.TryDecode(new byte[CityContract.MaximumFileBytes + 1]);
        Assert.That(oversized.Error?.Code, Is.EqualTo("city.file-too-large"));

        var path = TemporaryPath("oversize.city.json");
        try
        {
            File.WriteAllBytes(path, new byte[CityContract.MaximumFileBytes + 1]);
            var read = CityProjectCodec.TryRead(path);
            Assert.That(read.Error?.Code, Is.EqualTo("city.file-too-large"));
        }
        finally { DeleteTempDirectory(path); }
    }

    [TestCase("\"format\":\"simulation.city.project\"", "\"format\":\"other.city.project\"", "city.unsupported-schema")]
    [TestCase("\"schemaVersion\":1", "\"schemaVersion\":2", "city.unsupported-schema")]
    [TestCase("\"generatorId\":\"city.orthogonal-grid\"", "\"generatorId\":\"city.unknown\"", "city.unsupported-generator")]
    public void Unknown_well_typed_discriminators_are_reported_before_other_validation(string search, string replacement, string code)
    {
        var json = Encoding.UTF8.GetString(Encode(Generate()));
        json = json.Replace(search, replacement, StringComparison.Ordinal);
        var decoded = CityProjectCodec.TryDecode(Encoding.UTF8.GetBytes(json));
        Assert.That(decoded.Error?.Code, Is.EqualTo(code));
    }

    [Test]
    public void Valid_json_with_whitespace_is_noncanonical()
    {
        var json = Encoding.UTF8.GetString(Encode(Generate()));
        var decoded = CityProjectCodec.TryDecode(Encoding.UTF8.GetBytes(" " + json));
        Assert.That(decoded.Error?.Code, Is.EqualTo("city.noncanonical"));
    }

    [Test]
    public void Result_digest_is_checked_before_geometry()
    {
        var json = Encoding.UTF8.GetString(Encode(Generate()));
        json = json.Replace("\"resultSha256\":\"", "\"resultSha256\":\"0", StringComparison.Ordinal);
        var decoded = CityProjectCodec.TryDecode(Encoding.UTF8.GetBytes(json));
        Assert.That(decoded.Error?.Code, Is.EqualTo("city.digest-mismatch"));
        Assert.That(decoded.Error?.Pointer, Is.EqualTo("/resultSha256"));
    }

    [Test]
    public void Geometry_width_and_frontage_discrete_sets_are_enforced_after_recomputed_digest()
    {
        var original = Generate();
        var changedHeights = original.Intersections.Select(item =>
            item.Id is "n-1-0" or "n-1-1" or "n-1-2"
                ? new CityIntersection(item.Id, item.X, item.Y + 100)
                : item).ToArray();
        var invalidHeight = new CityDocument(original.DocumentId, original.Origin, changedHeights,
            original.Streets, original.Blocks, original.Lots, original.Buildings);
        var heightResult = CityProjectCodec.TryDecode(EncodeUnchecked(invalidHeight));
        Assert.That(heightResult.Error?.Code, Is.EqualTo("city.invalid-geometry"));

        var changedIntersections = original.Intersections.Select(item =>
            item.Id is "n-0-1" or "n-1-1" or "n-2-1"
                ? new CityIntersection(item.Id, item.X + 100, item.Y)
                : item).ToArray();
        var invalidWidth = new CityDocument(original.DocumentId, original.Origin, changedIntersections,
            original.Streets, original.Blocks, original.Lots, original.Buildings);
        var widthResult = CityProjectCodec.TryDecode(EncodeUnchecked(invalidWidth));
        Assert.That(widthResult.Error?.Code, Is.EqualTo("city.invalid-geometry"));

        var changedLots = original.Lots.Select(item => item.Id switch
        {
            "l-0-0-0-0" => new CityLot(item.Id, item.BlockId, item.FrontStreetId, new CityRect(item.Rect.XMin, item.Rect.YMin, item.Rect.XMax + 50, item.Rect.YMax)),
            "l-0-0-0-1" => new CityLot(item.Id, item.BlockId, item.FrontStreetId, new CityRect(item.Rect.XMin + 50, item.Rect.YMin, item.Rect.XMax, item.Rect.YMax)),
            _ => item
        }).ToArray();
        var invalidFrontage = new CityDocument(original.DocumentId, original.Origin,
            original.Intersections, original.Streets, original.Blocks, changedLots, original.Buildings);
        var frontageResult = CityProjectCodec.TryDecode(EncodeUnchecked(invalidFrontage));
        Assert.That(frontageResult.Error?.Code, Is.EqualTo("city.invalid-geometry"));
        Assert.That(frontageResult.Error?.Pointer, Does.Contain("/lots/"));
    }

    [Test]
    public void Lot_overlap_and_non_discrete_or_out_of_setback_footprints_are_invalid_geometry()
    {
        var original = Generate();
        var overlappingLots = original.Lots.Select(item => item.Id == "l-0-0-0-1"
            ? new CityLot(item.Id, item.BlockId, item.FrontStreetId, new CityRect(item.Rect.XMin - 1, item.Rect.YMin, item.Rect.XMax, item.Rect.YMax))
            : item).ToArray();
        var overlapDocument = new CityDocument(original.DocumentId, original.Origin, original.Intersections,
            original.Streets, original.Blocks, overlappingLots, original.Buildings);
        var overlapResult = CityProjectCodec.TryDecode(EncodeUnchecked(overlapDocument));
        Assert.That(overlapResult.Error?.Code, Is.EqualTo("city.invalid-geometry"));

        var discreteFootprints = original.Buildings.Select(item => item.Id == "f-0-0-0-0"
            ? new CityBuilding(item.Id, item.LotId, new CityRect(item.Rect.XMin, item.Rect.YMin, item.Rect.XMax + 100, item.Rect.YMax))
            : item).ToArray();
        var discreteDocument = new CityDocument(original.DocumentId, original.Origin, original.Intersections,
            original.Streets, original.Blocks, original.Lots, discreteFootprints);
        var discreteResult = CityProjectCodec.TryDecode(EncodeUnchecked(discreteDocument));
        Assert.That(discreteResult.Error?.Code, Is.EqualTo("city.invalid-geometry"));

        var nonDiscreteHeight = original.Buildings.Select(item => item.Id == "f-0-0-0-0"
            ? new CityBuilding(item.Id, item.LotId, new CityRect(item.Rect.XMin, item.Rect.YMin, item.Rect.XMax, item.Rect.YMax + 100))
            : item).ToArray();
        var nonDiscreteHeightDocument = new CityDocument(original.DocumentId, original.Origin, original.Intersections,
            original.Streets, original.Blocks, original.Lots, nonDiscreteHeight);
        var nonDiscreteHeightResult = CityProjectCodec.TryDecode(EncodeUnchecked(nonDiscreteHeightDocument));
        Assert.That(nonDiscreteHeightResult.Error?.Code, Is.EqualTo("city.invalid-geometry"));

        var lot = original.Lots.Single(item => item.Id == "l-0-0-0-0");
        var building = original.Buildings.Single(item => item.Id == "f-0-0-0-0");
        var width = building.Rect.XMax - building.Rect.XMin;
        var setbackXMax = lot.Rect.XMax - 300 + 50;
        var outsideSetback = original.Buildings.Select(item => item.Id == building.Id
            ? new CityBuilding(item.Id, item.LotId, new CityRect(setbackXMax - width, item.Rect.YMin, setbackXMax, item.Rect.YMax))
            : item).ToArray();
        var setbackDocument = new CityDocument(original.DocumentId, original.Origin, original.Intersections,
            original.Streets, original.Blocks, original.Lots, outsideSetback);
        var setbackResult = CityProjectCodec.TryDecode(EncodeUnchecked(setbackDocument));
        Assert.That(setbackResult.Error?.Code, Is.EqualTo("city.invalid-geometry"));
    }

    [Test]
    public void Save_open_replace_and_precommit_failure_preserve_file_bytes()
    {
        var path = TemporaryPath("city.city.json");
        try
        {
            var first = Generate(0);
            var saved = CityProjectCodec.TrySave(path, first, replaceConfirmed: false);
            Assert.That(saved.Succeeded, Is.True, saved.Error?.Message);
            var oldBytes = File.ReadAllBytes(path);
            var reopened = CityProjectCodec.TryRead(path);
            Assert.That(reopened.Succeeded, Is.True, reopened.Error?.Message);
            Assert.That(reopened.Document!.Origin!.Seed, Is.EqualTo(0));

            var denied = CityProjectCodec.TrySave(path, Generate(-1), replaceConfirmed: false);
            Assert.That(denied.Committed, Is.False);
            Assert.That(denied.Error?.Code, Is.EqualTo("city.replace-not-confirmed"));
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(oldBytes));

            var invalid = CityProjectCodec.TrySave(path, null, replaceConfirmed: true);
            Assert.That(invalid.Committed, Is.False);
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(oldBytes));

            CitySaveResult lockedFailure;
            using (var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                lockedFailure = CityProjectCodec.TrySave(path, Generate(-1), replaceConfirmed: true);
                Assert.That(lockedFailure.Committed, Is.False);
                Assert.That(lockedFailure.Error?.Code, Is.EqualTo("city.io"));
            }
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(oldBytes));

            var replaced = CityProjectCodec.TrySave(path, Generate(-1), replaceConfirmed: true);
            Assert.That(replaced.Succeeded, Is.True, replaced.Error?.Message);
            var final = CityProjectCodec.TryRead(path);
            Assert.That(final.Succeeded, Is.True, final.Error?.Message);
            Assert.That(final.Document!.Origin!.Seed, Is.EqualTo(-1));
        }
        finally { DeleteTempDirectory(path); }
    }

    private static byte[] EncodeUnchecked(CityDocument document)
    {
        var city = CityProjectCodec.SerializeCity(document);
        var resultDigest = CityContract.Sha256Hex(city);
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            writer.WriteStartObject();
            writer.WriteString("format", CityContract.Format);
            writer.WriteNumber("schemaVersion", CityContract.SchemaVersion);
            writer.WriteString("resultSha256", resultDigest);
            writer.WritePropertyName("city");
            writer.WriteRawValue(city);
            writer.WriteEndObject();
        }
        stream.WriteByte((byte)'\n');
        return stream.ToArray();
    }

    private static void RunProbe(string workingDirectory, string outputPath, string culture)
    {
        var projectFile = Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", "City.Tests.csproj"));
        var configuration = Directory.GetParent(TestContext.CurrentContext.TestDirectory)!.Name;
        var dotnetRoot = Environment.GetEnvironmentVariable("DOTNET_ROOT");
        var dotnetHost = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH");
        if (string.IsNullOrWhiteSpace(dotnetHost) || !File.Exists(dotnetHost))
        {
            var localHost = string.IsNullOrWhiteSpace(dotnetRoot) ? null : Path.Combine(dotnetRoot, "dotnet.exe");
            dotnetHost = !string.IsNullOrWhiteSpace(localHost) && File.Exists(localHost) ? localHost : "dotnet";
        }

        var start = new ProcessStartInfo(dotnetHost)
        {
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        foreach (var argument in new[]
                 {
                     "test", projectFile, "--configuration", configuration, "--no-restore", "--no-build", "--verbosity", "quiet",
                     "--filter", "FullyQualifiedName~City.Tests.CityProjectFileTests.WriteCrossProcessProbe",
                     "-m:1", "-p:BuildInParallel=false"
                 })
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["CITY_PROBE_OUTPUT"] = outputPath;
        start.Environment["CITY_PROBE_CULTURE"] = culture;
        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        start.Environment["DOTNET_SKIP_FIRST_TIME_EXPERIENCE"] = "1";
        start.Environment["PATH"] = BuildCompactPath(dotnetRoot);

        using var process = Process.Start(start) ?? throw new InvalidOperationException("The City determinism probe did not start.");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(90_000))
        {
            process.Kill(entireProcessTree: true);
            Assert.Fail("The separate City process did not finish within 90 seconds.");
        }

        Task.WaitAll(stdout, stderr);
        Assert.That(process.ExitCode, Is.EqualTo(0), $"Child process failed. stdout: {stdout.Result}\nstderr: {stderr.Result}");
        Assert.That(File.Exists(outputPath), Is.True, "The separate process did not write its City file.");
    }

    private static string BuildCompactPath(string? dotnetRoot)
    {
        if (!OperatingSystem.IsWindows()) return Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        var entries = new List<string>();
        if (!string.IsNullOrWhiteSpace(dotnetRoot)) entries.Add(dotnetRoot);
        var windows = Environment.GetEnvironmentVariable("SystemRoot");
        if (!string.IsNullOrWhiteSpace(windows))
        {
            entries.Add(Path.Combine(windows, "System32"));
            entries.Add(windows);
            entries.Add(Path.Combine(windows, "System32", "Wbem"));
            entries.Add(Path.Combine(windows, "System32", "WindowsPowerShell", "v1.0"));
        }
        return string.Join(Path.PathSeparator, entries);
    }

    private static string TemporaryPath(string name)
    {
        var directory = Path.Combine(Path.GetTempPath(), "city-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, name);
    }

    private static void DeleteTempDirectory(string path)
    {
        var directory = Path.GetDirectoryName(path);
        if (directory is not null && Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
    }
}
