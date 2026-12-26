using Avalonia.Headless.NUnit;
using City.Core;
using City.ProjectFiles;
using NUnit.Framework;

namespace City.Studio.Tests;

[TestFixture]
public sealed class CityParcelPreviewTests
{
    [AvaloniaTest]
    public void Moving_one_edge_is_ephemeral_and_reports_related_impacts()
    {
        var generated = CityGenerator.TryGenerate(0);
        var encoded = CityProjectCodec.TryEncode(generated.Document!);
        var snapshot = new CitySnapshot(generated.Document!, encoded.ResultSha256!);
        var lot = snapshot.Document.Lots[0];
        Assert.That(CityParcelPreviewFactory.TryCreate(snapshot, lot, CityParcelEdge.Left, lot.Rect.XMin + 100, out var preview), Is.True);
        Assert.That(preview!.Candidate.YMin, Is.EqualTo(lot.Rect.YMin));
        Assert.That(preview.Candidate.XMax, Is.EqualTo(lot.Rect.XMax));
        Assert.That(preview.Snapshot, Is.SameAs(snapshot));
        Assert.That(CityProjectCodec.TryEncode(snapshot.Document).Bytes, Is.EqualTo(encoded.Bytes));
    }

    [Test]
    public void Degenerate_or_out_of_domain_edge_is_rejected()
    {
        var generated = CityGenerator.TryGenerate(0);
        var snapshot = new CitySnapshot(generated.Document!, CityProjectCodec.TryEncode(generated.Document!).ResultSha256!);
        var lot = snapshot.Document.Lots[0];
        Assert.That(CityParcelPreviewFactory.TryCreate(snapshot, lot, CityParcelEdge.Left, lot.Rect.XMax, out _), Is.False);
        Assert.That(CityParcelPreviewFactory.TryCreate(snapshot, lot, CityParcelEdge.Left, long.MinValue, out _), Is.False);
    }
}
