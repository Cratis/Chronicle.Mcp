// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Chronicle.Mcp.Tools.Design.for_ScreenplayConformanceTools.when_history_is_mutated_during_a_scan;

public class and_the_closing_read_has_no_epoch : a_namespace_audit
{
    void Establish() => _epochs = new([0, null]);

    async Task Because() => await Audit(TestContext.Current.CancellationToken);

    [Fact] void should_decline_as_unverifiable() => Body.GetProperty("error").GetProperty("code").GetString().ShouldEqual("conformance_snapshot_unverifiable");
}
