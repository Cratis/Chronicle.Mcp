// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Cratis.Chronicle.Mcp.Connection;

/// <summary>Descriptor-based Linux operations for the supported 64-bit ABIs.</summary>
internal static partial class LinuxFileHandles
{
    /// <summary>Gets O_PATH, O_NOFOLLOW and O_CLOEXEC for the current ABI.</summary>
    internal static int Metadata => CurrentOpenFlags.Metadata;

    /// <summary>Gets O_WRONLY, O_CREAT, O_EXCL, O_NOFOLLOW and O_CLOEXEC for the current ABI.</summary>
    internal static int CreateNew => CurrentOpenFlags.CreateNew;

    /// <summary>ENOENT from asm-generic/errno-base.h.</summary>
    internal const int NotFound = 2;

    /// <summary>The regular-file type bits from linux/stat.h.</summary>
    internal const ushort RegularFile = 0x8000;

    /// <summary>The directory type bits from linux/stat.h.</summary>
    internal const ushort Directory = 0x4000;

    /// <summary>STATX_TYPE, MODE, NLINK, UID, INO and SIZE.</summary>
    const uint EntryFields = 0x030f;
    const int PathOnly = 0x200000;
    const int CloseOnExec = 0x80000;
    const int WriteNew = 0x1 | 0x40 | 0x80;
    const int ProcMagic = 0x9fa0;

    /// <summary>Gets whether the process ABI supports these native operations.</summary>
    internal static bool IsSupported => OperatingSystem.IsLinux() && RuntimeInformation.ProcessArchitecture is Architecture.X64 or Architecture.Arm64;

    /// <summary>Gets the effective user ID used for access checks.</summary>
    internal static uint EffectiveUser => GetEffectiveUser();

    static (int Metadata, int CreateNew, int Directory) CurrentOpenFlags =>
        GetOpenFlags(RuntimeInformation.ProcessArchitecture) ?? throw new PlatformNotSupportedException();

    /// <summary>Gets the open flags for the requested Linux ABI without invoking native code.</summary>
    /// <param name="architecture">The Linux process architecture.</param>
    /// <returns>The entry, creation, and directory flags, or null for an unsupported ABI.</returns>
    internal static (int Metadata, int CreateNew, int Directory)? GetOpenFlags(Architecture architecture) => architecture switch
    {
        // O_DIRECTORY and O_NOFOLLOW from asm-generic/fcntl.h on x64 and arch/arm64/include/uapi/asm/fcntl.h on arm64.
        Architecture.X64 => ComposeOpenFlags(directory: 0x10000, noFollow: 0x20000),
        Architecture.Arm64 => ComposeOpenFlags(directory: 0x4000, noFollow: 0x8000),
        _ => null
    };

    /// <summary>Opens a directory anchor without following its final component.</summary>
    /// <param name="path">The trusted absolute path.</param>
    /// <returns>The owned descriptor, or null on failure.</returns>
    internal static SafeFileHandle? OpenAnchor(string path) => Handle(Retry(() => Open(path, CurrentOpenFlags.Directory)).Value);

    /// <summary>Opens one name relative to a pinned directory.</summary>
    /// <param name="directory">The pinned directory.</param>
    /// <param name="name">The entry name.</param>
    /// <param name="flags">The native open flags.</param>
    /// <param name="mode">The requested creation permissions.</param>
    /// <returns>The owned descriptor or a native error.</returns>
    internal static (SafeFileHandle? Handle, int Error) OpenEntry(SafeFileHandle directory, string name, int flags, uint mode = 0)
    {
        var (fd, error) = Retry(() => OpenAt(directory, name, flags, mode));
        return (Handle(fd), error);
    }

    /// <summary>Checks the filesystem for local Unix ownership and permission semantics.</summary>
    /// <param name="descriptor">The opened entry.</param>
    /// <returns>Whether its filesystem is supported for private storage.</returns>
    internal static bool HasPrivateStorageSemantics(SafeFileHandle descriptor) =>
        GetFileSystem(descriptor) is 0xef53 or 0x58465342 or 0x9123683e or 0x01021994; // ext, XFS, Btrfs, tmpfs

    /// <summary>Reads required metadata from the opened entry, not its name.</summary>
    /// <param name="descriptor">The opened entry.</param>
    /// <returns>The complete metadata or null if unavailable.</returns>
    internal static FileMetadata? Inspect(SafeFileHandle descriptor)
    {
        StatxData data = default;
        if (Retry(() => Statx(descriptor, string.Empty, 0x1000, EntryFields, out data)).Value != 0 || (data.Mask & EntryFields) != EntryFields)
        {
            return null;
        }

        return new FileMetadata(data.Mode, data.Owner, data.Links, new(data.DeviceMajor, data.DeviceMinor, data.Inode)) { Size = data.Size };
    }

    /// <summary>Reopens a verified regular file through the numeric fd in the genuine process procfs.</summary>
    /// <param name="descriptor">The pinned metadata handle.</param>
    /// <param name="identity">The verified regular file's identity.</param>
    /// <returns>The owned readable descriptor or null on refusal.</returns>
    internal static SafeFileHandle? ReopenRegular(SafeFileHandle descriptor, FileIdentity identity)
    {
        using var proc = OpenAnchor("/proc");
        if (proc is null || GetFileSystem(proc) != ProcMagic) return null;

        // BENEATH | NO_MAGICLINKS | NO_XDEV. The kernel's ordinary self link selects our process.
        var how = new OpenHow { Flags = (ulong)CurrentOpenFlags.Directory, Resolve = 0x08 | 0x02 | 0x01 };
        using var fdDirectory = Handle(Retry(() => OpenAt2(437, proc, "self/fd", in how, 24)).Value);
        return fdDirectory is null ? null : ReopenFromDirectory(descriptor, identity, fdDirectory);
    }

