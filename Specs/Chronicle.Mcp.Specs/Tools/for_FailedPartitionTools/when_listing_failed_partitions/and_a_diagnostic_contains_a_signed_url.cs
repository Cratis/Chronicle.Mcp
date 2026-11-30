// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Chronicle.Mcp.Specs.Tools.for_DiagnosticTextScreen;
using Cratis.Chronicle.Mcp.Tools;

namespace Cratis.Chronicle.Mcp.Specs.Tools.for_FailedPartitionTools.when_listing_failed_partitions;

public class and_a_diagnostic_contains_a_signed_url : given.a_failed_partition_query
{
    FailedPartitionDescriptor _row;

    void Establish() => _failure.Attempts.Single().Messages = [SignedDiagnosticFixture.Neighbor, SignedDiagnosticFixture.LongMessage()];

    async Task Because() => _row = (await FailedPartitionTools.ListFailedPartitions(_services, _configuration)).Single();

    [Fact] void should_keep_only_the_clean_neighbor_and_withholding_marker() => _row.LastFailureReason.ShouldEqual(SignedDiagnosticFixture.Neighbor + " | [withheld]");
    [Fact] void should_flag_withholding() => _row.DiagnosticsRedacted.ShouldBeTrue();
    [Fact] void should_not_expose_the_raw_message() => Assert.DoesNotMatch("sample[.]invalid|not-usable|Fixture message prefix", JsonSerializer.Serialize(_row));
}
