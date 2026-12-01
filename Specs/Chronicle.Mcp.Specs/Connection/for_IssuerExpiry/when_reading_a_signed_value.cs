// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Chronicle.Mcp.Connection.for_IssuerExpiry;

public class when_reading_a_signed_value : given.a_compact_value_factory
{
    const long ExpirySeconds = 4102444800;
    DateTimeOffset? _result;

    void Because() => _result = IssuerExpiry.Of(Compact($"{{\"sub\":\"fixture\",\"exp\":{ExpirySeconds}}}"));

    [Fact] void should_return_the_issuer_expiry() => _result.ShouldEqual(DateTimeOffset.FromUnixTimeSeconds(ExpirySeconds));
}
