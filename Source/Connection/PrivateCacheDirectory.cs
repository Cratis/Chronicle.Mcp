// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Win32.SafeHandles;

namespace Cratis.Chronicle.Mcp.Connection;

/// <summary>Admits cache paths by walking a chain of verified, pinned directories.</summary>
internal static class PrivateCacheDirectory
{
    const int OtherWrite = 0x12;
    const int OwnerOnly = 0x1c0;

    /// <summary>Opens a verified private cache directory.</summary>
    /// <param name="home">The absolute effective user's home.</param>
    /// <param name="directory">The absolute destination directory under that home.</param>
    /// <param name="anchor">The trusted anchor, normally the filesystem root.</param>
    /// <returns>The owned private directory or null when it cannot be verified.</returns>
    internal static SafeFileHandle? TryOpen(string home, string directory, string anchor)
    {
        if (!TryRelative(anchor, home, out var ancestors)) return null;
        if (!TryRelative(home, directory, out var components) || components.Length == 0) return null;
        var user = LinuxFileHandles.EffectiveUser;
        using var root = LinuxFileHandles.OpenAnchor(anchor);
        if (root is null || !Accept(root, user, requireOwner: ancestors.Length == 0, requirePrivate: false)) return null;
        if (ancestors.Length == 0) return Walk(root, components, user, create: true);
        using var pinnedHome = Walk(root, ancestors, user, create: false);
        return pinnedHome is null ? null : Walk(pinnedHome, components, user, create: true);
    }

    /// <summary>Checks ownership and Unix access mode for an ancestor or cache directory.</summary>
    /// <param name="metadata">The metadata to admit.</param>
    /// <param name="user">The effective user ID.</param>
    /// <param name="requireOwner">Whether the effective user must own the entry.</param>
    /// <param name="requirePrivate">Whether to require mode 0700.</param>
    /// <returns>Whether the directory has an acceptable owner, type and mode.</returns>
    internal static bool IsTrusted(FileMetadata? metadata, uint user, bool requireOwner, bool requirePrivate) =>
        metadata is { Type: LinuxFileHandles.Directory } entry &&
        (entry.Owner == user || (!requireOwner && entry.Owner == 0)) &&
        (requirePrivate ? entry.Permissions == OwnerOnly : (entry.Permissions & OtherWrite) == 0);

    static bool TryRelative(string parent, string child, out string[] parts)
    {
        parts = [];
        if (!parent.StartsWith('/') || !IsAbsolutePath(child)) return false;
        if (child == parent) return true;
        var prefix = parent.EndsWith('/') ? parent : parent + "/";
        if (!child.StartsWith(prefix, StringComparison.Ordinal)) return false;
        parts = child[prefix.Length..].Split('/');
        return Array.TrueForAll(parts, part => part is not ("" or "." or ".."));
    }

    static bool IsAbsolutePath(string path) => path.StartsWith('/') && !path.Contains('\0');

    static SafeFileHandle? Walk(SafeFileHandle parent, string[] components, uint user, bool create)
    {
        SafeFileHandle? current = null;
        try
        {
            for (var i = 0; i < components.Length; i++)
            {
                var next = OpenChild(current ?? parent, components[i], create);
                current?.Dispose();
                current = next;
                var last = i == components.Length - 1;
                if (!AcceptStep(current, user, create, last)) return null;
            }

            var result = current;
            current = null;
            return result;
        }
        finally
        {
            current?.Dispose();
        }
    }

    static SafeFileHandle? OpenChild(SafeFileHandle parent, string name, bool create)
    {
        var (handle, error) = LinuxFileHandles.OpenEntry(parent, name, LinuxFileHandles.Metadata);
        if (handle is not null) return handle;
        if (!create || error != LinuxFileHandles.NotFound) return null;
        LinuxFileHandles.CreateDirectory(parent, name);
        return LinuxFileHandles.OpenEntry(parent, name, LinuxFileHandles.Metadata).Handle;
    }

    static bool AcceptStep(SafeFileHandle? descriptor, uint user, bool create, bool last) =>
        descriptor is not null && Accept(descriptor, user, requireOwner: create || last, requirePrivate: create && last);

    static bool Accept(SafeFileHandle descriptor, uint user, bool requireOwner, bool requirePrivate) =>
        LinuxFileHandles.HasPrivateStorageSemantics(descriptor) && IsTrusted(LinuxFileHandles.Inspect(descriptor), user, requireOwner, requirePrivate);
}