    /// <summary>Creates a private directory without changing existing entries.</summary>
    /// <param name="parent">The pinned parent.</param>
    /// <param name="name">The directory name.</param>
    internal static void CreateDirectory(SafeFileHandle parent, string name) => _ = Retry(() => MkdirAt(parent, name, 0x1c0));

    /// <summary>Removes a verified entry relative to its pinned directory.</summary>
    /// <param name="directory">The pinned directory.</param>
    /// <param name="name">The entry name.</param>
    /// <returns>Whether the name was removed or already absent.</returns>
    internal static bool Remove(SafeFileHandle directory, string name)
    {
        var (value, error) = Retry(() => UnlinkAt(directory, name, 0));
        return value == 0 || error == NotFound;
    }

    /// <summary>Atomically replaces an entry within a pinned directory.</summary>
    /// <param name="directory">The pinned directory.</param>
    /// <param name="pending">The completed temporary file.</param>
    /// <param name="name">The destination.</param>
    /// <returns>Whether the replacement succeeded.</returns>
    internal static bool Replace(SafeFileHandle directory, string pending, string name) => Retry(() => RenameAt(directory, pending, directory, name)).Value == 0;

    static (int Metadata, int CreateNew, int Directory) ComposeOpenFlags(int directory, int noFollow)
    {
        var metadata = PathOnly | noFollow | CloseOnExec;
        return (metadata, WriteNew | noFollow | CloseOnExec, metadata | directory);
    }

    static SafeFileHandle? ReopenFromDirectory(SafeFileHandle descriptor, FileIdentity identity, SafeFileHandle fdDirectory)
    {
        var retained = false;
        try
        {
            descriptor.DangerousAddRef(ref retained);
            var number = ((long)descriptor.DangerousGetHandle()).ToString(CultureInfo.InvariantCulture);
            var (readable, _) = OpenEntry(fdDirectory, number, CloseOnExec);
            if (readable is null) return null;
            var accepted = false;
            try
            {
                accepted = Inspect(readable) is { Type: RegularFile } metadata && metadata.Identity == identity;
                return accepted ? readable : null;
            }
            finally
            {
                if (!accepted) readable.Dispose();
            }
        }
        finally
        {
            if (retained) descriptor.DangerousRelease();
        }
    }

    static long GetFileSystem(SafeFileHandle descriptor)
    {
        StatFsData data = default;
        return Retry(() => StatFs(descriptor, out data)).Value == 0 ? data.Type : 0;
    }

    static (nint Value, int Error) Retry(Func<nint> call)
    {
        for (var attempt = 1; ; attempt++)
        {
            var value = call();
            var error = value < 0 ? Marshal.GetLastPInvokeError() : 0;
            if (error != 4 || attempt == 4) return (value, error);
        }
    }

    static SafeFileHandle? Handle(nint fd) => fd < 0 ? null : new(fd, ownsHandle: true);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libc", EntryPoint = "open", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int Open(string path, int flags);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libc", EntryPoint = "openat", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int OpenAt(SafeFileHandle directory, string path, int flags, uint mode);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libc", EntryPoint = "syscall", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint OpenAt2(nint number, SafeFileHandle directory, string path, in OpenHow how, nuint size);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libc", EntryPoint = "statx", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int Statx(SafeFileHandle descriptor, string path, int flags, uint fields, out StatxData data);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libc", EntryPoint = "fstatfs", SetLastError = true)]
    private static partial int StatFs(SafeFileHandle descriptor, out StatFsData data);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libc", EntryPoint = "geteuid")]
    private static partial uint GetEffectiveUser();

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libc", EntryPoint = "mkdirat", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int MkdirAt(SafeFileHandle directory, string path, uint mode);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libc", EntryPoint = "unlinkat", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int UnlinkAt(SafeFileHandle directory, string path, int flags);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libc", EntryPoint = "renameat", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int RenameAt(SafeFileHandle source, string oldName, SafeFileHandle destination, string newName);

    [StructLayout(LayoutKind.Sequential)]
    struct OpenHow
    {
        public ulong Flags;
        public ulong Mode;
        public ulong Resolve;
    }

    /// <summary>The 64-bit Linux statx layout from linux/stat.h.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 256)]
    struct StatxData
    {
        [FieldOffset(0)]
        public uint Mask;

        [FieldOffset(16)]
        public uint Links;

        [FieldOffset(20)]
        public uint Owner;

        [FieldOffset(28)]
        public ushort Mode;

        [FieldOffset(32)]
        public ulong Inode;

        [FieldOffset(40)]
        public ulong Size;

        [FieldOffset(136)]
        public uint DeviceMajor;

        [FieldOffset(140)]
        public uint DeviceMinor;
    }

    /// <summary>The 64-bit Linux statfs layout from asm-generic/statfs.h.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 120)]
    struct StatFsData
    {
        [FieldOffset(0)]
        public long Type;
    }
}
