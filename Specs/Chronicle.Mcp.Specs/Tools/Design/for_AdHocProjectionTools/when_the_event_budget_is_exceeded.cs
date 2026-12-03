// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Mcp.Tools.Design;

namespace Cratis.Chronicle.Mcp.Specs.Tools.Design.for_AdHocProjectionTools;

public class when_the_event_budget_is_exceeded : given.a_sequence
{
    Exception _error;

    void Establish()
    {
        _tail = 10_000;
        _pages = request => Page(request.From.GetValueOrDefault(), request.Until.GetValueOrDefault(), request.Count);
    }

    async Task Because() => _error = await Catch.Exception(() => AdHocProjectionTools.RunAdHocProjection(_services, _configuration, "Hired"));

    [Fact] void should_decline() => Assert.IsType<InvalidOperationException>(_error);
    [Fact] void should_stop_reading_once_over_budget() => _pageRequests.Count.ShouldEqual(21);
}
