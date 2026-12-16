using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace City.ProjectFiles;

internal sealed class CityNtfsDirectory : IDisposable
{
    internal const uint Read = 0x80000000, Write = 0x40000000, Delete = 0x10000;
    internal const uint ShareRead = 1, ShareWrite = 2, ShareDelete = 4;
    private readonly SafeFileHandle handle;
    internal string ResolvedPath { get; }
    internal FileIdentity Identity { get; }
    internal readonly record struct FileIdentity(ulong Volume, Guid Id);

    internal CityNtfsDirectory(string path)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 14393))
            throw new PlatformNotSupportedException("City persistence requires Windows and local NTFS.");
        var full = Path.GetFullPath(path);
        if (full.Length < 3 || full[1..3] != ":\\")
            throw new IOException("A local drive path is required.");
        handle = OpenNative(@"\??\" + full, null, Read, ShareRead | ShareWrite, false, true)!;
        try
        {
            var resolved = new StringBuilder(32768);
            var length = GetFinalPathNameByHandleW(handle, resolved, (uint)resolved.Capacity, 0);
            if (length == 0 || length >= resolved.Capacity)
                throw new IOException("The City directory could not be resolved.");
            ResolvedPath = resolved.ToString();
            if (ResolvedPath.Length < 7 || ResolvedPath[5..7] != ":\\" ||
                GetDriveTypeW(ResolvedPath.Substring(4, 3)) is not (2 or 3))
                throw new IOException("The resolved City directory is not on a local drive.");
            var fs = new StringBuilder(32);
            if (!GetVolumeInformationByHandleW(handle, IntPtr.Zero, 0, out _, out _, out _, fs, 32) ||
                !StringComparer.OrdinalIgnoreCase.Equals(fs.ToString(), "NTFS"))
                throw new IOException("The resolved City directory must be on NTFS.");
            Identity = Identify(handle);
        }
        catch
        {
            handle.Dispose();
            throw;
        }
    }

    internal SafeFileHandle? Open(string leaf, uint access, uint share, bool create = false)
    {
        CheckLeaf(leaf);
        var file = OpenNative(leaf, handle, access, share, create, false);
        if (file is null) return null;
        if (!GetFileInformationByHandle(file, out var info) ||
            (info.Attributes & 0x410u) != 0 || info.Links != 1)
        {
            file.Dispose();
            throw new IOException("The City file must be an ordinary single-link file.");
        }
        return file;
    }

    internal static FileIdentity Identify(SafeFileHandle file)
    {
        if (!GetFileInformationByHandleEx(file, 18, out var identity, 24))
            throw Error();
        return new FileIdentity(identity.Volume, identity.Id);
    }

    internal void VerifyIdentity()
    {
        if (Identify(handle) != Identity) throw new IOException("The City directory identity changed.");
    }

    internal IReadOnlyList<string> FindRecovery(string prefix)
    {
        var matches = new List<string>();
        // FILE_FULL_DIR_INFO, using the retained directory object for enumeration.
        var buffer = new byte[16384];
        int infoClass = 15;
        while (GetDirectoryInformation(handle, infoClass, buffer, (uint)buffer.Length))
        {
            for (int offset = 0; ;)
            {
                int next = BitConverter.ToInt32(buffer, offset);
                int length = BitConverter.ToInt32(buffer, offset + 60);
                var name = Encoding.Unicode.GetString(buffer, offset + 68, length);
                if (name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                    Guid.TryParseExact(name[prefix.Length..], "N", out _))
                    matches.Add(name);
                if (next == 0) break;
                offset += next;
            }
            infoClass = 14;
        }
        if (Marshal.GetLastWin32Error() != 18) throw Error();
        return matches;
    }

    internal void Rename(SafeFileHandle file, string leaf)
    {
        CheckLeaf(leaf);
        var name = Encoding.Unicode.GetBytes(leaf);
        var lengthOffset = 2 * IntPtr.Size;
        var nameOffset = lengthOffset + sizeof(int);
        var buffer = new byte[Math.Max(nameOffset + name.Length, IntPtr.Size == 8 ? 24 : 16)];
        BitConverter.GetBytes(handle.DangerousGetHandle().ToInt64()).AsSpan(0, IntPtr.Size).CopyTo(buffer.AsSpan(IntPtr.Size));
        BitConverter.GetBytes(name.Length).CopyTo(buffer, lengthOffset);
        name.CopyTo(buffer, nameOffset);
        // ReplaceIfExists is false in the zeroed header.
        var status = NtSetInformationFile(file, out _, buffer, (uint)buffer.Length, 10);
        if (status < 0)
            throw new IOException("The City rename failed.", new Win32Exception((int)RtlNtStatusToDosError(status)));
        GC.KeepAlive(handle);
    }

    internal static void Remove(SafeFileHandle file)
    {
        if (!SetFileInformationByHandle(file, 4, [1], 1))
            throw Error();
    }

    private static void CheckLeaf(string leaf)
    {
        if (string.IsNullOrEmpty(leaf) || leaf is "." or ".." || leaf.EndsWith('.') || leaf.EndsWith(' ') ||
            leaf.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException("A single unambiguous file name is required.", nameof(leaf));
    }

    private static SafeFileHandle? OpenNative(string name, SafeFileHandle? root, uint access, uint share, bool create, bool directory)
    {
        var nameBuffer = Marshal.StringToHGlobalUni(name);
        var descriptorBuffer = IntPtr.Zero;
        try
        {
            var descriptor = new UnicodeString
            {
                Length = checked((ushort)(name.Length * 2)),
                MaximumLength = checked((ushort)((name.Length + 1) * 2)),
                Buffer = nameBuffer
            };
            descriptorBuffer = Marshal.AllocHGlobal(Marshal.SizeOf<UnicodeString>());
            Marshal.StructureToPtr(descriptor, descriptorBuffer, false);
            var attributes = new ObjectAttributes
            {
                Length = Marshal.SizeOf<ObjectAttributes>(),
                Root = root?.DangerousGetHandle() ?? IntPtr.Zero,
                Name = descriptorBuffer,
                Attributes = 0x40
            };
            var status = NtCreateFile(out var file, access | 0x100000, ref attributes, out _, IntPtr.Zero, 0,
                share, create ? 2u : 1u, directory ? 0x21u : 0x200060u, IntPtr.Zero, 0);
            GC.KeepAlive(root);
            if (status >= 0) return file;
            file?.Dispose();
            if (!directory && !create && status == unchecked((int)0xC0000034)) return null;
            throw new IOException("The City filesystem operation failed.", new Win32Exception((int)RtlNtStatusToDosError(status)));
        }
        finally
        {
            Marshal.FreeHGlobal(descriptorBuffer);
            Marshal.FreeHGlobal(nameBuffer);
        }
    }

    private static IOException Error() => new("The City filesystem operation failed.", new Win32Exception(Marshal.GetLastWin32Error()));

    public void Dispose() => handle.Dispose();

    [StructLayout(LayoutKind.Sequential)]
    private struct UnicodeString { public ushort Length, MaximumLength; public IntPtr Buffer; }
    [StructLayout(LayoutKind.Sequential)]
    private struct ObjectAttributes
    {
        public int Length;
        public IntPtr Root, Name;
        public uint Attributes;
        public IntPtr SecurityDescriptor, SecurityQualityOfService;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct IoStatus { public IntPtr Status, Information; }
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeIdentity { public ulong Volume; public Guid Id; }
    [StructLayout(LayoutKind.Sequential)]
    private struct FileInformation
    {
        public uint Attributes;
        public uint CreationLow, CreationHigh, AccessLow, AccessHigh, WriteLow, WriteHigh;
        public uint Volume, SizeHigh, SizeLow, Links, IndexHigh, IndexLow;
    }

    [DllImport("ntdll.dll")]
    private static extern int NtCreateFile(out SafeFileHandle file, uint access, ref ObjectAttributes attributes,
        out IoStatus ioStatus, IntPtr allocationSize, uint fileAttributes, uint share, uint disposition, uint options,
        IntPtr eaBuffer, uint eaLength);
    [DllImport("ntdll.dll")]
    private static extern int NtSetInformationFile(SafeFileHandle file, out IoStatus status, byte[] information, uint length, int informationClass);
    [DllImport("ntdll.dll")]
    private static extern uint RtlNtStatusToDosError(int status);
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint GetFinalPathNameByHandleW(SafeFileHandle file, StringBuilder path, uint size, uint flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint GetDriveTypeW(string root);
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern bool GetVolumeInformationByHandleW(SafeFileHandle file, IntPtr label, uint labelSize,
        out uint serial, out uint maxName, out uint flags, StringBuilder filesystem, uint filesystemSize);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetFileInformationByHandle(SafeFileHandle file, out FileInformation info);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetFileInformationByHandleEx(SafeFileHandle file, int infoClass, out NativeIdentity info, uint size);
    [DllImport("kernel32.dll", EntryPoint = "GetFileInformationByHandleEx", SetLastError = true)]
    private static extern bool GetDirectoryInformation(SafeFileHandle file, int infoClass, [Out] byte[] info, uint size);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetFileInformationByHandle(SafeFileHandle file, int infoClass, byte[] info, uint size);
}
