// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace Cratis.Chronicle.Mcp.Connection.for_LinuxFileHandles;

public class when_selecting_open_flags
{
    [Theory]
    [InlineData(Architecture.X64, 0x2a0000, 0xa00c1, 0x2b0000)]
    [InlineData(Architecture.Arm64, 0x288000, 0x880c1, 0x28c000)]
    public void should_use_the_linux_abi_values(Architecture architecture, int metadata, int createNew, int directory)
    {
        var flags = LinuxFileHandles.GetOpenFlags(architecture);
        Assert.Equal((metadata, createNew, directory), flags);
    }

    [Fact] void should_not_select_flags_for_an_unsupported_abi() => LinuxFileHandles.GetOpenFlags(Architecture.X86).ShouldBeNull();
}
