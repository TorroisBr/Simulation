using City.Core;
using City.ProjectFiles;
using NUnit.Framework;

namespace City.Tests;

[Platform("Win")]
public sealed class CityCompanionStoreTests
{
    [Test]
    public void First_and_second_save_preserve_base_and_reopen_the_exact_companion()
    {
        using var scratch = new ScratchCity();
        byte[] expected;
        using (var store = new CityCompanionStore(scratch.BasePath))
        {
            var first = CityAuthoringCodec.TryCreateEmpty(store.Base, AuthoringDocumentId.FromGuid(Guid.NewGuid())).Snapshot!;
            var firstResult = store.Save(new CitySaveRevision(store.SessionId, first));
            Assert.That(firstResult, Is.EqualTo(CityCompanionSaveOutcome.Saved), store.LastError?.ToString());
            var building = store.Base.Buildings[0];
            var second = CityAuthoringCommands.SetBuildingDetails(store.Base, first, building.Id, "Bakery", null).Snapshot!;
            expected = CityAuthoringCodec.TryEncode(second).Bytes!;
            Assert.That(store.Save(new CitySaveRevision(store.SessionId, second)), Is.EqualTo(CityCompanionSaveOutcome.Saved));
            Assert.That(store.PersistedRevision, Is.SameAs(second));
        }

        Assert.That(File.ReadAllBytes(scratch.BasePath), Is.EqualTo(scratch.BaseBytes));
        Assert.That(File.ReadAllBytes(scratch.CompanionPath), Is.EqualTo(expected));
        Assert.That(Directory.EnumerateFiles(scratch.Root).Count(), Is.EqualTo(2));
        using var reopened = new CityCompanionStore(scratch.BasePath);
        Assert.That(reopened.PersistedRevision, Is.Not.Null);
        Assert.That(CityAuthoringCodec.TryEncode(reopened.PersistedRevision).Bytes, Is.EqualTo(expected));
    }

    [Test]
    public async Task Earlier_save_cannot_overwrite_a_later_completed_save()
    {
        using var scratch = new ScratchCity();
        using var store = new CityCompanionStore(scratch.BasePath);
        var first = CityAuthoringCodec.TryCreateEmpty(store.Base, AuthoringDocumentId.FromGuid(Guid.NewGuid())).Snapshot!;
        var second = CityAuthoringCommands.SetBuildingDetails(store.Base, first, store.Base.Buildings[0].Id, "Bakery", null).Snapshot!;
        using var admitted = new ManualResetEventSlim();
        using var resume = new ManualResetEventSlim();
        var earlier = Task.Run(() => store.Save(new CitySaveRevision(store.SessionId, first), snapshot =>
        {
            admitted.Set();
            if (!resume.Wait(TimeSpan.FromSeconds(30))) throw new TimeoutException();
            return CityAuthoringCodec.TryEncode(snapshot);
        }));
        try
        {
            Assert.That(admitted.Wait(TimeSpan.FromSeconds(30)), Is.True);
            Assert.That(store.Save(new CitySaveRevision(store.SessionId, second)), Is.EqualTo(CityCompanionSaveOutcome.Saved));
        }
        finally { resume.Set(); }
        Assert.That(await earlier, Is.EqualTo(CityCompanionSaveOutcome.Rejected));
        Assert.That(store.PersistedRevision, Is.SameAs(second));
        Assert.That(File.ReadAllBytes(scratch.CompanionPath), Is.EqualTo(CityAuthoringCodec.TryEncode(second).Bytes));
    }

    [Test]
    public void Unexpected_destination_remains_untouched()
    {
        using var scratch = new ScratchCity();
        using var store = new CityCompanionStore(scratch.BasePath);
        var revision = CityAuthoringCodec.TryCreateEmpty(store.Base, AuthoringDocumentId.FromGuid(Guid.NewGuid())).Snapshot!;
        File.WriteAllText(scratch.CompanionPath, "another writer");
        Assert.That(store.Save(new CitySaveRevision(store.SessionId, revision)), Is.EqualTo(CityCompanionSaveOutcome.Rejected));
        Assert.That(File.ReadAllText(scratch.CompanionPath), Is.EqualTo("another writer"));
        Assert.That(store.PersistedRevision, Is.Null);
    }

    [Test]
    public void Interrupted_save_requires_explicit_recovery_into_an_absent_name()
    {
        using var scratch = new ScratchCity();
        byte[] expected;
        using (var store = new CityCompanionStore(scratch.BasePath))
        {
            var snapshot = CityAuthoringCodec.TryCreateEmpty(store.Base, AuthoringDocumentId.FromGuid(Guid.NewGuid())).Snapshot!;
            expected = CityAuthoringCodec.TryEncode(snapshot).Bytes!;
        }
        var recovery = Path.Combine(scratch.Root, ".town.city.authoring.json.city2-recovery-" + Guid.NewGuid().ToString("N"));
        File.WriteAllBytes(recovery, expected);
        using var reopened = new CityCompanionStore(scratch.BasePath);
        Assert.That(reopened.RecoveryRequired, Is.True);
        Assert.That(reopened.PersistedRevision, Is.Null);
        File.WriteAllText(scratch.CompanionPath, "unexpected");
        Assert.That(reopened.RestoreInterruptedSave(), Is.EqualTo(CityCompanionSaveOutcome.RecoveryRequired));
        Assert.That(File.ReadAllBytes(recovery), Is.EqualTo(expected));
        Assert.That(File.ReadAllText(scratch.CompanionPath), Is.EqualTo("unexpected"));
        File.Delete(scratch.CompanionPath);
        Assert.That(reopened.RestoreInterruptedSave(), Is.EqualTo(CityCompanionSaveOutcome.Saved));
        Assert.That(reopened.RecoveryRequired, Is.False);
        Assert.That(File.Exists(recovery), Is.False);
        Assert.That(File.ReadAllBytes(scratch.CompanionPath), Is.EqualTo(expected));
    }

    private sealed class ScratchCity : IDisposable
    {
        internal string Root { get; } = Directory.CreateTempSubdirectory("city-persistence-").FullName;
        internal string BasePath => Path.Combine(Root, "town.city.json");
        internal string CompanionPath => Path.Combine(Root, "town.city.authoring.json");
        internal byte[] BaseBytes { get; } = CityProjectCodec.TryEncode(CityGenerator.TryGenerate(0).Document).Bytes!;
        internal ScratchCity() => File.WriteAllBytes(BasePath, BaseBytes);
        public void Dispose() => Directory.Delete(Root, recursive: true);
    }
}
