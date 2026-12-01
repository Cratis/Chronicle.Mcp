// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Mcp.Tools.Design.Conformance;

namespace Cratis.Chronicle.Mcp.Connection.for_ChronicleConnectionLimits;

public class when_choosing_audit_limits : Specification
{
    ChronicleConnectionLimits _audit;
    ChronicleConnectionLimits _main;

    void Because()
    {
        _audit = ChronicleConnectionLimits.For(audit: true);
        _main = ChronicleConnectionLimits.For(audit: false);
    }

    [Fact] void should_keep_failover_on_the_audit_connection() => _audit.SkipKeepAlive.ShouldBeFalse();
    [Fact] void should_keep_failover_on_the_main_connection() => _main.SkipKeepAlive.ShouldBeFalse();
    [Fact] void should_bound_what_the_audit_connection_receives() => _audit.MaxReceiveBytes.ShouldEqual(ConformanceConnection.MaxReceiveBytes);
    [Fact] void should_not_change_the_main_receive_limit() => _main.MaxReceiveBytes.ShouldBeNull();
    [Fact] void should_not_limit_what_either_connection_sends() => (_audit.MaxSendBytes is null && _main.MaxSendBytes is null).ShouldBeTrue();
}
