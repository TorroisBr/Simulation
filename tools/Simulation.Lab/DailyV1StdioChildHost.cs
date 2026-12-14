using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Threading;

/// <summary>
/// Fixed, local Windows x64 child process for the reviewed Daily-v1 stdio
/// protocol. All Core creation, advance, capture, and disposal stays on the
/// synchronous entry thread.
/// </summary>
internal static class DailyV1StdioChildHost
{
    private const int MaximumHeaderBytes = 1024;
    private const int MaximumBodyBytes = 4 * 1024 * 1024;
    private const int ErrorFileExists = 80;
    private const int ErrorAlreadyExists = 183;
    private const uint InvalidFileAttributes = 0xFFFFFFFF;
    private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);
    private static readonly string[] RequestPropertyNames =
    {
        "version", "id", "operation", "runId", "absoluteDay", "completedSequence"
    };

#if !NET10_0
    internal static int Run(Stream input, Stream output, TextWriter diagnostics) =>
        Run(input, output, diagnostics, new DailyV1Net8StdioRuntimeAdapter(),
            emitAdvanceFailureDiagnostics: false,
            emitFailureStageDiagnostics: false);
#endif

    internal static int Run(
        Stream input,
        Stream output,
        TextWriter diagnostics,
        IDailyV1StdioRuntimeAdapter runtimeAdapter)
        => Run(input, output, diagnostics, runtimeAdapter,
            emitAdvanceFailureDiagnostics: false,
            emitFailureStageDiagnostics: false);

    // The separate net10 NoSave executable is the only production caller of
    // this opt-in. The test assembly exercises it through InternalsVisibleTo.
    internal static int RunNet10NoSaveGenesis(
        Stream input,
        Stream output,
        TextWriter diagnostics,
        IDailyV1StdioRuntimeAdapter runtimeAdapter) =>
        Run(input, output, diagnostics, runtimeAdapter,
            emitAdvanceFailureDiagnostics: true,
            emitFailureStageDiagnostics: true);

    private static int Run(
        Stream input,
        Stream output,
        TextWriter diagnostics,
        IDailyV1StdioRuntimeAdapter runtimeAdapter,
        bool emitAdvanceFailureDiagnostics,
        bool emitFailureStageDiagnostics)
    {
        if (input == null) throw new ArgumentNullException(nameof(input));
        if (output == null) throw new ArgumentNullException(nameof(output));
        if (runtimeAdapter == null) throw new ArgumentNullException(nameof(runtimeAdapter));
        diagnostics = diagnostics ?? TextWriter.Null;
        int ownerThreadId = Thread.CurrentThread.ManagedThreadId;
        var state = new SessionState(ownerThreadId);
        int exitCode = 1;

        try
        {
            exitCode = RunRequestLoop(state, input, output, diagnostics, runtimeAdapter,
                emitAdvanceFailureDiagnostics, emitFailureStageDiagnostics);
        }
        catch (Exception)
        {
            WriteDiagnostic(diagnostics, "stdio-child-fault");
            exitCode = 1;
        }
        finally
        {
            try
            {
                ReleaseOwnedResources(state);
            }
            catch (Exception)
            {
                WriteDiagnostic(diagnostics, "stdio-child-cleanup-failed");
                exitCode = 1;
            }
        }

        return exitCode;
    }

    private static int RunRequestLoop(
        SessionState state,
        Stream input,
        Stream output,
        TextWriter diagnostics,
        IDailyV1StdioRuntimeAdapter runtimeAdapter,
        bool emitAdvanceFailureDiagnostics,
        bool emitFailureStageDiagnostics)
    {
        while (true)
        {
            EnsureOwnerThread(state);
            if (!TryReadRequest(input, out Request request, out long? readableId, out bool cleanEof))
            {
                if (cleanEof)
                    return 0;
                if (readableId.HasValue)
                    return Terminate(state, output, readableId.Value, "protocol-rejected", 2);
                return 2;
            }

            if (state.RequestIdsExhausted || request.Id != state.NextRequestId)
                return Terminate(state, output, request.Id, "protocol-rejected", 2);
            if (request.Id == long.MaxValue)
                state.RequestIdsExhausted = true;
            else
                state.NextRequestId = request.Id + 1L;

            if (!state.Started)
            {
                if (!string.Equals(request.Operation, "start", StringComparison.Ordinal)
                    || request.RunId != null || request.AbsoluteDay.HasValue
                    || request.CompletedSequence.HasValue)
                    return Terminate(state, output, request.Id, "protocol-rejected", 2);

                if (!TryStart(state, diagnostics, runtimeAdapter))
                    return Terminate(state, output, request.Id, "start-rejected", 1);

                if (!TryAdvanceAndPublish(state, output, request.Id, 1L, 1L,
                        diagnostics, emitAdvanceFailureDiagnostics,
                        emitFailureStageDiagnostics, out int startExitCode))
                    return startExitCode;
                continue;
            }

            if (!string.Equals(request.Operation, "advance-one-day", StringComparison.Ordinal)
                && !string.Equals(request.Operation, "stop", StringComparison.Ordinal))
                return Terminate(state, output, request.Id, "protocol-rejected", 2);

            if (!ValidRunId(request.RunId)
                || !string.Equals(request.RunId, state.RunId, StringComparison.Ordinal)
                || !request.AbsoluteDay.HasValue
                || !request.CompletedSequence.HasValue
                || request.AbsoluteDay.Value != state.LastAbsoluteDay
                || request.CompletedSequence.Value != state.LastCompletedSequence)
                return Terminate(state, output, request.Id, "protocol-rejected", 2);

            if (string.Equals(request.Operation, "stop", StringComparison.Ordinal))
                return Terminate(state, output, request.Id, "stopped", 0);

            if (state.LastAbsoluteDay == long.MaxValue
                || state.LastCompletedSequence == long.MaxValue
                || state.NextObservationIndex == long.MaxValue)
                return Terminate(state, output, request.Id,
                    "rejected-before-advance", 1);

            if (!TryAdvanceAndPublish(state, output, request.Id,
                    state.LastAbsoluteDay + 1L, state.LastCompletedSequence + 1L,
                    diagnostics, emitAdvanceFailureDiagnostics,
                    emitFailureStageDiagnostics, out int advanceExitCode))
                return advanceExitCode;
        }
    }

    private static bool TryStart(
        SessionState state,
        TextWriter diagnostics,
        IDailyV1StdioRuntimeAdapter runtimeAdapter)
    {
        EnsureOwnerThread(state);
        object preparation;
        try
        {
            if (!runtimeAdapter.TryPrepare(out preparation, out string prepareFailure))
            {
                WriteDiagnostic(diagnostics, prepareFailure ?? "stdio-host-start-rejected");
                return false;
            }
        }
        catch (Exception)
        {
            WriteDiagnostic(diagnostics, "stdio-core-start-failed");
            return false;
        }

        if (!TryCreatePrivateScratchRoot(out DailyV1PrivateScratchRoot scratchRoot, out string scratchFailure))
        {
            WriteDiagnostic(diagnostics, "stdio-private-scratch-rejected-" + scratchFailure);
            return false;
        }
        state.ScratchRoot = scratchRoot;

        DailyV1StdioRuntimeBinding binding = null;
        try
        {
            if (!runtimeAdapter.TryStart(state.ScratchRoot, preparation,
                    out binding, out string diagnosticCode)
                || binding == null)
            {
                binding?.Dispose();
                WriteDiagnostic(diagnostics, diagnosticCode ?? "stdio-host-start-rejected");
                return false;
            }
        }
        catch (Exception)
        {
            binding?.Dispose();
            WriteDiagnostic(diagnostics, "stdio-core-start-failed");
            return false;
        }
        state.Run = binding;
        state.BuildDigest = binding.BuildDigest;

        state.RunId = "run:" + DailyV1ObservationCommand.NewNonzeroGuid();
        state.Started = true;
        return true;
    }

    private static bool TryAdvanceAndPublish(
        SessionState state,
        Stream output,
        long responseId,
        long expectedDay,
        long expectedSequence,
        TextWriter diagnostics,
        bool emitAdvanceFailureDiagnostics,
        bool emitFailureStageDiagnostics,
        out int exitCode)
    {
        EnsureOwnerThread(state);
        DailyV1LabObservationAdvanceResult result;
        try
        {
            result = state.Run.AdvanceAndObserve();
        }
        catch (Exception)
        {
            exitCode = Terminate(state, output, responseId,
                "advanced-observation-unavailable", 1);
            return false;
        }

        string status = DispositionStatus(result);
        if (result == null || result.Disposition != DailyV1LabObservationDisposition.Captured)
        {
            if (emitAdvanceFailureDiagnostics && result != null
                && result.Disposition == DailyV1LabObservationDisposition.AdvanceUnsuccessful)
                WriteAdvanceFailureDiagnostic(
                    diagnostics, result, emitFailureStageDiagnostics);
            exitCode = Terminate(state, output, responseId, status, 1);
            return false;
        }

        if (!DailyV1ObservationCommand.TryGetExpectedCut(result, expectedDay,
                expectedSequence, out DailyV1AtlasObservation observation, out _)
            || observation == null)
        {
            exitCode = Terminate(state, output, responseId,
                "advanced-observation-unavailable", 1);
            return false;
        }

        byte[] body;
        if (state.Run.ObservationProfile == DailyV1StdioObservationProfile.DailyV1
            && result.ConnectedWorldSnapshot == null)
        {
            var envelope = new DailyV1ObservationEnvelope(
                observation,
                state.RunId,
                state.NextObservationIndex,
                state.PreviousDigest,
                state.BuildDigest);
            if (!DailyV1ObservationV1Encoder.TryEncode(envelope, out body, out _))
            {
                exitCode = Terminate(state, output, responseId,
                    "advanced-observation-unavailable", 1);
                return false;
            }
        }
        else if (state.Run.ObservationProfile == DailyV1StdioObservationProfile.ConnectedWorldV1
            && result.ConnectedWorldSnapshot != null)
        {
            var envelope = new ConnectedWorldObservationEnvelope(
                new ConnectedWorldAtlasObservation(observation, result.ConnectedWorldSnapshot),
                state.RunId,
                state.NextObservationIndex,
                state.PreviousDigest,
                state.BuildDigest);
            if (!ConnectedWorldObservationV1Encoder.TryEncode(envelope, out body, out _))
            {
                exitCode = Terminate(state, output, responseId,
                    "advanced-observation-unavailable", 1);
                return false;
            }
        }
        else
        {
            exitCode = Terminate(state, output, responseId,
                "advanced-observation-unavailable", 1);
            return false;
        }

        if (body == null || body.Length == 0 || body.Length > MaximumBodyBytes)
        {
            exitCode = Terminate(state, output, responseId,
                "advanced-observation-unavailable", 1);
            return false;
        }

        WriteResponse(output, responseId, "captured", body);
        state.LastAbsoluteDay = observation.AbsoluteDay;
        state.LastCompletedSequence = observation.CompletedSequence;
        state.PreviousDigest = ComputeSha256(body);
        state.NextObservationIndex++;
        exitCode = 0;
        return true;
    }

    private static int Terminate(
        SessionState state,
        Stream output,
        long responseId,
        string status,
        int terminalExitCode)
    {
        ReleaseOwnedResources(state);
        WriteResponse(output, responseId, status, Array.Empty<byte>());
        return terminalExitCode;
    }

    private static void ReleaseOwnedResources(SessionState state)
    {
        EnsureOwnerThread(state);
        if (state.Run != null)
        {
            state.Run.Dispose();
            state.Run = null;
        }

        if (state.ScratchRoot != null)
        {
#if NET10_0
            bool released = state.ScratchRoot.TryDeleteOwnedEmpty();
            state.ScratchRoot.Dispose();
            state.ScratchRoot = null;
#else
            bool released = TryDeletePrivateScratchRoot(state.ScratchRoot.RootPath);
            state.ScratchRoot.Dispose();
            state.ScratchRoot = null;
#endif
            if (!released)
                throw new IOException("The child could not release its private root.");
        }
    }

    private static bool TryCreatePrivateScratchRoot(
        out DailyV1PrivateScratchRoot root, out string failure)
    {
        root = null;
#if NET10_0
        string configuredTemp = Environment.GetEnvironmentVariable("TEMP");
        string parent = Path.GetFullPath(string.IsNullOrWhiteSpace(configuredTemp)
            ? Path.GetTempPath() : configuredTemp);
        return DailyV1PrivateScratchRoot.TryCreateOwned(parent, out root, out failure);
#else
        if (!TryCreatePrivateScratchRootPath(out string legacyRoot, out failure))
            return false;
        root = DailyV1PrivateScratchRoot.FromLegacyPath(legacyRoot);
        return true;
#endif
    }

