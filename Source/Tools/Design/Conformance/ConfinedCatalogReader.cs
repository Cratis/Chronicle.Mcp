// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Mcp.Connection;
using Microsoft.Win32.SafeHandles;

namespace Cratis.Chronicle.Mcp.Tools.Design.Conformance;

/// <summary>
/// Reads bounded snapshots of regular .play files beneath a pinned Linux root.
/// </summary>
/// <param name="flags">The native open options for this host.</param>
/// <param name="root">The owned handle for the pinned directory.</param>
/// <param name="reopen">An optional observation seam for the verified read open.</param>
internal sealed class ConfinedCatalogReader(
    LinuxCatalogInterop.OpenFlags flags,
    SafeFileHandle root,
    Func<SafeFileHandle, FileIdentity, SafeFileHandle?>? reopen = null) : IDisposable
{
    /// <inheritdoc/>
    public void Dispose() => root.Dispose();

    /// <summary>Reads an already-verified descriptor, rejecting any change in its recorded length.</summary>
    /// <param name="document">The opened regular file.</param>
    /// <param name="expectedSize">The bounded size previously reported by the descriptor.</param>
    /// <param name="cancellationToken">The caller's cancellation token.</param>
    /// <returns>The retrieved bytes, or null on a read failure or change in size.</returns>
    internal static byte[]? ReadContents(SafeFileHandle document, int expectedSize, CancellationToken cancellationToken)
    {
        var buffer = new byte[expectedSize + 1];
        var length = 0;
        while (length <= expectedSize)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var read = LinuxCatalogInterop.Read(document, buffer.AsSpan(length));
            if (read < 0) return null;
            if (read == 0) return length == expectedSize ? buffer[..length] : null;
            length += read;
        }

        return null;
    }

    /// <summary>Pins and validates the entire relative path before reopening its inode for reading.</summary>
    /// <param name="path">The relative document path.</param>
    /// <param name="budget">The remaining aggregate byte budget.</param>
    /// <param name="cancellationToken">The caller's cancellation token.</param>
    /// <returns>The bytes on success, or whether refusal was due to the byte budget.</returns>
    internal (byte[]? Bytes, bool OverBudget) Read(string path, int budget, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!CatalogPaths.TryDocument(path, out _)) return (null, false);
        using var document = LinuxCatalogInterop.OpenDocument(flags, root, path).Handle;
        if (document is null) return (null, false);
        try
        {
            if (LinuxCatalogInterop.InspectDocument(document) is not { } metadata) return (null, false);
            if (budget < 0 || metadata.Size > (ulong)budget) return (null, true);
            cancellationToken.ThrowIfCancellationRequested();
            using var readable = reopen is null
                ? LinuxCatalogInterop.ReopenDocument(document, metadata.Identity)
                : reopen(document, metadata.Identity);
            return readable is null ? (null, false) : (ReadContents(readable, (int)metadata.Size, cancellationToken), false);
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException)
        {
            return (null, false);
        }
    }
}
