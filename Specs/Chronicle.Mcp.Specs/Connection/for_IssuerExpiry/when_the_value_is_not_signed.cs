// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Chronicle.Mcp.Connection.for_IssuerExpiry;

public class when_the_value_is_not_signed : given.a_compact_value_factory
{
    public static TheoryData<string> Credentials => new()
    {
        string.Empty,
        "opaque-fixture",
        "a.b.c.d.e",
        "header.!!!.signature",
        Compact("{\"sub\":\"fixture\"}"),
        Compact("{\"exp\":\"soon\"}"),
        Compact("{\"exp\":1.5}"),
        Compact("[1]"),
        Compact("not json")
    };

    [Theory]
    [MemberData(nameof(Credentials))]
    void should_not_report_an_expiry(string credential) => IssuerExpiry.Of(credential).ShouldBeNull();
}
