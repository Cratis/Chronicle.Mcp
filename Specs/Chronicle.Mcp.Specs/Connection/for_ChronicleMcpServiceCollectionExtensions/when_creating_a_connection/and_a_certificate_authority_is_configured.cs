// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net;

namespace Cratis.Chronicle.Mcp.Connection.for_ChronicleMcpServiceCollectionExtensions.when_creating_a_connection;

public class and_a_certificate_authority_is_configured : given.a_loopback_token_endpoint
{
    Exchange _trusted;
    Exchange _unconfigured;

    async Task Because()
    {
        _trusted = await RequestToken(HttpStatusCode.OK, trust: ServerTrust.IssuedByConfiguredAuthority);
        _unconfigured = await RequestToken(HttpStatusCode.OK, trust: ServerTrust.IssuedByUnconfiguredAuthority);
    }

    [Fact] void should_obtain_the_token_from_a_server_issued_by_the_configured_authority() => _trusted.Token.ShouldEqual(_dummyToken);
    [Fact] void should_not_reach_a_server_issued_by_an_unconfigured_authority() => _unconfigured.EndpointCalls.ShouldEqual(0);
    [Fact] void should_not_obtain_a_token_from_an_unconfigured_authority() => _unconfigured.Token.ShouldBeNull();
}
