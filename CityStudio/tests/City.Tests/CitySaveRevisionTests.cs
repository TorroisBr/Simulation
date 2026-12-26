using City.Core;
using City.ProjectFiles;
using NUnit.Framework;

namespace City.Tests;

public sealed class CitySaveRevisionTests
{
    [Test]
    public void Captured_revision_is_distinct_from_session_identity()
    {
        var city = CityGenerator.TryGenerate(0).Document!;
        var created = CityAuthoringCodec.TryCreateEmpty(city, AuthoringDocumentId.FromGuid(Guid.NewGuid()));
        Assert.That(created.Succeeded, Is.True);
        var snapshot = created.Snapshot!;
        var session = Guid.NewGuid();
        var captured = new CitySaveRevision(session, snapshot);
        Assert.That(captured.IsCurrentSession(session, snapshot), Is.True);
        Assert.That(captured.IsPersistedRevision(snapshot), Is.True);
        Assert.That(captured.IsCurrentSession(Guid.NewGuid(), snapshot), Is.False);
    }
}
