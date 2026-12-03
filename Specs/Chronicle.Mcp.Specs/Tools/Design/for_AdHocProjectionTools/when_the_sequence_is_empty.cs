// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Mcp.Tools.Design;

namespace Cratis.Chronicle.Mcp.Specs.Tools.Design.for_AdHocProjectionTools;

public class when_the_sequence_is_empty : given.a_sequence
{
    AdHocProjectionResult _result;

    void Establish() => _tail = ulong.MaxValue;

    async Task Because() => _result = await AdHocProjectionTools.RunAdHocProjection(_services, _configuration, "Hired");

    [Fact] void should_return_no_instances() => _result.TotalInstances.ShouldEqual(0);
    [Fact] void should_not_page() => _pageRequests.Count.ShouldEqual(0);
}
