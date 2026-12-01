// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Mcp.Tools.Design;
using NSubstitute;

namespace Cratis.Chronicle.Mcp.Specs.Tools.Design.for_AdHocProjectionTools;

public class when_no_event_types_are_selected : given.a_sequence
{
    Exception _error;

    async Task Because() => _error = await Catch.Exception(() => AdHocProjectionTools.RunAdHocProjection(_services, _configuration, " , "));

    [Fact] void should_reject_the_selection() => Assert.IsType<ArgumentException>(_error);
    [Fact] void should_not_read_the_sequence() => Assert.Empty(_sequences.ReceivedCalls());
}
