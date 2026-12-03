// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net;

namespace Cratis.Chronicle.Mcp.Connection.for_ChronicleMcpServiceCollectionExtensions.when_creating_a_connection;

public class and_the_channel_resolves_another_node : given.a_loopback_token_endpoint
{
    Exchange _exchange;

    async Task Because() => _exchange = await RequestToken(HttpStatusCode.OK, connectionStartedElsewhere: true);

    [Fact] void should_obtain_the_token_from_the_node_in_use() => _exchange.Token.ShouldEqual(_dummyToken);
    [Fact] void should_call_the_current_endpoint_once() => _exchange.EndpointCalls.ShouldEqual(1);
}
