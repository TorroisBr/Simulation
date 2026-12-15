namespace WorldAtlas.Desktop.City;

internal sealed class CitySessionBindingService(CityDocumentReader reader, CitySessionBindingStore store)
{
    private readonly CityDocumentReader _reader = reader ?? throw new ArgumentNullException(nameof(reader));
    private readonly CitySessionBindingStore _store = store ?? throw new ArgumentNullException(nameof(store));

    public async Task<CityBindingOperationResult> LinkFileAsync(
        CityBindingKey expectedKey,
        string path,
        CityBindingWriteMode mode,
        Func<CityLiveContext?> currentContext,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(expectedKey);
        ArgumentNullException.ThrowIfNull(currentContext);
        if (mode is not CityBindingWriteMode.Link and not CityBindingWriteMode.Relink)
        {
            throw new ArgumentOutOfRangeException(nameof(mode));
        }

        var snapshot = await _reader.ReadFileAsync(path, cancellationToken).ConfigureAwait(true);
        cancellationToken.ThrowIfCancellationRequested();
        var current = RequireCurrentKey(expectedKey, currentContext);
        var binding = mode == CityBindingWriteMode.Link
            ? _store.Link(expectedKey, snapshot, path)
            : _store.Relink(expectedKey, snapshot, path);
        return new CityBindingOperationResult(snapshot, binding, ToAssociation(current));
    }

    public async Task<CityBindingOperationResult> OpenLinkedFileAsync(
        CityBindingKey expectedKey,
        Func<CityLiveContext?> currentContext,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(expectedKey);
        ArgumentNullException.ThrowIfNull(currentContext);
        var beforeRead = RequireCurrentKey(expectedKey, currentContext);
        var binding = _store.Find(expectedKey);
        if (binding is null)
        {
            throw new CitySessionBindingException("city.binding.not-linked", "The selected live City has no linked document.");
        }

        var snapshot = await _reader.ReadFileAsync(binding.SourcePath, cancellationToken).ConfigureAwait(true);
        cancellationToken.ThrowIfCancellationRequested();
        if (binding.SchemaVersion != global::City.Core.CityContract.SchemaVersion ||
            !StringComparer.Ordinal.Equals(binding.DocumentId, snapshot.Document.DocumentId) ||
            !StringComparer.Ordinal.Equals(binding.CanonicalResultSha256, snapshot.ResultSha256.ToLowerInvariant()))
        {
            throw new CitySessionBindingException("city.binding.document-changed",
                "The linked City document no longer matches its recorded canonical identity. Use explicit Relink to replace it.");
        }

        var current = RequireCurrentKey(expectedKey, currentContext);
        if (beforeRead.Key != current.Key)
        {
            throw new CitySessionBindingException("city.binding.stale-session", "The live City context changed while its document was being read.");
        }

        return new CityBindingOperationResult(snapshot, binding, ToAssociation(current));
    }

    private static CityLiveContext RequireCurrentKey(CityBindingKey expectedKey, Func<CityLiveContext?> currentContext)
    {
        var current = currentContext();
        if (current is null || current.Key != expectedKey)
        {
            throw new CitySessionBindingException("city.binding.stale-session",
                "The selected City or its paused World/Run context changed before the document action completed.");
        }

        return current;
    }

    private static CityDocumentAssociation ToAssociation(CityLiveContext context) =>
        new(context.Key.WorldId, context.Key.RunId, context.Key.CityId, context.P8LocationId);
}
