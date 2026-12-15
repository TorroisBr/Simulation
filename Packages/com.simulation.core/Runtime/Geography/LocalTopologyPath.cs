using System;
using System.Collections.Generic;

public sealed class LocalTopologyPath
{
    private readonly string startLocalPlaceRuntimeId;
    private readonly string destinationLocalPlaceRuntimeId;
    private readonly IReadOnlyList<string> localPlaceRuntimeIds;
    private readonly IReadOnlyList<string> localConnectionRuntimeIds;
    private readonly float totalCost;

    public string StartLocalPlaceRuntimeId => startLocalPlaceRuntimeId;
    public string DestinationLocalPlaceRuntimeId => destinationLocalPlaceRuntimeId;
    public IReadOnlyList<string> LocalPlaceRuntimeIds => localPlaceRuntimeIds;
    public IReadOnlyList<string> LocalConnectionRuntimeIds => localConnectionRuntimeIds;
    public float TotalCost => totalCost;

    public LocalTopologyPath(
        string startLocalPlaceRuntimeId,
        string destinationLocalPlaceRuntimeId,
        IEnumerable<string> localPlaceRuntimeIds,
        IEnumerable<string> localConnectionRuntimeIds,
        float totalCost)
    {
        if (string.IsNullOrWhiteSpace(startLocalPlaceRuntimeId) == true)
        {
            throw new ArgumentException("Local topology paths require a start LocalPlace RuntimeId.", nameof(startLocalPlaceRuntimeId));
        }

        if (string.IsNullOrWhiteSpace(destinationLocalPlaceRuntimeId) == true)
        {
            throw new ArgumentException("Local topology paths require a destination LocalPlace RuntimeId.", nameof(destinationLocalPlaceRuntimeId));
        }

        if (localPlaceRuntimeIds == null)
        {
            throw new ArgumentNullException(nameof(localPlaceRuntimeIds));
        }

        if (localConnectionRuntimeIds == null)
        {
            throw new ArgumentNullException(nameof(localConnectionRuntimeIds));
        }

        if (totalCost < 0f || float.IsNaN(totalCost) == true || float.IsInfinity(totalCost) == true)
        {
            throw new ArgumentOutOfRangeException(nameof(totalCost));
        }

        List<string> placeIds = new List<string>(localPlaceRuntimeIds);
        List<string> connectionIds = new List<string>(localConnectionRuntimeIds);

        if (placeIds.Count == 0
            || string.Equals(placeIds[0], startLocalPlaceRuntimeId, StringComparison.Ordinal) == false
            || string.Equals(placeIds[placeIds.Count - 1], destinationLocalPlaceRuntimeId, StringComparison.Ordinal) == false
            || connectionIds.Count != Math.Max(0, placeIds.Count - 1))
        {
            throw new ArgumentException("Local topology path node and connection sequences are inconsistent.");
        }

        this.startLocalPlaceRuntimeId = startLocalPlaceRuntimeId;
        this.destinationLocalPlaceRuntimeId = destinationLocalPlaceRuntimeId;
        this.localPlaceRuntimeIds = placeIds.AsReadOnly();
        this.localConnectionRuntimeIds = connectionIds.AsReadOnly();
        this.totalCost = totalCost;
    }
}
