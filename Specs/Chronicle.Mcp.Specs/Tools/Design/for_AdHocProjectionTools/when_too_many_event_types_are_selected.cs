// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Mcp.Tools.Design;
using NSubstitute;

namespace Cratis.Chronicle.Mcp.Specs.Tools.Design.for_AdHocProjectionTools;

public class when_too_many_event_types_are_selected : given.a_sequence
{
    Exception _foldError;
    Exception _removalError;

    async Task Because()
    {
        var many = string.Join(',', Enumerable.Range(0, 101).Select(i => $"Type{i}"));
        _foldError = await Catch.Exception(() => AdHocProjectionTools.RunAdHocProjection(_services, _configuration, many));
        _removalError = await Catch.Exception(() => AdHocProjectionTools.RunAdHocProjection(_services, _configuration, "One", many));
    }

    [Fact] void should_reject_too_many_event_types() => Assert.IsType<ArgumentException>(_foldError);
    [Fact] void should_reject_too_many_removal_types() => Assert.IsType<ArgumentException>(_removalError);
    [Fact] void should_not_read_the_sequence() => Assert.Empty(_sequences.ReceivedCalls());
}