#if !NET10_0
    private static bool TryCreatePrivateScratchRootPath(out string root, out string failure)
    {
        root = null;
        failure = "platform";
        string candidate = null;
        bool createdCandidate = false;
        try
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                return false;
            failure = "parent-path";
#if NET10_0
            string configuredTemp = Environment.GetEnvironmentVariable("TEMP");
            string parent = Path.GetFullPath(string.IsNullOrWhiteSpace(configuredTemp)
                ? Path.GetTempPath() : configuredTemp);
#else
            string parent = Path.GetFullPath(Path.GetTempPath());
#endif
            failure = "parent-unavailable-or-unsafe";
#if NET10_0
            if (parent.StartsWith(@"\\", StringComparison.Ordinal))
            {
                failure = "parent-unc";
                return false;
            }
            if (!Directory.Exists(parent))
            {
#if NET10_0
                uint attributes = GetFileAttributesW(parent);
                if (attributes == InvalidFileAttributes)
                {
                    int win32Error = Marshal.GetLastWin32Error();
                    failure = win32Error == 5 ? "parent-access-denied"
                        : win32Error == 2 || win32Error == 3 ? "parent-missing"
                        : "parent-unavailable-" + win32Error.ToString(CultureInfo.InvariantCulture);
                }
                else
                {
                    failure = "parent-not-directory";
                }
#else
                failure = "parent-missing";
#endif
                return false;
            }
            if (HasReparsePointAncestor(parent))
            {
                failure = "parent-reparse";
                return false;
            }
            if (!IsLocalDrive(parent))
            {
                failure = "parent-not-local";
                return false;
            }
#else
            if (parent.StartsWith(@"\\", StringComparison.Ordinal)
                || !Directory.Exists(parent)
                || HasReparsePointAncestor(parent)
                || !IsLocalDrive(parent))
                return false;
#endif

            failure = "identity-unavailable";
            using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
            {
                SecurityIdentifier sid = identity?.User;
                if (sid == null) return false;

                for (int attempt = 0; attempt < 8; attempt++)
                {
                    failure = "candidate-check";
                    candidate = Path.Combine(parent,
                        "simulation-lab-stdio-" + DailyV1ObservationCommand.NewNonzeroGuid());
                    if (Directory.Exists(candidate) || File.Exists(candidate))
                        continue;

                    failure = "create";
#if NET10_0
                    if (!CreateDirectoryW(candidate, IntPtr.Zero))
                    {
                        int error = Marshal.GetLastWin32Error();
                        if (error == ErrorAlreadyExists || error == ErrorFileExists)
                            continue;
                        if (error == 5)
                            throw new UnauthorizedAccessException(
                                "The private scratch directory could not be created.");
                        throw new IOException(
                            "The private scratch directory could not be created (Win32 "
                            + error.ToString(CultureInfo.InvariantCulture) + ").");
                    }
#else
                    Directory.CreateDirectory(candidate);
#endif
                    createdCandidate = true;
                    DirectoryInfo info = new DirectoryInfo(candidate);
                    failure = "candidate-validation";
                    if (IsReparsePoint(candidate)
                        || Directory.GetFileSystemEntries(candidate).Length != 0)
                        return false;

                    failure = "acl-policy";
                    var security = new DirectorySecurity();
                    failure = "owner-check";
                    DirectorySecurity existing = FileSystemAclExtensions.GetAccessControl(info);
                    if (existing.GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier existingOwner
                        || !existingOwner.Equals(sid))
                        return false;
                    failure = "acl-protection";
                    security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
                    failure = "acl-rule";
                    security.AddAccessRule(new FileSystemAccessRule(
                        sid,
                        FileSystemRights.FullControl,
                        InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                        PropagationFlags.None,
                        AccessControlType.Allow));
                    failure = "acl-write";
                    FileSystemAclExtensions.SetAccessControl(info, security);

                    failure = "acl-verify";
                    DirectorySecurity verified = FileSystemAclExtensions.GetAccessControl(info);
                    AuthorizationRuleCollection rules = verified.GetAccessRules(
                        includeExplicit: true,
                        includeInherited: true,
                        targetType: typeof(SecurityIdentifier));
                    if (!verified.AreAccessRulesProtected
                        || verified.GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier actualOwner
                        || !actualOwner.Equals(sid)
                        || rules.Count != 1
                        || rules[0] is not FileSystemAccessRule access
                        || !access.IdentityReference.Equals(sid)
                        || access.AccessControlType != AccessControlType.Allow
                        || access.FileSystemRights != FileSystemRights.FullControl
                        || access.IsInherited
                        || access.InheritanceFlags
                            != (InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit)
                        || access.PropagationFlags != PropagationFlags.None
                        || Directory.GetFileSystemEntries(candidate).Length != 0)
                        return false;

                    root = candidate;
                    failure = null;
                    return true;
                }
            }
            failure = "candidate-collisions";
        }
        catch (Exception exception) when (exception is ArgumentException
            || exception is IOException || exception is UnauthorizedAccessException
            || exception is NotSupportedException || exception is SecurityException
            || exception is CryptographicException || exception is PlatformNotSupportedException)
        {
            string category = exception is UnauthorizedAccessException ? "denied"
                : exception is SecurityException ? "security"
                : exception is PlatformNotSupportedException ? "unsupported"
                : exception is IOException ? "io"
                : exception is ArgumentException ? "argument"
                : exception is CryptographicException ? "crypto" : "not-supported";
            failure += "-" + category;
        }
        finally
        {
            if (root == null && createdCandidate && candidate != null)
                TryDeletePrivateScratchRoot(candidate);
        }

        return false;
    }

