// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net;

namespace Cratis.Chronicle.Mcp.Connection.for_ChronicleMcpServiceCollectionExtensions.when_requesting_an_oauth_token;

public class and_the_endpoint_returns_a_redirect : given.a_loopback_token_endpoint
{
    HttpStatusCode[] _redirects;
    Exchange[] _exchanges;

    void Establish() => _redirects = [HttpStatusCode.TemporaryRedirect, HttpStatusCode.PermanentRedirect];

    async Task Because() => _exchanges = await Task.WhenAll(_redirects.Select(status => RequestToken(status)));

    [Fact] void should_fail_acquisition_with_each_redirect_status() => _exchanges.Select(exchange => exchange.FailureStatus).ShouldEqual(_redirects.Cast<HttpStatusCode?>());
    [Fact] void should_call_each_configured_endpoint_once() => _exchanges.Select(exchange => exchange.EndpointCalls).ShouldEqual([1, 1]);
    [Fact] void should_not_call_either_alternate_route() => _exchanges.Select(exchange => exchange.AlternateCalls).ShouldEqual([0, 0]);
}
