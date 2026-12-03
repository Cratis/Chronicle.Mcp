// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Chronicle.Mcp.Tools.Design.for_ScreenplayConformanceTools.when_history_is_mutated_during_a_scan;

public class and_the_next_attempt_is_stable : a_namespace_audit
{
    void Establish() => _epochs = new([0, 2, 2, 2]);

    async Task Because() => await Audit(TestContext.Current.CancellationToken);

    [Fact] void should_return_a_report() => Body.TryGetProperty("error", out _).ShouldBeFalse();
    [Fact] void should_read_metadata_again_for_the_second_attempt() => _pages.Count.ShouldEqual(2);
}
