// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Chronicle.Mcp.Tools.Design.for_ScreenplayConformanceTools.when_history_is_mutated_during_a_scan;

public class and_it_never_settles : a_namespace_audit
{
    void Establish() => _epochs = new([0, 2, 2, 4, 4, 6]);

    async Task Because() => await Audit(TestContext.Current.CancellationToken);

    [Fact] void should_decline_as_unstable() => Body.GetProperty("error").GetProperty("code").GetString().ShouldEqual("conformance_snapshot_unstable");
    [Fact] void should_not_report_partial_coverage() => Body.TryGetProperty("coverage", out _).ShouldBeFalse();
}
