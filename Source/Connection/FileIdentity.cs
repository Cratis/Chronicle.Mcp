// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace Cratis.Chronicle.Mcp.Connection;

/// <summary>The stable identity of an open Linux inode.</summary>
/// <param name="DeviceMajor">The major device number.</param>
/// <param name="DeviceMinor">The minor device number.</param>
/// <param name="Inode">The inode number.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct FileIdentity(uint DeviceMajor, uint DeviceMinor, ulong Inode);
