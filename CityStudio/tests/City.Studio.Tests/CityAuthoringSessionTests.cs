using City.Core;
using City.ProjectFiles;
using NUnit.Framework;

namespace City.Studio.Tests;

[Platform("Win")]
public sealed class CityAuthoringSessionTests
{
    [Test]
    public void Save_reopen_and_undo_preserve_the_base_and_dirty_revision()
    {
        using var scratch = new Scratch();
        using var session = new CitySession();
        Assert.That(session.Open(scratch.Path).Succeeded, Is.True);
        var initial = session.AuthoringPublication!;
        var baseBytes = File.ReadAllBytes(scratch.Path);
        var building = session.Current!.Document.Buildings[0];
        var edited = session.Apply(initial, (city, snapshot) =>
            CityAuthoringCommands.SetBuildingDetails(city, snapshot, building.Id, "Bakery", null));
        Assert.That(edited.Succeeded, Is.True);
        Assert.That(session.IsDirty, Is.True);
        Assert.That(session.SaveAuthoring(), Is.EqualTo(CityCompanionSaveOutcome.Saved));
        Assert.That(session.IsDirty, Is.False);
        Assert.That(File.ReadAllBytes(scratch.Path), Is.EqualTo(baseBytes));
        Assert.That(session.Open(scratch.Path).Succeeded, Is.True);
        var reopened = session.Authoring!;
        Assert.That(reopened.BuildingDetails.Single().Name, Is.EqualTo("Bakery"));
        var changed = session.Apply(session.AuthoringPublication!, (city, snapshot) =>
            CityAuthoringCommands.SetBuildingDetails(city, snapshot, building.Id, "Bakery 2", null));
        Assert.That(changed.Succeeded, Is.True);
        session.UndoAuthoring();
        Assert.That(session.Authoring, Is.SameAs(reopened));
        Assert.That(session.IsDirty, Is.False);
        session.RedoAuthoring();
        Assert.That(session.IsDirty, Is.True);
        Assert.That(session.Apply(initial, (_, _) => throw new AssertionException("Stale action executed")).Succeeded, Is.False);
    }

    [Test]
    public void Undo_and_redo_reject_callbacks_from_prior_publications()
    {
        using var scratch = new Scratch();
        using var session = new CitySession();
        Assert.That(session.Open(scratch.Path).Succeeded, Is.True);
        var a = session.AuthoringPublication!;
        var building = session.Current!.Document.Buildings[0].Id;
        Assert.That(session.Apply(a, (c, s) => CityAuthoringCommands.SetBuildingDetails(c, s, building, "Bakery", null)).Succeeded, Is.True);
        var b = session.AuthoringPublication!;
        session.UndoAuthoring();
        Assert.That(session.Authoring, Is.SameAs(a.Snapshot));
        Assert.That(session.AuthoringPublication, Is.Not.SameAs(a));
        Assert.That(session.Apply(a, (_, _) => throw new AssertionException("Stale A executed")).Succeeded, Is.False);
        session.RedoAuthoring();
        Assert.That(session.Authoring, Is.SameAs(b.Snapshot));
        Assert.That(session.Apply(b, (_, _) => throw new AssertionException("Stale B executed")).Succeeded, Is.False);
    }

    [Test]
    public void District_and_establishment_links_survive_save_and_reopen()
    {
        using var scratch = new Scratch();
        using var session = new CitySession();
        Assert.That(session.Open(scratch.Path).Succeeded, Is.True);
        var city = session.Current!.Document;
        var block = city.Blocks[0].Id;
        var building = city.Buildings[0].Id;
        var district = DistrictId.FromGuid(Guid.NewGuid());
        var membership = DistrictMembershipId.FromGuid(Guid.NewGuid());
        var establishment = EstablishmentId.FromGuid(Guid.NewGuid());
        var relation = OperatesAtId.FromGuid(Guid.NewGuid());
        Assert.That(session.Apply(session.AuthoringPublication!, (c, s) => CityAuthoringCommands.CreateDistrict(
            c, s, district, "Market", null, new[] { new InitialDistrictMembership(membership, block) })).Succeeded, Is.True);
        Assert.That(session.Apply(session.AuthoringPublication!, (c, s) => CityAuthoringCommands.CreateEstablishment(
            c, s, establishment, "Bakery", EstablishmentKind.Shop)).Succeeded, Is.True);
        Assert.That(session.Apply(session.AuthoringPublication!, (c, s) => CityAuthoringCommands.LinkEstablishmentToBuilding(
            c, s, relation, establishment, building)).Succeeded, Is.True);
        Assert.That(session.SaveAuthoring(), Is.EqualTo(CityCompanionSaveOutcome.Saved));
        Assert.That(session.Open(scratch.Path).Succeeded, Is.True);
        var reopened = session.Authoring!;
        Assert.That(reopened.DistrictMemberships.Single().Id, Is.EqualTo(membership));
        Assert.That(reopened.OperatesAt.Single().Id, Is.EqualTo(relation));
        Assert.That(reopened.OperatesAt.Single().BuildingId, Is.EqualTo(building));
        Assert.That(session.IsDirty, Is.False);
    }

    [Test]
    public void Conflict_and_failed_open_preserve_active_edits()
    {
        using var scratch = new Scratch();
        using var session = new CitySession();
        Assert.That(session.Open(scratch.Path).Succeeded, Is.True);
        var building = session.Current!.Document.Buildings[0];
        Assert.That(session.Apply(session.AuthoringPublication!, (city, snapshot) =>
            CityAuthoringCommands.SetBuildingDetails(city, snapshot, building.Id, "Bakery", null)).Succeeded, Is.True);
        var active = session.Authoring;
        var companion = System.IO.Path.Combine(scratch.Root, "town.city.authoring.json");
        File.WriteAllText(companion, "external");
        Assert.That(session.SaveAuthoring(), Is.EqualTo(CityCompanionSaveOutcome.Rejected));
        Assert.That(session.Open(System.IO.Path.Combine(scratch.Root, "missing.city.json")).Succeeded, Is.False);
        Assert.That(session.Authoring, Is.SameAs(active));
        Assert.That(session.IsDirty, Is.True);
        Assert.That(File.ReadAllText(companion), Is.EqualTo("external"));
    }

    private sealed class Scratch : IDisposable
    {
        internal string Root { get; } = Directory.CreateTempSubdirectory("city-session-").FullName;
        internal string Path => System.IO.Path.Combine(Root, "town.city.json");
        internal Scratch() => File.WriteAllBytes(Path, CityProjectCodec.TryEncode(CityGenerator.TryGenerate(0).Document).Bytes!);
        public void Dispose() => Directory.Delete(Root, recursive: true);
    }
}