#endif

#if !NET10_0
    private static bool TryDeletePrivateScratchRoot(string root)
    {
        try
        {
            string full = Path.GetFullPath(root);
            if (!Directory.Exists(full) || IsReparsePoint(full)
                || Directory.GetFileSystemEntries(full).Length != 0)
                return false;
            Directory.Delete(full, recursive: false);
            return !Directory.Exists(full);
        }
        catch (Exception exception) when (exception is ArgumentException
            || exception is IOException || exception is UnauthorizedAccessException
            || exception is NotSupportedException || exception is SecurityException)
        {
            return false;
        }
    }

#endif

    internal static bool HasReparsePointAncestor(string path)
    {
        string current = Path.GetFullPath(path);
        while (!string.IsNullOrEmpty(current))
        {
            if (IsReparsePoint(current))
                return true;

            string root = Path.GetPathRoot(current);
            if (string.Equals(current, root, StringComparison.OrdinalIgnoreCase))
                return false;

            string parent = Path.GetDirectoryName(current);
            if (string.IsNullOrEmpty(parent)
                || string.Equals(parent, current, StringComparison.OrdinalIgnoreCase))
                return false;
            current = parent;
        }

        return false;
    }

    private static bool IsLocalDrive(string path)
    {
        string root = Path.GetPathRoot(path);
        if (string.IsNullOrWhiteSpace(root)) return false;
        DriveInfo drive = new DriveInfo(root);
        return drive.IsReady && drive.DriveType != DriveType.Network;
    }

    private static bool IsReparsePoint(string path) =>
        (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true,
        EntryPoint = "CreateDirectoryW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateDirectoryW(string path, IntPtr securityAttributes);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true,
        EntryPoint = "GetFileAttributesW")]
    private static extern uint GetFileAttributesW(string path);

    private static bool TryReadRequest(
        Stream input,
        out Request request,
        out long? readableId,
        out bool cleanEof)
    {
        request = null;
        readableId = null;
        cleanEof = false;

        byte[] prefix = new byte[8];
        int prefixRead = ReadExactly(input, prefix, 0, prefix.Length, allowEofAtStart: true);
        if (prefixRead == 0)
        {
            cleanEof = true;
            return false;
        }
        if (prefixRead != prefix.Length)
            return false;

        uint headerLength = ReadUInt32BigEndian(prefix, 0);
        uint bodyLength = ReadUInt32BigEndian(prefix, 4);
        if (headerLength == 0 || headerLength > MaximumHeaderBytes
            || bodyLength > MaximumBodyBytes)
            return false;

        byte[] header = new byte[(int)headerLength];
        if (ReadExactly(input, header, 0, header.Length, allowEofAtStart: false) != header.Length)
            return false;

        bool validHeader = TryParseHeader(header, out Request parsed, out readableId);
        if (bodyLength != 0)
        {
            byte[] body = new byte[(int)bodyLength];
            if (ReadExactly(input, body, 0, body.Length, allowEofAtStart: false) != body.Length)
                return false;
            return false;
        }

        if (!validHeader) return false;
        request = parsed;
        return true;
    }

    private static bool TryParseHeader(byte[] bytes, out Request request, out long? readableId)
    {
        request = null;
        readableId = null;
        if (bytes == null || bytes.Length == 0 || bytes.Length > MaximumHeaderBytes)
            return false;

        bool hasForbiddenLineBreak = bytes.Any(value => value == 0x0A || value == 0x0D);
        try
        {
            using (JsonDocument document = JsonDocument.Parse(bytes,
                new JsonDocumentOptions
                {
                    AllowTrailingCommas = false,
                    CommentHandling = JsonCommentHandling.Disallow,
                    MaxDepth = 2
                }))
            {
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                    return false;

                var values = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
                bool duplicate = false;
                bool duplicateId = false;
                foreach (JsonProperty property in document.RootElement.EnumerateObject())
                {
                    if (!values.TryAdd(property.Name, property.Value))
                    {
                        duplicate = true;
                        if (string.Equals(property.Name, "id", StringComparison.Ordinal))
                            duplicateId = true;
                    }
                }

                if (!duplicateId && values.TryGetValue("id", out JsonElement idElement)
                    && TryReadPositiveInt64(idElement, out long candidateId))
                    readableId = candidateId;

                if (duplicate || hasForbiddenLineBreak
                    || values.Count != RequestPropertyNames.Length
                    || RequestPropertyNames.Any(name => !values.ContainsKey(name)))
                    return false;

                if (values["version"].ValueKind != JsonValueKind.Number
                    || !string.Equals(values["version"].GetRawText(), "1", StringComparison.Ordinal)
                    || !readableId.HasValue
                    || values["operation"].ValueKind != JsonValueKind.String)
                    return false;

                string operation = values["operation"].GetString();
                if (string.IsNullOrEmpty(operation)) return false;

                if (!TryReadNullableString(values["runId"], out string runId)
                    || !TryReadNullablePositiveInt64(values["absoluteDay"], out long? absoluteDay)
                    || !TryReadNullablePositiveInt64(values["completedSequence"], out long? sequence))
                    return false;

                request = new Request(readableId.Value, operation, runId, absoluteDay, sequence);
                return true;
            }
        }
        catch (Exception exception) when (exception is JsonException
            || exception is DecoderFallbackException || exception is ArgumentException)
        {
            return false;
        }
    }

    private static bool TryReadNullableString(JsonElement element, out string value)
    {
        value = null;
        if (element.ValueKind == JsonValueKind.Null) return true;
        if (element.ValueKind != JsonValueKind.String) return false;
        value = element.GetString();
        return value != null;
    }

    private static bool TryReadNullablePositiveInt64(JsonElement element, out long? value)
    {
        value = null;
        if (element.ValueKind == JsonValueKind.Null) return true;
        if (!TryReadPositiveInt64(element, out long parsed)) return false;
        value = parsed;
        return true;
    }

    private static bool TryReadPositiveInt64(JsonElement element, out long value)
    {
        value = 0L;
        if (element.ValueKind != JsonValueKind.String) return false;
        string text = element.GetString();
        if (string.IsNullOrEmpty(text) || text[0] == '0') return false;
        for (int index = 0; index < text.Length; index++)
            if (text[index] < '0' || text[index] > '9') return false;
        return long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value)
            && value > 0L
            && string.Equals(value.ToString(CultureInfo.InvariantCulture), text,
                StringComparison.Ordinal);
    }

    private static bool ValidRunId(string value)
    {
        const string prefix = "run:";
        return value != null
            && value.StartsWith(prefix, StringComparison.Ordinal)
            && Guid.TryParseExact(value.Substring(prefix.Length), "N", out Guid parsed)
            && parsed != Guid.Empty
            && string.Equals(prefix + parsed.ToString("N").ToLowerInvariant(), value,
                StringComparison.Ordinal);
    }

    private static string DispositionStatus(DailyV1LabObservationAdvanceResult result)
    {
        if (result == null) return "advanced-observation-unavailable";
        switch (result.Disposition)
        {
            case DailyV1LabObservationDisposition.RejectedBeforeAdvance:
                return "rejected-before-advance";
            case DailyV1LabObservationDisposition.AdvanceUnsuccessful:
                return "advance-unsuccessful";
            case DailyV1LabObservationDisposition.AdvancedObservationUnavailable:
                return "advanced-observation-unavailable";
            case DailyV1LabObservationDisposition.Captured:
                return "captured";
            default:
                return "advanced-observation-unavailable";
        }
    }

    private static void WriteAdvanceFailureDiagnostic(
        TextWriter diagnostics,
        DailyV1LabObservationAdvanceResult result,
        bool includeFailureStage)
    {
        string diagnosticCode = Enum.IsDefined(typeof(DailyV1LabObservationDiagnosticCode),
                result.DiagnosticCode)
            ? result.DiagnosticCode.ToString()
            : "Unknown";
        string advanceFailure = result.AdvanceFailure.HasValue
            && Enum.IsDefined(typeof(SimulationRuntimeAdvanceFailure), result.AdvanceFailure.Value)
            ? result.AdvanceFailure.Value.ToString()
            : "Unknown";
        string message = "stdio-advance-failure-v1 diagnostic="
            + diagnosticCode + " advanceFailure=" + advanceFailure;
        if (includeFailureStage)
        {
            DailyV1RuntimeAdvanceFailureTrace trace = result.FailureTrace;
            string failureStage = trace.IsKnown
                ? trace.Phase.ToString() + "." + trace.Origin.ToString()
                : "Unknown.Unknown";
            message += " failureStage=" + failureStage;
        }
        WriteDiagnostic(diagnostics, message);
    }

    private static void WriteResponse(Stream output, long id, string status, byte[] body)
    {
        body = body ?? Array.Empty<byte>();
        if (id <= 0L || body.Length > MaximumBodyBytes
            || (!string.Equals(status, "captured", StringComparison.Ordinal) && body.Length != 0))
            throw new InvalidDataException("The child response is outside the v1 frame contract.");

        string headerText = "{\"version\":1,\"id\":\""
            + id.ToString(CultureInfo.InvariantCulture)
            + "\",\"status\":\"" + status + "\"}";
        byte[] header = StrictUtf8.GetBytes(headerText);
        if (header.Length == 0 || header.Length > MaximumHeaderBytes)
            throw new InvalidDataException("The child response header exceeds the v1 frame bound.");

        byte[] frame = new byte[checked(8 + header.Length + body.Length)];
        WriteUInt32BigEndian(frame, 0, (uint)header.Length);
        WriteUInt32BigEndian(frame, 4, (uint)body.Length);
        Buffer.BlockCopy(header, 0, frame, 8, header.Length);
        if (body.Length != 0)
            Buffer.BlockCopy(body, 0, frame, 8 + header.Length, body.Length);
        output.Write(frame, 0, frame.Length);
        output.Flush();
    }

    private static int ReadExactly(Stream stream, byte[] buffer, int offset, int count,
        bool allowEofAtStart)
    {
        int total = 0;
        while (total < count)
        {
            int read = stream.Read(buffer, offset + total, count - total);
            if (read == 0)
                return total == 0 && allowEofAtStart ? 0 : total;
            total += read;
        }
        return total;
    }

    private static uint ReadUInt32BigEndian(byte[] value, int offset) =>
        ((uint)value[offset] << 24)
        | ((uint)value[offset + 1] << 16)
        | ((uint)value[offset + 2] << 8)
        | value[offset + 3];

    private static void WriteUInt32BigEndian(byte[] target, int offset, uint value)
    {
        target[offset] = (byte)(value >> 24);
        target[offset + 1] = (byte)(value >> 16);
        target[offset + 2] = (byte)(value >> 8);
        target[offset + 3] = (byte)value;
    }

    private static string ComputeSha256(byte[] bytes)
    {
        using (SHA256 sha = SHA256.Create())
            return DailyV1ObservationBuildIdentity.ToLowerHex(sha.ComputeHash(bytes));
    }

    private static void EnsureOwnerThread(SessionState state)
    {
        if (state == null || state.OwnerThreadId != Thread.CurrentThread.ManagedThreadId)
            throw new InvalidOperationException("The stdio child left its synchronous owner thread.");
    }

    private static void WriteDiagnostic(TextWriter diagnostics, string value)
    {
        try
        {
            diagnostics.WriteLine(value);
            diagnostics.Flush();
        }
        catch (Exception)
        {
            // A diagnostic pipe is not a second response channel.
        }
    }

    private sealed class SessionState
    {
        internal SessionState(int ownerThreadId) => OwnerThreadId = ownerThreadId;

        internal int OwnerThreadId { get; }
        internal DailyV1StdioRuntimeBinding Run { get; set; }
        internal DailyV1PrivateScratchRoot ScratchRoot { get; set; }
        internal string RunId { get; set; }
        internal string BuildDigest { get; set; }
        internal long LastAbsoluteDay { get; set; }
        internal long LastCompletedSequence { get; set; }
        internal long NextObservationIndex { get; set; }
        internal long NextRequestId { get; set; } = 1L;
        internal bool RequestIdsExhausted { get; set; }
        internal bool Started { get; set; }
        internal string PreviousDigest { get; set; }
    }

    private sealed class Request
    {
        internal Request(long id, string operation, string runId,
            long? absoluteDay, long? completedSequence)
        {
            Id = id;
            Operation = operation;
            RunId = runId;
            AbsoluteDay = absoluteDay;
            CompletedSequence = completedSequence;
        }

        internal long Id { get; }
        internal string Operation { get; }
        internal string RunId { get; }
        internal long? AbsoluteDay { get; }
        internal long? CompletedSequence { get; }
    }
}
