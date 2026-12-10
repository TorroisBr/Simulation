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

/// <summary>Publishes immutable City snapshots and owns snapshot-bound Studio interaction state.</summary>
public sealed class CitySession
{
    private readonly List<CitySelectionItem> _navigationTrail = new();
    private CityNavigation? _navigation;

    public CitySnapshot? Current { get; private set; }
    public ViewportTransform? Camera { get; private set; }
    public CitySelectionItem? Selection { get; private set; }
    public string? SelectionId => Selection?.Id;
    public IReadOnlyList<CitySelectionItem> NavigationTrail => _navigationTrail.ToArray();

    internal IReadOnlyList<CityNavigationLink> GetRelatedLinks(CitySnapshot expectedSnapshot, CitySelectionItem source) =>
        ReferenceEquals(expectedSnapshot, Current) && _navigation is not null
            ? _navigation.GetLinks(source)
            : Array.Empty<CityNavigationLink>();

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

    public bool SetCamera(CitySnapshot expectedSnapshot, ViewportTransform camera)
    {
        if (!ReferenceEquals(expectedSnapshot, Current)) return false;
        Camera = camera;
        return true;
    }

    public CityActionResult Select(CitySnapshot expectedSnapshot, CitySelectionItem? item)
    {
        if (!ReferenceEquals(expectedSnapshot, Current))
        {
            return CityActionResult.Failure(new CityDiagnostic("city.stale-action", "/selection", "This action belongs to a City document that is no longer open."));
        }

        if (item is null)
        {
            Selection = null;
            _navigationTrail.Clear();
            return CityActionResult.Success();
        }

        if (!TryResolve(expectedSnapshot, item, out var resolved))
        {
            return CityActionResult.Failure(new CityDiagnostic("city.element-not-found", "/selection", "The selected element is not present in the open City document."));
        }

        Selection = resolved;
        _navigationTrail.Clear();
        _navigationTrail.Add(resolved);
        return CityActionResult.Success();
    }

    public CityActionResult Navigate(CitySnapshot expectedSnapshot, CitySelectionItem target)
    {
        if (!ReferenceEquals(expectedSnapshot, Current) || !ReferenceEquals(target.Snapshot, expectedSnapshot))
        {
            return CityActionResult.Failure(new CityDiagnostic("city.stale-action", "/navigation", "This navigation link belongs to a City document that is no longer open."));
        }

        if (Selection is null || !ReferenceEquals(Selection.Snapshot, expectedSnapshot) ||
            !GetRelatedLinks(expectedSnapshot, Selection).Any(link =>
                link.Target.Kind == target.Kind && StringComparer.Ordinal.Equals(link.Target.Id, target.Id)))
        {
            return CityActionResult.Failure(new CityDiagnostic("city.relationship-not-found", "/navigation", "That related element is not linked from the current selection."));
        }

        if (!TryResolve(expectedSnapshot, target, out var resolved))
        {
            return CityActionResult.Failure(new CityDiagnostic("city.element-not-found", "/navigation", "The related element is not present in the open City document."));
        }

        Selection = resolved;
        _navigationTrail.Add(resolved);
        return CityActionResult.Success();
    }

    public CityActionResult Back(CitySnapshot expectedSnapshot)
    {
        if (!ReferenceEquals(expectedSnapshot, Current))
        {
            return CityActionResult.Failure(new CityDiagnostic("city.stale-action", "/navigation", "This history action belongs to a City document that is no longer open."));
        }

        if (_navigationTrail.Count < 2)
        {
            return CityActionResult.Failure(new CityDiagnostic("city.no-navigation-history", "/navigation", "There is no earlier City element in the navigation trail."));
        }

        var previous = _navigationTrail[^2];
        if (!TryResolve(expectedSnapshot, previous, out var resolved))
        {
            return CityActionResult.Failure(new CityDiagnostic("city.element-not-found", "/navigation", "The earlier element can no longer be resolved in the open City document."));
        }

        _navigationTrail.RemoveAt(_navigationTrail.Count - 1);
        _navigationTrail[^1] = resolved;
        Selection = resolved;
        return CityActionResult.Success();
    }

    public CityActionResult NavigateToTrail(CitySnapshot expectedSnapshot, int index, CitySelectionItem displayedEntry)
    {
        if (!ReferenceEquals(expectedSnapshot, Current) || !ReferenceEquals(displayedEntry.Snapshot, expectedSnapshot))
        {
            return CityActionResult.Failure(new CityDiagnostic("city.stale-action", "/navigation", "This breadcrumb belongs to a City document that is no longer open."));
        }

        if (index < 0 || index >= _navigationTrail.Count)
        {
            return CityActionResult.Failure(new CityDiagnostic("city.invalid-input", "/navigation", "The selected breadcrumb is not available."));
        }

        var entry = _navigationTrail[index];
        if (entry.Kind != displayedEntry.Kind || !StringComparer.Ordinal.Equals(entry.Id, displayedEntry.Id))
        {
            return CityActionResult.Failure(new CityDiagnostic("city.stale-action", "/navigation", "This breadcrumb no longer points to the element displayed when it was created."));
        }

        if (!TryResolve(expectedSnapshot, entry, out var resolved))
        {
            return CityActionResult.Failure(new CityDiagnostic("city.element-not-found", "/navigation", "The breadcrumb element can no longer be resolved."));
        }

        _navigationTrail.RemoveRange(index + 1, _navigationTrail.Count - index - 1);
        _navigationTrail[index] = resolved;
        Selection = resolved;
        return CityActionResult.Success();
    }

    private static bool TryResolve(CitySnapshot snapshot, CitySelectionItem item, out CitySelectionItem resolved)
    {
        resolved = null!;
        if (!ReferenceEquals(item.Snapshot, snapshot)) return false;
        var found = CitySelection.Find(snapshot, item.Kind, item.Id);
        if (found is null) return false;
        resolved = found;
        return true;
    }

    private void Publish(CitySnapshot snapshot)
    {
        Current = snapshot;
        _navigation = new CityNavigation(snapshot);
        Camera = null;
        Selection = null;
        _navigationTrail.Clear();
    }

    private static bool TryParseCanonicalSeed(string? text, out long seed)
    {
        seed = 0;
        return !string.IsNullOrEmpty(text) &&
               long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out seed) &&
               StringComparer.Ordinal.Equals(seed.ToString(CultureInfo.InvariantCulture), text);
    }
}
