using System.Globalization;
using City.Core;
using City.ProjectFiles;
using Simulation.Ui.Viewport;

namespace City.Studio;

public sealed class CitySnapshot
{
    internal CitySnapshot(CityDocument document, string resultSha256)
    {
        Document = document;
        ResultSha256 = resultSha256;
    }

    public CityDocument Document { get; }
    public string ResultSha256 { get; }
}

public sealed class CityActionResult
{
    internal CityActionResult(CityDiagnostic? error, bool committed = false)
    {
        Error = error;
        Committed = committed;
    }

    public CityDiagnostic? Error { get; }
    public bool Succeeded => Error is null;
    public bool Committed { get; }

    internal static CityActionResult Success(bool committed = false) => new(null, committed);
    internal static CityActionResult Failure(CityDiagnostic error, bool committed = false) => new(error, committed);
}

/// <summary>Publishes complete immutable City snapshots; failed actions leave the current view state intact.</summary>
public sealed class CitySession
{
    public CitySnapshot? Current { get; private set; }
    public ViewportTransform? Camera { get; private set; }
    public string? SelectionId { get; private set; }

    public CityActionResult Generate(string? seedText)
    {
        if (!TryParseCanonicalSeed(seedText, out var seed))
        {
            return CityActionResult.Failure(new CityDiagnostic("city.invalid-input", "/seed", "Enter a canonical signed decimal Int64 seed."));
        }

        var generated = CityGenerator.TryGenerate(seed);
        if (!generated.Succeeded)
        {
            return CityActionResult.Failure(generated.Error!);
        }

        var encoded = CityProjectCodec.TryEncode(generated.Document);
        if (!encoded.Succeeded)
        {
            return CityActionResult.Failure(encoded.Error!);
        }

        Publish(new CitySnapshot(generated.Document!, encoded.ResultSha256!));
        return CityActionResult.Success();
    }

    /// <summary>Recreates the current document from its recorded origin and verifies its canonical result digest.</summary>
    public CityActionResult Regenerate()
    {
        if (Current is null)
        {
            return CityActionResult.Failure(new CityDiagnostic("city.invalid-input", "/city", "Open or generate a City project before verifying its origin."));
        }

        var source = Current;
        var validation = CityValidator.Validate(source.Document);
        if (!validation.Succeeded)
        {
            return CityActionResult.Failure(validation.Error!);
        }

        var candidate = CityGenerator.TryGenerate(source.Document.Origin!.Seed);
        if (!candidate.Succeeded)
        {
            return CityActionResult.Failure(candidate.Error!);
        }

        var encoded = CityProjectCodec.TryEncode(candidate.Document);
        if (!encoded.Succeeded)
        {
            return CityActionResult.Failure(encoded.Error!);
        }

        if (!StringComparer.Ordinal.Equals(encoded.ResultSha256, source.ResultSha256))
        {
            return CityActionResult.Failure(new CityDiagnostic(
                "city.regeneration-mismatch",
                "/resultSha256",
                "The recorded generator inputs do not reproduce the opened City result."));
        }

        return CityActionResult.Success();
    }

    public CityActionResult Open(string path)
    {
        var opened = CityProjectCodec.TryRead(path);
        if (!opened.Succeeded)
        {
            return CityActionResult.Failure(opened.Error!);
        }

        Publish(new CitySnapshot(opened.Document!, opened.ResultSha256!));
        return CityActionResult.Success();
    }

    public CityActionResult Save(string path, bool replaceConfirmed)
    {
        if (Current is null)
        {
            return CityActionResult.Failure(new CityDiagnostic("city.invalid-input", "/city", "Generate or open a City project before saving."));
        }

        var saved = CityProjectCodec.TrySave(path, Current.Document, replaceConfirmed);
        return saved.Succeeded
            ? CityActionResult.Success(committed: true)
            : CityActionResult.Failure(saved.Error!, saved.Committed);
    }

    public void SetCamera(ViewportTransform camera) => Camera = camera;

    public void Select(string? id)
    {
        if (id is null || Current is null || CitySelection.Find(Current.Document, id) is null)
        {
            SelectionId = null;
            return;
        }

        SelectionId = id;
    }

    private void Publish(CitySnapshot snapshot)
    {
        Current = snapshot;
        Camera = null;
        SelectionId = null;
    }

    private static bool TryParseCanonicalSeed(string? text, out long seed)
    {
        seed = 0;
        return !string.IsNullOrEmpty(text) &&
               long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out seed) &&
               StringComparer.Ordinal.Equals(seed.ToString(CultureInfo.InvariantCulture), text);
    }
}
