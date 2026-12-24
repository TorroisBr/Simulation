using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Dungeon.Studio;

internal static class PngPublication
{
    private const uint ReadAttributes = 0x80, Delete = 0x10000, Write = 0x40000000, Synchronize = 0x100000;
    private const uint Reparse = 0x400, DirectoryAttribute = 0x10;
    private const uint OpenReparse = 0x00200000, BackupSemantics = 0x02000000;

    internal static void WriteNew(string destination, Action<Stream> encode, Action? beforeCleanup = null)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("Secure PNG publication requires Windows.");
        var full = Path.GetFullPath(destination);
        if (!string.Equals(Path.GetExtension(full), ".png", StringComparison.OrdinalIgnoreCase))
            throw new IOException("Choose a .png destination.");
        var parent = Path.GetDirectoryName(full) ?? throw new IOException("Missing destination directory.");
        if (new Uri(full).IsUnc) throw new IOException("Choose a local directory.");
        var locks = new List<(string Path, SafeFileHandle Handle, FileInformation Identity)>();
        SafeFileHandle? temp = null;
        var published = false;
        Exception? primary = null;
        try
        {
            var chain = new Stack<string>();
            for (DirectoryInfo? dir = new(parent); dir != null; dir = dir.Parent) chain.Push(dir.FullName);
            foreach (var path in chain)
            {
                var handle = OpenDirectory(path);
                if (handle.IsInvalid) { handle.Dispose(); throw new IOException("Cannot bind destination directory."); }
                if (!GetFileInformationByHandle(handle, out var info) || (info.Attributes & Reparse) != 0
                    || (info.Attributes & DirectoryAttribute) == 0)
                { handle.Dispose(); throw new IOException("Reparse or unverified destination directory."); }
                locks.Add((path, handle, info));
            }
            var root = locks[^1].Handle;
            temp = CreateRelative(root, ".dungeon-" + Guid.NewGuid().ToString("N") + ".tmp");
            using (var stream = new FileStream(new SafeFileHandle(temp.DangerousGetHandle(), false), FileAccess.Write))
            {
                encode(stream);
                stream.Flush(true);
            }
            foreach (var bound in locks)
            {
                using var check = OpenDirectory(bound.Path);
                if (check.IsInvalid || !GetFileInformationByHandle(check, out var now)
                    || (now.Attributes & Reparse) != 0 || now.Volume != bound.Identity.Volume
                    || now.IndexHigh != bound.Identity.IndexHigh || now.IndexLow != bound.Identity.IndexLow)
                    throw new IOException("Destination directory identity changed.");
            }
            RenameRelative(temp, root, Path.GetFileName(full));
            published = true;
        }
        catch (Exception ex) { primary = ex; throw; }
        finally
        {
            if (temp != null && !temp.IsInvalid && !published)
            {
                try
                {
                    // The test hook can report a cleanup error without suppressing the actual disposition.
                    try { beforeCleanup?.Invoke(); }
                    finally
                    {
                        if (!SetFileInformationByHandle(temp, 4, new byte[] { 1 }, 1))
                            throw new IOException("Temporary PNG cleanup failed.", new Win32Exception(Marshal.GetLastWin32Error()));
                    }
                }
                catch (Exception cleanup) when (primary != null) { primary.Data["TemporaryCleanupError"] = cleanup.Message; }
            }
            temp?.Dispose();
            foreach (var bound in locks) bound.Handle.Dispose();
        }
    }

    private static SafeFileHandle OpenDirectory(string path) =>
        CreateFile(path, ReadAttributes, 3, IntPtr.Zero, 3, OpenReparse | BackupSemantics, IntPtr.Zero);

    private static SafeFileHandle CreateRelative(SafeFileHandle root, string name)
    {
        return WithName(name, (unicode, unused) =>
        {
            var attrs = new ObjectAttributes { Length = Marshal.SizeOf<ObjectAttributes>(),
                Root = root.DangerousGetHandle(), Name = unicode, Attributes = 0x40 };
            var status = NtCreateFile(out var handle, Write | Delete | Synchronize, ref attrs, out _,
                IntPtr.Zero, 0x80, 0, 2, 0x20 | 0x40 | 0x00200000, IntPtr.Zero, 0);
            if (status < 0) { handle?.Dispose(); throw NtError("Cannot create temporary PNG", status); }
            return handle;
        });
    }

    private static void RenameRelative(SafeFileHandle file, SafeFileHandle root, string name)
    {
        if (name.IndexOfAny(new[] { '\\', '/', ':' }) >= 0 || name is "." or "..")
            throw new IOException("Invalid destination name.");
        WithName(name, (unused, bytes) =>
        {
            var offset = Marshal.OffsetOf<RenameInfo>(nameof(RenameInfo.FirstChar)).ToInt32();
            var size = checked(offset + bytes.Length);
            var ptr = Marshal.AllocHGlobal(size);
            try
            {
                for (var i = 0; i < size; i++) Marshal.WriteByte(ptr, i, 0);
                Marshal.WriteIntPtr(ptr, Marshal.OffsetOf<RenameInfo>(nameof(RenameInfo.Root)).ToInt32(), root.DangerousGetHandle());
                Marshal.WriteInt32(ptr, Marshal.OffsetOf<RenameInfo>(nameof(RenameInfo.NameLength)).ToInt32(), bytes.Length);
                Marshal.Copy(bytes, 0, IntPtr.Add(ptr, offset), bytes.Length);
                var status = NtSetInformationFile(file, out _, ptr, (uint)size, 10);
                if (status < 0) throw NtError("Destination exists or atomic publication failed", status);
                return true;
            }
            finally { Marshal.FreeHGlobal(ptr); }
        });
    }

    private static T WithName<T>(string name, Func<IntPtr, byte[], T> action)
    {
        var bytes = System.Text.Encoding.Unicode.GetBytes(name);
        var text = Marshal.StringToHGlobalUni(name);
        var ptr = Marshal.AllocHGlobal(Marshal.SizeOf<UnicodeString>());
        try
        {
            Marshal.StructureToPtr(new UnicodeString { Length = checked((ushort)bytes.Length),
                MaximumLength = checked((ushort)(bytes.Length + 2)), Buffer = text }, ptr, false);
            return action(ptr, bytes);
        }
        finally { Marshal.FreeHGlobal(ptr); Marshal.FreeHGlobal(text); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct UnicodeString { public ushort Length, MaximumLength; public IntPtr Buffer; }
    [StructLayout(LayoutKind.Sequential)]
    private struct ObjectAttributes { public int Length; public IntPtr Root, Name; public uint Attributes; public IntPtr Security, Quality; }
    [StructLayout(LayoutKind.Sequential)]
    private struct IoStatus { public IntPtr Status, Information; }
    [StructLayout(LayoutKind.Sequential)]
    private struct RenameInfo { public byte Replace; public IntPtr Root; public uint NameLength; public char FirstChar; }
    [StructLayout(LayoutKind.Sequential)]
    private struct FileInformation
    {
        public uint Attributes;
        public System.Runtime.InteropServices.ComTypes.FILETIME Creation, Access, WriteTime;
        public uint Volume, SizeHigh, SizeLow, Links, IndexHigh, IndexLow;
    }
    private static IOException NtError(string message, int status) => new(message, new Win32Exception((int)RtlNtStatusToDosError(status)));
    [DllImport("ntdll.dll")]
    private static extern uint RtlNtStatusToDosError(int status);
    [DllImport("ntdll.dll")]
    private static extern int NtCreateFile(out SafeFileHandle handle, uint access, ref ObjectAttributes attributes,
        out IoStatus io, IntPtr allocation, uint fileAttributes, uint share, uint disposition, uint options, IntPtr ea, uint eaLength);
    [DllImport("ntdll.dll")]
    private static extern int NtSetInformationFile(SafeFileHandle handle, out IoStatus io, IntPtr info, uint length, int kind);
    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandle(SafeFileHandle handle, out FileInformation info);
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetFileInformationByHandle(SafeFileHandle handle, int kind, byte[] info, uint size);
}
