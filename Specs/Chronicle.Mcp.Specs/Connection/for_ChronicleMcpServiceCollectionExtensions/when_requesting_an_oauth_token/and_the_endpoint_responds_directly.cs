// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net;

namespace Cratis.Chronicle.Mcp.Connection.for_ChronicleMcpServiceCollectionExtensions.when_requesting_an_oauth_token;

public class and_the_endpoint_responds_directly : given.a_loopback_token_endpoint
{
    Exchange _exchange;

    async Task Because() => _exchange = await RequestToken(HttpStatusCode.OK);

    [Fact] void should_acquire_the_token_from_the_configured_endpoint() => _exchange.Token.ShouldEqual(_dummyToken);
}
