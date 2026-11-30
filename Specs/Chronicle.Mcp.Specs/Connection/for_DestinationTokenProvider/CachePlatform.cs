// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Chronicle.Mcp.Connection.for_DestinationTokenProvider;

/// <summary>Platform conditions for private cache specifications.</summary>
public static class CachePlatform
{
    /// <summary>The reason disk specifications are skipped on other platforms.</summary>
    public const string RequiresLinux = "Requires 64-bit Linux on x64 or arm64.";

    /// <summary>Gets whether the process has a supported Linux ABI.</summary>
    public static bool IsSupported => LinuxFileHandles.IsSupported;
}
