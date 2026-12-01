// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Chronicle.Mcp.Tools.Design.for_ScreenplayConformanceTools;

public class when_the_server_reports_no_mutation_epoch : a_namespace_audit
{
    void Establish() => _epoch = null;

    async Task Because() => await Audit(TestContext.Current.CancellationToken);

    [Fact] void should_decline_as_unverifiable() => Body.GetProperty("error").GetProperty("code").GetString().ShouldEqual("conformance_snapshot_unverifiable");
    [Fact] void should_not_read_metadata() => _pages.Count.ShouldEqual(0);
}
