using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

/// <summary>Canonical, versioned identity of one validated local topology graph.</summary>
public sealed class LocalTopologyStamp
{
    private readonly byte[] canonicalBytes;

    public byte[] CanonicalBytes => (byte[])canonicalBytes.Clone();
    public string Digest { get; }

    internal LocalTopologyStamp(byte[] canonicalBytes, string digest)
    {
        this.canonicalBytes = (byte[])canonicalBytes.Clone();
        Digest = digest;
    }
}

/// <summary>
/// CW-2 topology stamp v1. This encoding is intentionally separate from diagnostic
/// and legacy world-state serialization.
/// </summary>
public static class LocalTopologyStampEncoder
{
    public const ushort CurrentVersion = 1;
    private static readonly byte[] Prefix = { 0x53, 0x49, 0x4d, 0x4c, 0x54, 0x4f, 0x50, 0x00 };
    private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);

    public static bool TryEncode(
        LocalTopologyRuntime topology,
        string siteInstanceId,
        string definitionId,
        string registeredLocationId,
        out LocalTopologyStamp stamp,
        out string diagnostic)
    {
        stamp = null;
        diagnostic = null;
        if (topology == null || string.IsNullOrWhiteSpace(siteInstanceId)
            || string.IsNullOrWhiteSpace(definitionId) || string.IsNullOrWhiteSpace(registeredLocationId))
            return Fail("The stamp requires a topology and all three non-empty site owner fields.", out diagnostic);
        LocalTopologySemanticOwnerReference semanticOwner = topology.Owner?.SemanticOwner;
        if (semanticOwner == null
            || !string.Equals(semanticOwner.SiteInstanceId, siteInstanceId, StringComparison.Ordinal)
            || !string.Equals(semanticOwner.DefinitionId, definitionId, StringComparison.Ordinal)
            || !string.Equals(semanticOwner.LocationId?.Value, registeredLocationId, StringComparison.Ordinal))
            return Fail("The stamp header must match the topology's exact semantic site, definition, and registered Location owner.", out diagnostic);
        if (!topology.TryValidate(out diagnostic)) return false;

        List<LocalPlaceRuntime> places = new List<LocalPlaceRuntime>(topology.Places);
        List<LocalTopologyConnectionRuntime> connections = new List<LocalTopologyConnectionRuntime>(topology.Connections);
        Dictionary<LocalPlaceRuntime, string> semanticIdsByPlace = new Dictionary<LocalPlaceRuntime, string>();
        HashSet<string> allSemanticIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (LocalPlaceRuntime place in places)
        {
            if (place == null || string.IsNullOrWhiteSpace(place.SemanticId)
                || !allSemanticIds.Add(place.SemanticId))
                return Fail("Every place requires one unique non-empty semantic ID.", out diagnostic);
            semanticIdsByPlace.Add(place, place.SemanticId);
            if (!ValidOptionalTypeId(place.TypeDefinitionId))
                return Fail("A place contains an invalid optional type definition ID.", out diagnostic);
        }
        foreach (LocalTopologyConnectionRuntime connection in connections)
        {
            if (connection == null || string.IsNullOrWhiteSpace(connection.SemanticId)
                || !allSemanticIds.Add(connection.SemanticId)
                || !semanticIdsByPlace.ContainsKey(connection.Origin)
                || !semanticIdsByPlace.ContainsKey(connection.Destination)
                || connection.Origin == connection.Destination
                || !LocalTopologyConnectionRuntime.IsValidTraversalCost(connection.TraversalCost)
                || !ValidOptionalTypeId(connection.TypeDefinitionId))
                return Fail("A connection contains a duplicate/invalid ID, endpoint, cost, or optional type ID.", out diagnostic);
        }
        foreach (LocalPlaceRuntime place in places)
        {
            if (place.Parent != null && !semanticIdsByPlace.ContainsKey(place.Parent))
                return Fail("A place parent is not part of the stamped topology.", out diagnostic);
            HashSet<LocalPlaceRuntime> ancestors = new HashSet<LocalPlaceRuntime>();
            for (LocalPlaceRuntime cursor = place; cursor != null; cursor = cursor.Parent)
                if (!ancestors.Add(cursor)) return Fail("The place hierarchy contains a cycle.", out diagnostic);
        }
        foreach (LocalPlaceRuntime entryPoint in topology.EntryPoints)
            if (!semanticIdsByPlace.ContainsKey(entryPoint))
                return Fail("An entry point is not part of the stamped topology.", out diagnostic);

        places.Sort((left, right) => StringComparer.Ordinal.Compare(left.SemanticId, right.SemanticId));
        connections.Sort((left, right) => StringComparer.Ordinal.Compare(left.SemanticId, right.SemanticId));
        try
        {
            using (MemoryStream stream = new MemoryStream())
            {
                stream.Write(Prefix, 0, Prefix.Length);
                WriteUInt16BigEndian(stream, CurrentVersion);
                WriteFramedString(stream, siteInstanceId, required: true);
                WriteFramedString(stream, definitionId, required: true);
                WriteFramedString(stream, registeredLocationId, required: true);
                WriteUInt32BigEndian(stream, checked((uint)places.Count));
                foreach (LocalPlaceRuntime place in places)
                {
                    stream.WriteByte(0x50);
                    WriteFramedString(stream, place.SemanticId, required: true);
                    WriteFramedString(stream, place.TypeDefinitionId, required: false);
                    WriteFramedString(stream, place.Parent == null ? string.Empty : place.Parent.SemanticId, required: false);
                    stream.WriteByte(ContainsReference(topology.EntryPoints, place) ? (byte)1 : (byte)0);
                }
                WriteUInt32BigEndian(stream, checked((uint)connections.Count));
                foreach (LocalTopologyConnectionRuntime connection in connections)
                {
                    stream.WriteByte(0x43);
                    WriteFramedString(stream, connection.SemanticId, required: true);
                    WriteFramedString(stream, connection.Origin.SemanticId, required: true);
                    WriteFramedString(stream, connection.Destination.SemanticId, required: true);
                    WriteUInt32BigEndian(stream, unchecked((uint)BitConverter.SingleToInt32Bits(connection.TraversalCost)));
                    WriteFramedString(stream, connection.TypeDefinitionId, required: false);
                }
                byte[] bytes = stream.ToArray();
                using (SHA256 sha = SHA256.Create())
                    stamp = new LocalTopologyStamp(bytes, "sha256:" + ToLowerHex(sha.ComputeHash(bytes)));
                return true;
            }
        }
        catch (Exception exception) when (exception is EncoderFallbackException
            || exception is OverflowException || exception is ArgumentException)
        {
            return Fail("The topology stamp contains malformed text or an overflowing field length.", out diagnostic);
        }
    }

    private static bool ValidOptionalTypeId(string value) =>
        string.IsNullOrEmpty(value) || !string.IsNullOrWhiteSpace(value);

    private static bool ContainsReference(IReadOnlyList<LocalPlaceRuntime> places, LocalPlaceRuntime target)
    {
        foreach (LocalPlaceRuntime place in places)
            if (ReferenceEquals(place, target)) return true;
        return false;
    }

    private static void WriteFramedString(Stream stream, string value, bool required)
    {
        string text = value ?? string.Empty;
        if (required && string.IsNullOrWhiteSpace(text)) throw new ArgumentException("Required stamp string is empty.");
        byte[] bytes = StrictUtf8.GetBytes(text);
        WriteUInt32BigEndian(stream, checked((uint)bytes.Length));
        stream.Write(bytes, 0, bytes.Length);
    }

    private static void WriteUInt16BigEndian(Stream stream, ushort value)
    {
        stream.WriteByte((byte)(value >> 8));
        stream.WriteByte((byte)value);
    }

    private static void WriteUInt32BigEndian(Stream stream, uint value)
    {
        stream.WriteByte((byte)(value >> 24));
        stream.WriteByte((byte)(value >> 16));
        stream.WriteByte((byte)(value >> 8));
        stream.WriteByte((byte)value);
    }

    private static string ToLowerHex(byte[] bytes)
    {
        const string digits = "0123456789abcdef";
        StringBuilder result = new StringBuilder(bytes.Length * 2);
        foreach (byte value in bytes)
        {
            result.Append(digits[value >> 4]);
            result.Append(digits[value & 0x0f]);
        }
        return result.ToString();
    }

    private static bool Fail(string message, out string diagnostic)
    {
        diagnostic = message;
        return false;
    }
}
