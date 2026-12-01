// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Contracts.Sequences;
using Cratis.Chronicle.Mcp.Tools.Design;

namespace Cratis.Chronicle.Mcp.Specs.Tools.Design.for_AdHocProjectionTools;

public class when_the_byte_budget_is_exceeded : given.a_sequence
{
    Exception _error;

    void Establish()
    {
        _tail = 9;
        _pages = request => new EventSequencePageResponse { Events = [EventAt(request.From.GetValueOrDefault(), new string('x', 5 * 1024 * 1024)), EventAt(request.From.GetValueOrDefault() + 1, new string('x', 5 * 1024 * 1024))] };
    }

    async Task Because() => _error = await Catch.Exception(() => AdHocProjectionTools.RunAdHocProjection(_services, _configuration, "Hired"));

    [Fact] void should_decline() => Assert.IsType<InvalidOperationException>(_error);
}
