using City.Core;
using City.ProjectFiles;
using NUnit.Framework;

namespace City.Tests;

[TestFixture]
public sealed class CityV1ReferenceCaptureTests
{
    private const string OutputDirectoryVariable = "CITY_V1_REFERENCE_OUTPUT";

    [TestCase(21, "seed-21.city.json")]
    [TestCase(42, "seed-42.city.json")]
    public void Capture_baseline_city_v1_reference_bytes(long seed, string fileName)
    {
        var outputDirectory = Environment.GetEnvironmentVariable(OutputDirectoryVariable);
        Assert.That(outputDirectory, Is.Not.Null.And.Not.Empty, $"{OutputDirectoryVariable} must point to a fresh capture directory.");

        var fullOutputDirectory = Path.GetFullPath(outputDirectory!);
        Assert.That(Directory.Exists(fullOutputDirectory), Is.True, "The workflow must create the output directory before test launch.");

        var generated = CityGenerator.TryGenerate(seed);
        Assert.That(generated.Succeeded, Is.True, generated.Error?.Message);
        Assert.That(generated.DrawCount, Is.EqualTo(76));

        var encoded = CityProjectCodec.TryEncode(generated.Document);
        Assert.That(encoded.Succeeded, Is.True, encoded.Error?.Message);
        var bytes = encoded.Bytes;
        Assert.That(bytes, Is.Not.Null);

        var outputPath = Path.Combine(fullOutputDirectory, fileName);
        using var output = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough);
        output.Write(bytes!, 0, bytes!.Length);
        output.Flush(flushToDisk: true);
    }
}
