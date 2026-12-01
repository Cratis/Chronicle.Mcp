// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Mcp.Tools.Design;

namespace Cratis.Chronicle.Mcp.Specs.Tools.Design.for_AdHocProjectionTools;

public class when_reading_several_pages : given.a_sequence
{
    AdHocProjectionResult _result;

    void Establish()
    {
        _tail = 1_199;
        _pages = request => Page(request.From.GetValueOrDefault(), request.Until.GetValueOrDefault(), request.Count);
    }

    async Task Because() => _result = await AdHocProjectionTools.RunAdHocProjection(_services, _configuration, "Hired", limit: 5);

    [Fact] void should_fold_every_event() => _result.FoldedEvents.ShouldEqual(1_200);
    [Fact] void should_follow_the_cursor() => _pageRequests.Select(request => request.From.GetValueOrDefault()).ShouldEqual(0UL, 500UL, 1_000UL);
    [Fact] void should_stop_at_the_captured_tail() => Assert.All(_pageRequests, request => Assert.Equal(1_199UL, request.Until));
    [Fact] void should_filter_by_the_selected_types() => Assert.All(_pageRequests, request => Assert.Equal("Hired", request.EventTypeIds));
    [Fact] void should_return_only_the_limit() => _result.Instances.Count.ShouldEqual(5);
}
