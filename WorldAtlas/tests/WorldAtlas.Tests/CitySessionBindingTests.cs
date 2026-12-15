using System.Text.Json;
using WorldAtlas.Desktop.City;

namespace WorldAtlas.Tests;

[TestFixture]
public sealed class CitySessionBindingTests
{
    private static string CityFixture(string name) =>
        Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "city", name);

    private static CityViewerSnapshot ReadFixture(string name) =>
        new CityDocumentReader().ReadBytes(File.ReadAllBytes(CityFixture(name)));

    private static CityBindingKey Key(string runId = CoreObservationFixture.RunId, string cityId = "city-1") =>
        new(CoreObservationFixture.WorldId, runId, cityId);

    private static string CreateRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), $"atlas-city-binding-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        return root;
    }

    private static void DeleteRoot(string root)
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Test]
    public void LinkStoresValidatedIdentityUnderWorldRunAndCityAndRejectsDuplicatePrimary()
    {
        var root = CreateRoot();
        try
        {
            var key = Key();
            var snapshot = ReadFixture("seed-0.city.json");
            var sourcePath = CityFixture("seed-0.city.json");
            var store = new CitySessionBindingStore(root);

            var binding = store.Link(key, snapshot, sourcePath);
            var found = store.Find(key);
            Assert.That(found, Is.EqualTo(binding));
            Assert.That(binding.DocumentType, Is.EqualTo("city-document/v1"));
            Assert.That(binding.SchemaVersion, Is.EqualTo(City.Core.CityContract.SchemaVersion));
            Assert.That(binding.DocumentId, Is.EqualTo(snapshot.Document.DocumentId));
            Assert.That(binding.CanonicalResultSha256, Is.EqualTo(snapshot.ResultSha256));
            Assert.That(binding.SourceInputSha256, Is.EqualTo(snapshot.InputSha256));
            Assert.That(binding.SourcePath, Is.EqualTo(Path.GetFullPath(sourcePath)));
            Assert.That(store.Find(Key(runId: "run:33333333333333333333333333333333")), Is.Null);
            Assert.That(() => store.Link(key, snapshot, sourcePath),
                Throws.TypeOf<CitySessionBindingException>().With.Property(nameof(CitySessionBindingException.Code))
                    .EqualTo("city.binding.already-linked"));

            var manifestPath = Directory.GetFiles(root, "*.json").Single();
            using var manifest = JsonDocument.Parse(File.ReadAllBytes(manifestPath));
            Assert.That(manifest.RootElement.GetProperty("schema").GetString(),
                Is.EqualTo("world-atlas.city-session-binding-manifest"));
            Assert.That(manifest.RootElement.GetProperty("version").GetInt32(), Is.EqualTo(1));
            Assert.That(manifest.RootElement.GetProperty("bindings").GetArrayLength(), Is.EqualTo(1));
        }
        finally
        {
            DeleteRoot(root);
        }
    }

    [Test]
    public void SeparateHostRunsHaveSeparateBindingsAndDuplicateRowsFailClosed()
    {
        var root = CreateRoot();
        try
        {
            var firstKey = Key();
            var nextRunKey = Key(runId: "run:33333333333333333333333333333333");
            var snapshot = ReadFixture("seed-0.city.json");
            var sourcePath = CityFixture("seed-0.city.json");
            var store = new CitySessionBindingStore(root);
            store.Link(firstKey, snapshot, sourcePath);
            store.Link(nextRunKey, snapshot, sourcePath);
            Assert.That(Directory.GetFiles(root, "*.json").Length, Is.EqualTo(2));
            Assert.That(store.Find(firstKey), Is.Not.Null);
            Assert.That(store.Find(nextRunKey), Is.Not.Null);

            var firstManifestPath = Directory.GetFiles(root, "*.json").Single(path =>
            {
                using var document = JsonDocument.Parse(File.ReadAllBytes(path));
                return document.RootElement.GetProperty("runId").GetString() == firstKey.RunId;
            });
            var original = File.ReadAllText(firstManifestPath);
            using var parsed = JsonDocument.Parse(original);
            var row = parsed.RootElement.GetProperty("bindings")[0].GetRawText();
            var duplicated = original.Replace("\"bindings\":[", $"\"bindings\":[{row},", StringComparison.Ordinal);
            File.WriteAllText(firstManifestPath, duplicated);
            Assert.That(() => store.Find(firstKey),
                Throws.TypeOf<CitySessionBindingException>().With.Property(nameof(CitySessionBindingException.Code))
                    .EqualTo("city.binding.manifest-invalid"));
        }
        finally
        {
            DeleteRoot(root);
        }
    }

    [Test]
    public void RelinkIsExplicitAndFailedCommitPreservesThePreviousPrimary()
    {
        var root = CreateRoot();
        try
        {
            var key = Key();
            var sourcePath = CityFixture("seed-0.city.json");
            var previous = ReadFixture("seed-0.city.json");
            var replacement = ReadFixture("seed-minus-1.city.json");
            var store = new CitySessionBindingStore(root);
            var first = store.Link(key, previous, sourcePath);
            var manifestPath = Directory.GetFiles(root, "*.json").Single();
            var beforeFailedCommit = File.ReadAllBytes(manifestPath);

            var failingStore = new CitySessionBindingStore(root, new FailingAtomicWriter());
            Assert.That(() => failingStore.Relink(key, replacement, CityFixture("seed-minus-1.city.json")),
                Throws.TypeOf<CitySessionBindingException>().With.Property(nameof(CitySessionBindingException.Code))
                    .EqualTo("city.binding.commit-failed"));
            Assert.That(File.ReadAllBytes(manifestPath), Is.EqualTo(beforeFailedCommit));
            Assert.That(store.Find(key), Is.EqualTo(first));

            var relinked = store.Relink(key, replacement, CityFixture("seed-minus-1.city.json"));
            Assert.That(relinked.DocumentId, Is.EqualTo(replacement.Document.DocumentId));
            Assert.That(relinked.CanonicalResultSha256, Is.EqualTo(replacement.ResultSha256));
            Assert.That(() => store.Link(key, previous, sourcePath),
                Throws.TypeOf<CitySessionBindingException>().With.Property(nameof(CitySessionBindingException.Code))
                    .EqualTo("city.binding.already-linked"));
        }
        finally
        {
            DeleteRoot(root);
        }
    }

    [Test]
    public async Task LinkRejectsInvalidCityAndStaleCrossRunContextBeforeWriting()
    {
        var root = CreateRoot();
        try
        {
            var invalidPath = Path.Combine(root, "invalid.city.json");
            await File.WriteAllBytesAsync(invalidPath, [0xff, 0xfe]);
            var key = Key();
            var store = new CitySessionBindingStore(Path.Combine(root, "bindings"));
            var service = new CitySessionBindingService(new CityDocumentReader(), store);
            var current = new CityLiveContext(key, null);

            Assert.That(async () => await service.LinkFileAsync(key, invalidPath, CityBindingWriteMode.Link,
                    () => current), Throws.TypeOf<CityViewerOpenException>());
            Assert.That(store.Find(key), Is.Null);

            var stale = new CityLiveContext(key with { RunId = "run:33333333333333333333333333333333" }, null);
            Assert.That(async () => await service.LinkFileAsync(key, CityFixture("seed-0.city.json"),
                    CityBindingWriteMode.Link, () => stale),
                Throws.TypeOf<CitySessionBindingException>().With.Property(nameof(CitySessionBindingException.Code))
                    .EqualTo("city.binding.stale-session"));
            Assert.That(store.Find(key), Is.Null);
        }
        finally
        {
            DeleteRoot(root);
        }
    }

    [Test]
    public async Task OpeningLinkedFileRejectsChangedCanonicalDocumentAndAllowsNullP8Association()
    {
        var root = CreateRoot();
        try
        {
            var key = Key();
            var sourcePath = Path.Combine(root, "current.city.json");
            await File.WriteAllBytesAsync(sourcePath, File.ReadAllBytes(CityFixture("seed-0.city.json")));
            var store = new CitySessionBindingStore(Path.Combine(root, "bindings"));
            var service = new CitySessionBindingService(new CityDocumentReader(), store);
            var current = new CityLiveContext(key, null);
            var linked = await service.LinkFileAsync(key, sourcePath, CityBindingWriteMode.Link, () => current);
            Assert.That(linked.Association.IsUnplaced, Is.True);
            Assert.That(linked.Association.P8LocationId, Is.Null);

            await File.WriteAllBytesAsync(sourcePath, File.ReadAllBytes(CityFixture("seed-minus-1.city.json")));
            Assert.That(async () => await service.OpenLinkedFileAsync(key, () => current),
                Throws.TypeOf<CitySessionBindingException>().With.Property(nameof(CitySessionBindingException.Code))
                    .EqualTo("city.binding.document-changed"));
            Assert.That(store.Find(key)!.DocumentId, Is.EqualTo(linked.Binding.DocumentId));

            var relinked = await service.LinkFileAsync(key, sourcePath, CityBindingWriteMode.Relink, () => current);
            Assert.That(relinked.Binding.DocumentId, Is.Not.EqualTo(linked.Binding.DocumentId));
            var reopened = await service.OpenLinkedFileAsync(key, () => current);
            Assert.That(reopened.Binding, Is.EqualTo(relinked.Binding));
            Assert.That(reopened.Association.IsUnplaced, Is.True);
        }
        finally
        {
            DeleteRoot(root);
        }
    }

    private sealed class FailingAtomicWriter : ICityBindingAtomicWriter
    {
        public void WriteAtomically(string path, byte[] contents) => throw new IOException("controlled write failure");
    }
}
