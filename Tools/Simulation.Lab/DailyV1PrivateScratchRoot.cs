using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;

/// <summary>
/// Host-owned capability for one private scratch directory. The held directory
/// handle prevents leaf replacement; file identity checks bind Core admission
/// and cleanup to the same object created by this process.
/// </summary>
#if NET10_0
internal sealed class DailyV1PrivateScratchRoot : IDisposable, IDailyV1NoSaveGenesisScratchRootLease
#else
internal sealed class DailyV1PrivateScratchRoot : IDisposable
#endif
{
    private const uint DeleteAccess = 0x00010000;
    private const uint ReadAttributes = 0x00000080;
    private const uint ListDirectory = 0x00000001;
    private const uint AddSubdirectory = 0x00000004;
    private const uint Synchronize = 0x00100000;
    private const uint ShareRead = 0x00000001;
    private const uint ShareWrite = 0x00000002;
    private const uint ShareDelete = 0x00000004;
    private const uint OpenExisting = 3;
    private const uint FileFlagOpenReparsePoint = 0x00200000;
    private const uint FileFlagBackupSemantics = 0x02000000;
    private const uint FileAttributeDirectory = 0x00000010;
    private const uint FileAttributeReparsePoint = 0x00000400;
    private const int StatusObjectNameCollision = unchecked((int)0xC0000035);
    private const int ErrorAlreadyExists = 183;
    private const uint ObjectCaseInsensitive = 0x00000040;
    private const uint FileOpen = 1;
    private const uint FileCreate = 2;
    private const uint FileDirectoryFile = 0x00000001;
    private const uint FileSynchronousIoNonAlert = 0x00000020;
    private const uint FileOpenReparsePoint = 0x00200000;
    private const int FileDispositionInfo = 4;
    private const int SddlRevision1 = 1;

    private enum DirectoryChainShareMode
    {
        LegacyReadWrite,
        VerifiedScratchParentLeafDelete
    }

    private SafeFileHandle ownedHandle;
    private SafeFileHandle parentHandle;
    private readonly DirectoryIdentity ownedIdentity;
    private readonly string approvedParent;
    private readonly DirectoryIdentity parentIdentity;
    private readonly SecurityIdentifier ownerSid;
    private readonly List<SafeFileHandle> approvedParentAncestorHandles;
    private readonly bool ownsCreatedDirectory;

    private DailyV1PrivateScratchRoot(string rootPath)
    {
        RootPath = rootPath;
    }

    private DailyV1PrivateScratchRoot(
        string rootPath,
        string parentPath,
        SafeFileHandle ownedHandle,
        DirectoryIdentity ownedIdentity,
        SafeFileHandle parentHandle,
        DirectoryIdentity parentIdentity,
        SecurityIdentifier ownerSid,
        List<SafeFileHandle> approvedParentAncestorHandles)
    {
        RootPath = rootPath;
        approvedParent = parentPath;
        this.ownedHandle = ownedHandle;
        this.ownedIdentity = ownedIdentity;
        this.parentHandle = parentHandle;
        this.parentIdentity = parentIdentity;
        this.ownerSid = ownerSid;
        this.approvedParentAncestorHandles = approvedParentAncestorHandles;
        ownsCreatedDirectory = true;
    }

    internal string RootPath { get; }

    internal static DailyV1PrivateScratchRoot FromLegacyPath(string rootPath) =>
        new DailyV1PrivateScratchRoot(rootPath);

    internal static bool TryCreateOwned(
        string approvedTempParentPath,
        out DailyV1PrivateScratchRoot root,
        out string failure) =>
        TryCreateOwnedCore(
            approvedTempParentPath, false, DirectoryChainShareMode.LegacyReadWrite,
            0, 0, out root, out failure);

    internal static bool TryCreateOwned(
        string approvedTempParentPath,
        uint expectedParentVolumeSerial,
        ulong expectedParentFileIndex,
        out DailyV1PrivateScratchRoot root,
        out string failure) =>
        TryCreateOwnedCore(
            approvedTempParentPath, true, DirectoryChainShareMode.VerifiedScratchParentLeafDelete,
            expectedParentVolumeSerial, expectedParentFileIndex, out root, out failure);

    private static bool TryCreateOwnedCore(
        string approvedTempParentPath,
        bool requireExpectedParentIdentity,
        DirectoryChainShareMode chainShareMode,
        uint expectedParentVolumeSerial,
        ulong expectedParentFileIndex,
        out DailyV1PrivateScratchRoot root,
        out string failure)
    {
        root = null;
        failure = "parent-policy";
        string tempParent = null;
        try
        {
            if (!OperatingSystem.IsWindows())
                return false;

            tempParent = Path.GetFullPath(approvedTempParentPath ?? string.Empty);
            string volumeRoot = Path.GetPathRoot(tempParent);
            if (string.IsNullOrWhiteSpace(tempParent) || string.IsNullOrWhiteSpace(volumeRoot)
                || tempParent.StartsWith("\\\\", StringComparison.Ordinal)
                || string.Equals(
                    tempParent.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                    volumeRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                    StringComparison.OrdinalIgnoreCase)
                || !IsLocalFixedPath(tempParent))
                return false;

            using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
            {
                SecurityIdentifier sid = identity?.User;
                if (sid == null) return false;

                failure = "temp-parent-owner";
                DirectorySecurity tempAcl = FileSystemAclExtensions.GetAccessControl(
                    new DirectoryInfo(tempParent));
                if (tempAcl.GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier tempOwner
                    || !tempOwner.Equals(sid))
                    return false;

                failure = "temp-parent-handle";
                using (DirectoryHandleChain tempParentChain = TryOpenDirectoryChain(tempParent, chainShareMode))
                {
                    if (tempParentChain == null) return false;
                    SafeFileHandle tempParentHandle = tempParentChain.Leaf;
                    if (tempParentHandle == null || tempParentHandle.IsInvalid
                        || !TryReadIdentity(tempParentHandle, out DirectoryIdentity tempParentId,
                            out uint tempParentAttributes)
                        || (tempParentAttributes & FileAttributeDirectory) == 0
                        || (tempParentAttributes & FileAttributeReparsePoint) != 0
                        || !PathMatchesIdentity(tempParent, tempParentId))
                        return false;

                    if (requireExpectedParentIdentity
                        && !tempParentId.Equals(new DirectoryIdentity(
                            expectedParentVolumeSerial, expectedParentFileIndex)))
                    {
                        failure = "temp-parent-identity-mismatch";
                        return false;
                    }

                    tempAcl = FileSystemAclExtensions.GetAccessControl(new DirectoryInfo(tempParent));
                    if (tempAcl.GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier openedTempOwner
                        || !openedTempOwner.Equals(sid))
                        return false;

                    for (int attempt = 0; attempt < 8; attempt++)
                    {
                        string privateParentName = "simulation-lab-stdio-parent-" + Guid.NewGuid().ToString("N");
                        string privateParent = Path.Combine(tempParent, privateParentName);
                        SafeFileHandle parentHandle = null;
                        SafeFileHandle rootHandle = null;
                        bool privateParentCreated = false;
                        bool rootCreated = false;
                        bool rootIdentityKnown = false;
                        string candidate = null;
                        DirectoryIdentity parentId = default;
                        DirectoryIdentity rootId = default;
                        try
                        {
                            failure = "private-parent-create";
                            if (!TryCreateSecureDirectoryRelative(
                                    tempParentHandle, privateParentName, sid,
                                    out parentHandle, out int createError,
                                    out string createOperation, out int createNtStatus))
                            {
                                if (createError == ErrorAlreadyExists || createError == 80) continue;
                                failure = CreateSecureDirectoryFailure(
                                    "private-parent-create", createOperation,
                                    createError, createNtStatus);
                                return false;
                            }
                            privateParentCreated = true;

                            failure = "private-parent-identity";
                            if (!TryReadIdentity(parentHandle, out parentId, out uint parentAttributes)
                                || (parentAttributes & FileAttributeDirectory) == 0
                                || (parentAttributes & FileAttributeReparsePoint) != 0
                                || !PathMatchesIdentity(privateParent, parentId)
                                || !HasOwnerOnlyAcl(privateParent, sid))
                                return false;

                            string rootName = "simulation-lab-stdio-" + Guid.NewGuid().ToString("N");
                            candidate = Path.Combine(privateParent, rootName);
                            failure = "scratch-create";
                            if (!TryCreateSecureDirectoryRelative(
                                    parentHandle, rootName, sid, out rootHandle, out createError,
                                    out createOperation, out createNtStatus))
                            {
                                if (createError == ErrorAlreadyExists || createError == 80) continue;
                                failure = CreateSecureDirectoryFailure(
                                    "scratch-create", createOperation,
                                    createError, createNtStatus);
                                return false;
                            }
                            rootCreated = true;

                            failure = "scratch-identity";
                            if (!TryReadIdentity(rootHandle, out rootId, out uint rootAttributes)
                                || (rootAttributes & FileAttributeDirectory) == 0
                                || (rootAttributes & FileAttributeReparsePoint) != 0
                                || !PathMatchesIdentity(candidate, rootId)
                                || !HasOwnerOnlyAcl(candidate, sid))
                                return false;
                            rootIdentityKnown = true;

                            var capability = new DailyV1PrivateScratchRoot(
                                candidate, privateParent, rootHandle, rootId,
                                parentHandle, parentId, sid, tempParentChain.Detach());
                            rootHandle = null;
                            parentHandle = null;

                            failure = "directory-ownership";
                            if (!capability.TryGetOwnedEmptyRoot(out _))
                            {
                                capability.TryDeleteOwnedEmpty();
                                capability.Dispose();
                                return false;
                            }

                            root = capability;
                            failure = null;
                            return true;
                        }
                        finally
                        {
                            bool rootDeleted = !rootCreated;
                            if (rootHandle != null)
                            {
                                if (rootCreated && rootIdentityKnown)
                                    rootDeleted = TryDeleteOwnedEmptyDirectory(
                                        candidate, rootHandle, rootId, sid);
                                rootHandle.Dispose();
                            }
                            if (parentHandle != null)
                            {
                                if (privateParentCreated && rootDeleted)
                                {
                                    TryDeleteOwnedEmptyDirectory(
                                        privateParent, parentHandle, parentId, sid);
                                }
                                parentHandle.Dispose();
                            }
                        }
                    }
                }

                failure = "candidate-collisions";
                return false;
            }
        }
        catch (Exception exception) when (exception is ArgumentException
            || exception is IOException || exception is UnauthorizedAccessException
            || exception is NotSupportedException || exception is SecurityException
            || exception is Win32Exception || exception is PlatformNotSupportedException)
        {
            string stage = string.IsNullOrWhiteSpace(failure) ? "owned-root" : failure;
            failure = exception is UnauthorizedAccessException ? stage + "-denied"
                : exception is SecurityException ? stage + "-security"
                : exception is PlatformNotSupportedException ? stage + "-unsupported"
                : exception is IOException ? stage + "-io"
                : exception is Win32Exception win32
                    ? stage + "-win32-" + win32.NativeErrorCode.ToString(CultureInfo.InvariantCulture)
                : exception is ArgumentException ? stage + "-argument" : stage + "-not-supported";
            return false;
        }
    }
    internal bool IsSameDirectoryObject(string candidatePath)
    {
        if (!OperatingSystem.IsWindows()) return false;
        try
        {
            if (!ownsCreatedDirectory || ownedHandle == null || ownedHandle.IsInvalid
                || !TryGetPathIdentity(candidatePath, out DirectoryIdentity actual, out uint attributes))
                return false;
            return ownedIdentity.Equals(actual)
                && (attributes & FileAttributeDirectory) != 0
                && (attributes & FileAttributeReparsePoint) == 0;
        }
        catch (Exception exception) when (exception is ArgumentException
            || exception is IOException || exception is UnauthorizedAccessException
            || exception is SecurityException || exception is Win32Exception)
        {
            return false;
        }
    }

    internal bool TryGetOwnedEmptyRoot(out string rootPath)
    {
        rootPath = null;
        if (!OperatingSystem.IsWindows()) return false;
        try
        {
            if (!ownsCreatedDirectory || ownedHandle == null || ownedHandle.IsInvalid
                || ownerSid == null
                || !TryReadIdentity(ownedHandle, out DirectoryIdentity handleIdentity,
                    out uint handleAttributes)
                || !ownedIdentity.Equals(handleIdentity)
                || (handleAttributes & FileAttributeDirectory) == 0
                || (handleAttributes & FileAttributeReparsePoint) != 0
                || !IsSameDirectoryObject(RootPath)
                || parentHandle == null || parentHandle.IsInvalid
                || !TryReadIdentity(parentHandle, out DirectoryIdentity parentHandleIdentity,
                    out uint parentHandleAttributes)
                || !parentIdentity.Equals(parentHandleIdentity)
                || (parentHandleAttributes & FileAttributeDirectory) == 0
                || (parentHandleAttributes & FileAttributeReparsePoint) != 0
                || !PathMatchesIdentity(approvedParent, parentIdentity)
                || !HasOwnerOnlyAcl(approvedParent, ownerSid)
                || !HasOwnerOnlyAcl(RootPath, ownerSid))
                return false;

            string[] parentEntries = Directory.GetFileSystemEntries(approvedParent);
            if (parentEntries.Length != 1
                || !string.Equals(parentEntries[0], RootPath, StringComparison.OrdinalIgnoreCase)
                || Directory.GetFileSystemEntries(RootPath).Length != 0
                || !IsSameDirectoryObject(RootPath)
                || !PathMatchesIdentity(approvedParent, parentIdentity))
                return false;

            using (WindowsIdentity current = WindowsIdentity.GetCurrent())
                if (current?.User == null || !ownerSid.Equals(current.User))
                    return false;

            rootPath = RootPath;
            return true;
        }
        catch (Exception exception) when (exception is ArgumentException
            || exception is IOException || exception is UnauthorizedAccessException
            || exception is SecurityException || exception is Win32Exception)
        {
            return false;
        }
    }
    internal bool TryDeleteOwnedEmpty()
    {
        if (!TryGetOwnedEmptyRoot(out _)) return false;
        if (!MarkDirectoryForDeletion(ownedHandle))
            return false;

        ownedHandle.Dispose();
        ownedHandle = null;
        bool parentDeleted = TryDeleteOwnedEmptyDirectory(
            approvedParent, parentHandle, parentIdentity, ownerSid);
        if (parentDeleted)
        {
            parentHandle.Dispose();
            parentHandle = null;
        }
        return parentDeleted;
    }

#if NET10_0
    bool IDailyV1NoSaveGenesisScratchRootLease.TryGetOwnedEmptyRoot(out string rootPath) =>
        TryGetOwnedEmptyRoot(out rootPath);
#endif

    public void Dispose()
    {
        ownedHandle?.Dispose();
        ownedHandle = null;
        parentHandle?.Dispose();
        parentHandle = null;
        DisposeDirectoryHandles(approvedParentAncestorHandles);
    }

    internal static bool TryCreateSecureDirectoryRelative(
        SafeFileHandle parentHandle,
        string childName,
        SecurityIdentifier sid,
        out SafeFileHandle createdHandle,
        out int error) => TryCreateSecureDirectoryRelative(
            parentHandle, childName, sid, out createdHandle, out error,
            out _, out _);

    internal static bool TryCreateSecureDirectoryRelative(
        SafeFileHandle parentHandle,
        string childName,
        SecurityIdentifier sid,
        out SafeFileHandle createdHandle,
        out int error,
        out string operation,
        out int ntStatus)
    {
        createdHandle = null;
        error = 0;
        operation = "validation";
        ntStatus = 0;
        if (!OperatingSystem.IsWindows()) { error = 50; return false; }
        if (parentHandle == null || parentHandle.IsInvalid || sid == null
            || string.IsNullOrWhiteSpace(childName) || childName == "." || childName == ".."
            || childName.IndexOf('/') >= 0 || childName.IndexOf('\\') >= 0
            || childName.IndexOf(':') >= 0 || childName.IndexOf('\0') >= 0
            || childName.Length > (ushort.MaxValue - sizeof(ushort)) / sizeof(char))
        {
            error = 87;
            return false;
        }

        IntPtr descriptor = IntPtr.Zero;
        IntPtr nameBuffer = IntPtr.Zero;
        IntPtr unicodeName = IntPtr.Zero;
        SafeFileHandle returnedHandle = null;
        try
        {
            string sddl = "O:" + sid.Value + "D:P(A;;FA;;;" + sid.Value + ")";
            if (!ConvertStringSecurityDescriptorToSecurityDescriptorW(
                    sddl, SddlRevision1, out descriptor, out _))
            {
                error = Marshal.GetLastWin32Error();
                operation = "sddl";
                return false;
            }

            nameBuffer = Marshal.StringToHGlobalUni(childName);
            unicodeName = Marshal.AllocHGlobal(Marshal.SizeOf<UnicodeString>());
            var name = new UnicodeString
            {
                Length = checked((ushort)(childName.Length * sizeof(char))),
                MaximumLength = checked((ushort)((childName.Length + 1) * sizeof(char))),
                Buffer = nameBuffer
            };
            Marshal.StructureToPtr(name, unicodeName, false);
            bool parentReference = false;
            int status;
            try
            {
                parentHandle.DangerousAddRef(ref parentReference);
                var attributes = new ObjectAttributes
                {
                    Length = checked((uint)Marshal.SizeOf<ObjectAttributes>()),
                    RootDirectory = parentHandle.DangerousGetHandle(),
                    ObjectName = unicodeName,
                    Attributes = ObjectCaseInsensitive,
                    SecurityDescriptor = descriptor
                };
                operation = "ntcreatefile";
                // FILE_CREATE relative to a held directory handle returns the new object handle;
                // unlike CreateDirectoryW followed by CreateFileW, there is no reopen race.
                status = NtCreateFile(
                    out IntPtr rawHandle,
                    DeleteAccess | ReadAttributes | ListDirectory | AddSubdirectory | Synchronize,
                    ref attributes,
                    out _,
                    IntPtr.Zero,
                    FileAttributeDirectory,
                    ShareRead | ShareWrite,
                    FileCreate,
                    FileDirectoryFile | FileSynchronousIoNonAlert,
                    IntPtr.Zero,
                    0);
                ntStatus = status;
                returnedHandle = new SafeFileHandle(rawHandle, ownsHandle: true);
            }
            finally
            {
                if (parentReference) parentHandle.DangerousRelease();
            }

            if (status == 0 && returnedHandle != null && !returnedHandle.IsInvalid)
            {
                createdHandle = returnedHandle;
                returnedHandle = null;
                return true;
            }

            returnedHandle?.Dispose();
            returnedHandle = null;
            if (status == StatusObjectNameCollision)
            {
                error = ErrorAlreadyExists;
                return false;
            }

            error = status == 0 ? 6 : unchecked((int)RtlNtStatusToDosError(status));
            return false;
        }
        finally
        {
            returnedHandle?.Dispose();
            if (descriptor != IntPtr.Zero) LocalFree(descriptor);
            if (unicodeName != IntPtr.Zero) Marshal.FreeHGlobal(unicodeName);
            if (nameBuffer != IntPtr.Zero) Marshal.FreeHGlobal(nameBuffer);
        }
    }

    private static string CreateSecureDirectoryFailure(
        string stage, string operation, int error, int ntStatus)
    {
        string nativeStatus = string.Equals(operation, "ntcreatefile", StringComparison.Ordinal)
            ? "ntstatus-0x" + unchecked((uint)ntStatus).ToString("X8", CultureInfo.InvariantCulture)
            : "ntstatus-na";
        string safeStage = string.IsNullOrWhiteSpace(stage) ? "directory-create" : stage;
        string safeOperation = string.IsNullOrWhiteSpace(operation) ? "unknown" : operation;
        return safeStage + "-" + safeOperation + "-win32-"
            + error.ToString(CultureInfo.InvariantCulture) + "-" + nativeStatus;
    }

    private static bool TryDeleteOwnedEmptyDirectory(
        string path,
        SafeFileHandle handle,
        DirectoryIdentity identity,
        SecurityIdentifier sid)
    {
        try
        {
            if (!OperatingSystem.IsWindows()) return false;
            if (handle == null || handle.IsInvalid || sid == null
                || !TryReadIdentity(handle, out DirectoryIdentity actual, out uint attributes)
                || !identity.Equals(actual)
                || (attributes & FileAttributeDirectory) == 0
                || (attributes & FileAttributeReparsePoint) != 0
                || !PathMatchesIdentity(path, identity)
                || !HasOwnerOnlyAcl(path, sid)
                || Directory.GetFileSystemEntries(path).Length != 0
                || !PathMatchesIdentity(path, identity))
                return false;

            return MarkDirectoryForDeletion(handle);
        }
        catch (Exception exception) when (exception is ArgumentException
            || exception is IOException || exception is UnauthorizedAccessException
            || exception is SecurityException || exception is Win32Exception)
        {
            return false;
        }
    }

    private static bool MarkDirectoryForDeletion(SafeFileHandle handle)
    {
        var disposition = new FileDispositionInformation { DeleteFile = 1 };
        return SetFileInformationByHandle(
            handle, FileDispositionInfo, ref disposition,
            (uint)Marshal.SizeOf<FileDispositionInformation>());
    }

    private static bool PathMatchesIdentity(string path, DirectoryIdentity identity) =>
        TryGetPathIdentity(path, out DirectoryIdentity actual, out uint attributes)
        && identity.Equals(actual)
        && (attributes & FileAttributeDirectory) != 0
        && (attributes & FileAttributeReparsePoint) == 0;
    private static bool HasOwnerOnlyAcl(string path, SecurityIdentifier sid)
    {
        if (!OperatingSystem.IsWindows()) return false;
        DirectorySecurity acl = FileSystemAclExtensions.GetAccessControl(new DirectoryInfo(path));
        AuthorizationRuleCollection rules = acl.GetAccessRules(
            includeExplicit: true, includeInherited: true, targetType: typeof(SecurityIdentifier));
        return acl.AreAccessRulesProtected
            && acl.GetOwner(typeof(SecurityIdentifier)) is SecurityIdentifier owner
            && owner.Equals(sid)
            && rules.Count == 1
            && rules[0] is FileSystemAccessRule rule
            && rule.IdentityReference.Equals(sid)
            && rule.AccessControlType == AccessControlType.Allow
            && rule.FileSystemRights == FileSystemRights.FullControl
            && !rule.IsInherited
            && rule.InheritanceFlags == InheritanceFlags.None
            && rule.PropagationFlags == PropagationFlags.None;
    }

    private static bool TryGetPathIdentity(
        string path,
        out DirectoryIdentity identity,
        out uint attributes)
    {
        identity = default;
        attributes = 0;
        if (!OperatingSystem.IsWindows()) return false;
        using (SafeFileHandle handle = OpenDirectory(
                   path, ReadAttributes, ShareRead | ShareWrite | ShareDelete))
        {
            return handle != null && !handle.IsInvalid
                && TryReadIdentity(handle, out identity, out attributes);
        }
    }

    private static bool TryReadIdentity(
        SafeFileHandle handle,
        out DirectoryIdentity identity,
        out uint attributes)
    {
        identity = default;
        attributes = 0;
        if (handle == null || handle.IsInvalid
            || !GetFileInformationByHandle(handle, out ByHandleFileInformation info))
            return false;
        attributes = info.FileAttributes;
        identity = new DirectoryIdentity(info.VolumeSerialNumber,
            ((ulong)info.FileIndexHigh << 32) | info.FileIndexLow);
        return true;
    }

    private static SafeFileHandle OpenDirectory(string path, uint desiredAccess, uint shareMode) =>
        CreateFileW(path, desiredAccess, shareMode, IntPtr.Zero, OpenExisting,
            FileFlagOpenReparsePoint | FileFlagBackupSemantics, IntPtr.Zero);

    private static bool IsLocalFixedPath(string path)
    {
        string root = Path.GetPathRoot(path);
        if (string.IsNullOrWhiteSpace(root)) return false;
        DriveInfo drive = new DriveInfo(root);
        return drive.IsReady && drive.DriveType == DriveType.Fixed;
    }

    private static DirectoryHandleChain TryOpenDirectoryChain(string path, DirectoryChainShareMode shareMode)
    {
        List<SafeFileHandle> handles = new List<SafeFileHandle>();
        try
        {
            string fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
            if (string.IsNullOrWhiteSpace(fullPath)
                || fullPath.StartsWith("\\\\", StringComparison.Ordinal))
                return null;

            string volumeRoot = Path.GetPathRoot(fullPath);
            if (string.IsNullOrWhiteSpace(volumeRoot)
                || volumeRoot.Length != 3
                || volumeRoot[1] != ':'
                || volumeRoot[2] != Path.DirectorySeparatorChar)
                return null;

            SafeFileHandle volumeHandle = OpenDirectory(
                volumeRoot,
                ReadAttributes | ListDirectory | Synchronize,
                ShareRead | ShareWrite);
            if (volumeHandle == null || volumeHandle.IsInvalid)
            {
                volumeHandle?.Dispose();
                return null;
            }
            handles.Add(volumeHandle);
            if (!IsOpenedNonReparseDirectory(volumeHandle))
                return null;

            string relativePath = fullPath.Substring(volumeRoot.Length);
            string[] components = relativePath.Split(
                new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                StringSplitOptions.RemoveEmptyEntries);
            for (int componentIndex = 0; componentIndex < components.Length; componentIndex++)
            {
                string component = components[componentIndex];
                if (string.IsNullOrWhiteSpace(component)
                    || component == "." || component == ".."
                    || component.IndexOf(':') >= 0
                    || component.IndexOf('\\') >= 0
                    || component.IndexOf('/') >= 0
                    || component.IndexOf('\0') >= 0)
                    return null;

                bool allowDeleteSharing =
                    shareMode == DirectoryChainShareMode.VerifiedScratchParentLeafDelete
                    && componentIndex == components.Length - 1;
                if (!TryOpenDirectoryRelative(
                        handles[handles.Count - 1], component, allowDeleteSharing,
                        out SafeFileHandle openedHandle, out _))
                    return null;
                handles.Add(openedHandle);
                if (!IsOpenedNonReparseDirectory(openedHandle))
                    return null;
            }

            DirectoryHandleChain chain = new DirectoryHandleChain(handles);
            handles = null;
            return chain;
        }
        catch (Exception exception) when (exception is ArgumentException
            || exception is IOException || exception is UnauthorizedAccessException
            || exception is SecurityException || exception is Win32Exception
            || exception is NotSupportedException)
        {
            return null;
        }
        finally
        {
            if (handles != null) DisposeDirectoryHandles(handles);
        }
    }

    private static bool IsOpenedNonReparseDirectory(SafeFileHandle handle) =>
        handle != null && !handle.IsInvalid
        && TryReadIdentity(handle, out _, out uint attributes)
        && (attributes & FileAttributeDirectory) != 0
        && (attributes & FileAttributeReparsePoint) == 0;

    private static bool TryOpenDirectoryRelative(
        SafeFileHandle parentHandle,
        string childName,
        bool allowDeleteSharing,
        out SafeFileHandle openedHandle,
        out int error)
    {
        openedHandle = null;
        error = 0;
        if (!OperatingSystem.IsWindows())
        {
            error = 50;
            return false;
        }
        if (parentHandle == null || parentHandle.IsInvalid
            || string.IsNullOrWhiteSpace(childName)
            || childName.Length > (ushort.MaxValue - sizeof(ushort)) / sizeof(char))
        {
            error = 87;
            return false;
        }

        IntPtr nameBuffer = IntPtr.Zero;
        IntPtr unicodeName = IntPtr.Zero;
        SafeFileHandle returnedHandle = null;
        try
        {
            nameBuffer = Marshal.StringToHGlobalUni(childName);
            unicodeName = Marshal.AllocHGlobal(Marshal.SizeOf<UnicodeString>());
            var name = new UnicodeString
            {
                Length = checked((ushort)(childName.Length * sizeof(char))),
                MaximumLength = checked((ushort)((childName.Length + 1) * sizeof(char))),
                Buffer = nameBuffer
            };
            Marshal.StructureToPtr(name, unicodeName, false);
            bool parentReference = false;
            int status;
            try
            {
                parentHandle.DangerousAddRef(ref parentReference);
                var attributes = new ObjectAttributes
                {
                    Length = checked((uint)Marshal.SizeOf<ObjectAttributes>()),
                    RootDirectory = parentHandle.DangerousGetHandle(),
                    ObjectName = unicodeName,
                    Attributes = ObjectCaseInsensitive
                };
                status = NtCreateFile(
                    out IntPtr rawHandle,
                    ReadAttributes | ListDirectory | Synchronize,
                    ref attributes,
                    out _,
                    IntPtr.Zero,
                    0,
                    ShareRead | ShareWrite | (allowDeleteSharing ? ShareDelete : 0),
                    FileOpen,
                    FileDirectoryFile | FileSynchronousIoNonAlert | FileOpenReparsePoint,
                    IntPtr.Zero,
                    0);
                returnedHandle = new SafeFileHandle(rawHandle, ownsHandle: true);
            }
            finally
            {
                if (parentReference) parentHandle.DangerousRelease();
            }

            if (status == 0 && returnedHandle != null && !returnedHandle.IsInvalid)
            {
                openedHandle = returnedHandle;
                returnedHandle = null;
                return true;
            }

            returnedHandle?.Dispose();
            returnedHandle = null;
            error = status == 0 ? 6 : unchecked((int)RtlNtStatusToDosError(status));
            return false;
        }
        finally
        {
            returnedHandle?.Dispose();
            if (unicodeName != IntPtr.Zero) Marshal.FreeHGlobal(unicodeName);
            if (nameBuffer != IntPtr.Zero) Marshal.FreeHGlobal(nameBuffer);
        }
    }

    private static void DisposeDirectoryHandles(List<SafeFileHandle> handles)
    {
        if (handles == null) return;
        for (int index = handles.Count - 1; index >= 0; index--)
            handles[index]?.Dispose();
        handles.Clear();
    }

    private sealed class DirectoryHandleChain : IDisposable
    {
        private List<SafeFileHandle> handles;

        internal DirectoryHandleChain(List<SafeFileHandle> handles)
        {
            this.handles = handles ?? throw new ArgumentNullException(nameof(handles));
        }

        internal SafeFileHandle Leaf =>
            handles == null || handles.Count == 0 ? null : handles[handles.Count - 1];

        internal List<SafeFileHandle> Detach()
        {
            List<SafeFileHandle> detached = handles;
            handles = null;
            return detached;
        }

        public void Dispose()
        {
            DisposeDirectoryHandles(handles);
            handles = null;
        }
    }

    private readonly struct DirectoryIdentity
    {
        private readonly uint volume;
        private readonly ulong fileIndex;
        internal DirectoryIdentity(uint volume, ulong fileIndex)
        {
            this.volume = volume;
            this.fileIndex = fileIndex;
        }
        internal bool Equals(DirectoryIdentity other) =>
            volume == other.volume && fileIndex == other.fileIndex;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct UnicodeString
    {
        internal ushort Length;
        internal ushort MaximumLength;
        internal IntPtr Buffer;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ObjectAttributes
    {
        internal uint Length;
        internal IntPtr RootDirectory;
        internal IntPtr ObjectName;
        internal uint Attributes;
        internal IntPtr SecurityDescriptor;
        internal IntPtr SecurityQualityOfService;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IoStatusBlock
    {
        internal IntPtr Status;
        internal IntPtr Information;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct FileDispositionInformation
    {
        internal byte DeleteFile;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ByHandleFileInformation
    {
        internal uint FileAttributes;
        internal System.Runtime.InteropServices.ComTypes.FILETIME CreationTime;
        internal System.Runtime.InteropServices.ComTypes.FILETIME LastAccessTime;
        internal System.Runtime.InteropServices.ComTypes.FILETIME LastWriteTime;
        internal uint VolumeSerialNumber;
        internal uint FileSizeHigh;
        internal uint FileSizeLow;
        internal uint NumberOfLinks;
        internal uint FileIndexHigh;
        internal uint FileIndexLow;
    }

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true,
        EntryPoint = "ConvertStringSecurityDescriptorToSecurityDescriptorW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ConvertStringSecurityDescriptorToSecurityDescriptorW(
        string stringSecurityDescriptor, int stringSDRevision,
        out IntPtr securityDescriptor, out uint securityDescriptorSize);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr LocalFree(IntPtr memory);

    [DllImport("ntdll.dll", SetLastError = false)]
    private static extern int NtCreateFile(
        out IntPtr fileHandle,
        uint desiredAccess,
        ref ObjectAttributes objectAttributes,
        out IoStatusBlock ioStatusBlock,
        IntPtr allocationSize,
        uint fileAttributes,
        uint shareAccess,
        uint createDisposition,
        uint createOptions,
        IntPtr eaBuffer,
        uint eaLength);

    [DllImport("ntdll.dll", SetLastError = false)]
    private static extern uint RtlNtStatusToDosError(int status);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true,
        EntryPoint = "CreateFileW")]
    private static extern SafeFileHandle CreateFileW(
        string path, uint desiredAccess, uint shareMode, IntPtr securityAttributes,
        uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandle(
        SafeFileHandle file, out ByHandleFileInformation fileInformation);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetFileInformationByHandle(
        SafeFileHandle file, int fileInformationClass,
        ref FileDispositionInformation fileInformation, uint bufferSize);
}
