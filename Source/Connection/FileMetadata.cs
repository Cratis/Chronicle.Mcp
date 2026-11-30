// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Chronicle.Mcp.Connection;

/// <summary>The stable identity of an open Linux inode.</summary>
/// <param name="DeviceMajor">The major device number.</param>
/// <param name="DeviceMinor">The minor device number.</param>
/// <param name="Inode">The inode number.</param>
internal readonly record struct FileIdentity(uint DeviceMajor, uint DeviceMinor, ulong Inode);

/// <summary>Verified metadata from a pinned Linux file descriptor.</summary>
/// <param name="Mode">The complete Linux mode bits.</param>
/// <param name="Owner">The file owner.</param>
/// <param name="Links">The hard-link count.</param>
/// <param name="Size">The file size in bytes.</param>
/// <param name="Identity">The inode identity.</param>
internal readonly record struct FileMetadata(ushort Mode, uint Owner, uint Links, ulong Size, FileIdentity Identity)
{
    /// <summary>Gets the entry type.</summary>
    internal ushort Type => (ushort)(Mode & 0xf000);

    /// <summary>Gets the permission and special mode bits.</summary>
    internal int Permissions => Mode & 0x0fff;
}
