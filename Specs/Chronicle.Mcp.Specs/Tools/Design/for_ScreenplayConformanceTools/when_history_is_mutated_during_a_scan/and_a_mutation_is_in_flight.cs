// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Chronicle.Mcp.Tools.Design.for_ScreenplayConformanceTools.when_history_is_mutated_during_a_scan;

public class and_a_mutation_is_in_flight : a_namespace_audit
{
    void Establish() => _epochs = new([1, 2, 2]);

    async Task Because() => await Audit(TestContext.Current.CancellationToken);

    [Fact] void should_return_a_report_once_it_completes() => Body.TryGetProperty("error", out _).ShouldBeFalse();
    [Fact] void should_not_read_metadata_during_the_mutation() => _pages.Count.ShouldEqual(1);
}
