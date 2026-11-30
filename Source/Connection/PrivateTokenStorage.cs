// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Win32.SafeHandles;

namespace Cratis.Chronicle.Mcp.Connection;

/// <summary>Reads and publishes bounded cache records in a verified private directory.</summary>
/// <param name="directory">The owned private directory handle.</param>
/// <param name="name">The cache entry name.</param>
/// <param name="user">The effective user ID.</param>
internal sealed class PrivateTokenStorage(SafeFileHandle directory, string name, uint user) : IDisposable
{
    /// <summary>The maximum number of bytes in one persisted record.</summary>
    internal const int MaximumBytes = 64 * 1024;

    const int PrivateMode = 0x180;

    /// <summary>Opens private storage if this platform and path support it.</summary>
    /// <param name="cachePath">The absolute cache file path.</param>
    /// <param name="home">The effective user's home directory.</param>
    /// <param name="anchor">The trusted path anchor.</param>
    /// <returns>The owned storage or null when persistence is unavailable.</returns>
    internal static PrivateTokenStorage? TryOpen(string cachePath, string home, string anchor = "/")
    {
        if (!LinuxFileHandles.IsSupported || !ValidPath(cachePath)) return null;
        var separator = cachePath.LastIndexOf('/');
        var leaf = cachePath[(separator + 1)..];
        if (separator <= 0 || leaf is "" or "." or "..") return null;
        var directory = PrivateCacheDirectory.TryOpen(home, cachePath[..separator], anchor);
        return directory is null ? null : new(directory, leaf, LinuxFileHandles.EffectiveUser);
    }

    /// <summary>Checks metadata against the private regular-file policy.</summary>
    /// <param name="metadata">The descriptor metadata.</param>
    /// <param name="user">The effective user ID.</param>
    /// <returns>Whether the entry is safe to use.</returns>
    internal static bool IsPrivate(FileMetadata? metadata, uint user) =>
        metadata is { Type: LinuxFileHandles.RegularFile, Permissions: PrivateMode, Links: 1 } entry && entry.Owner == user;

    /// <inheritdoc/>
    public void Dispose() => directory.Dispose();

    /// <summary>Reads a bounded record from the verified cache entry.</summary>
    /// <param name="bytes">The contents, or null for a miss.</param>
    /// <returns>Whether the entry was absent or safe to access.</returns>
    internal bool TryRead(out byte[]? bytes)
    {
        for (var attempt = 0; attempt < 4; attempt++)
        {
            var (handle, metadata, safe) = OpenExisting();
            using var pinned = handle;
            bytes = null;
            if (!safe || pinned is null || metadata is not { } entry) return safe;
            if (entry.Size is 0 or > MaximumBytes) return true;
            using var readable = LinuxFileHandles.ReopenRegular(pinned, entry.Identity);
            if (readable is null) return false;
            var current = LinuxFileHandles.Inspect(readable);
            if (current is { Links: 0 }) continue; // An independent writer replaced the old inode.
            if (!IsPrivate(current, user)) return false;
            bytes = ReadContents(readable, (int)entry.Size);
            return true;
        }

        bytes = null;
        return false;
    }

    /// <summary>Invalidates only an admitted cache entry.</summary>
    /// <returns>Whether the entry was removed or absent.</returns>
    internal bool TryInvalidate() => CanReplace() && LinuxFileHandles.Remove(directory, name);

    /// <summary>Atomically publishes a complete record.</summary>
    /// <param name="bytes">The serialized record.</param>
    /// <param name="beforePublish">An optional observation point before replacement.</param>
    /// <returns>Whether the record was published.</returns>
    internal bool TryWrite(byte[] bytes, Action? beforePublish = null)
    {
        if (bytes.Length is 0 or > MaximumBytes || !CanReplace()) return false;
        var tempName = $".pending-{Guid.NewGuid():N}";
        var (descriptor, _) = LinuxFileHandles.OpenEntry(directory, tempName, LinuxFileHandles.CreateNew, PrivateMode);
        using var pending = descriptor;
        if (pending is null) return false;
        var published = false;
        try
        {
            if (Inspect(pending) is null) return false;
            using (var stream = new FileStream(pending, FileAccess.Write))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }

            beforePublish?.Invoke();
            published = CanReplace() && LinuxFileHandles.Replace(directory, tempName, name);
            return published;
        }
        finally
        {
            if (!published) LinuxFileHandles.Remove(directory, tempName);
        }
    }

    static bool ValidPath(string path) => path.StartsWith('/') && path.IndexOf('\0') < 0;

    FileMetadata? Inspect(SafeFileHandle descriptor)
    {
        var metadata = LinuxFileHandles.Inspect(descriptor);
        return IsPrivate(metadata, user) && LinuxFileHandles.HasPrivateStorageSemantics(descriptor) ? metadata : null;
    }

    static byte[]? ReadContents(SafeFileHandle readable, int length)
    {
        using var stream = new FileStream(readable, FileAccess.Read, bufferSize: 1);
        var buffer = new byte[length];
        var read = stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);
        return read == buffer.Length && stream.ReadByte() < 0 ? buffer : null;
    }

    bool CanReplace()
    {
        var (handle, _, safe) = OpenExisting();
        using var pinned = handle;
        return safe;
    }

    (SafeFileHandle? Handle, FileMetadata? Metadata, bool Safe) OpenExisting()
    {
        for (var attempt = 0; attempt < 4; attempt++)
        {
            var (handle, error) = LinuxFileHandles.OpenEntry(directory, name, LinuxFileHandles.Metadata);
            if (handle is null) return (null, null, error == LinuxFileHandles.NotFound);
            var accepted = false;
            try
            {
                var metadata = LinuxFileHandles.Inspect(handle);
                if (metadata is { Links: 0 }) continue;
                accepted = IsPrivate(metadata, user) && LinuxFileHandles.HasPrivateStorageSemantics(handle);
                return accepted ? (handle, metadata, true) : (null, null, false);
            }
            finally
            {
                if (!accepted) handle.Dispose();
            }
        }

        return (null, null, false);
    }
}
