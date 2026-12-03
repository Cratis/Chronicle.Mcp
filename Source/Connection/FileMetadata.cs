// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace Cratis.Chronicle.Mcp.Connection;

/// <summary>Verified metadata from a pinned Linux file descriptor.</summary>
/// <param name="Mode">The complete Linux mode bits.</param>
/// <param name="Owner">The file owner.</param>
/// <param name="Links">The hard-link count.</param>
/// <param name="Identity">The inode identity.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct FileMetadata(ushort Mode, uint Owner, uint Links, FileIdentity Identity)
{
    /// <summary>Gets the file size in bytes.</summary>
    internal ulong Size { get; init; }

    /// <summary>Gets the entry type.</summary>
    internal ushort Type => (ushort)(Mode & 0xf000);

    /// <summary>Gets the permission and special mode bits.</summary>
    internal int Permissions => Mode & 0x0fff;
}
