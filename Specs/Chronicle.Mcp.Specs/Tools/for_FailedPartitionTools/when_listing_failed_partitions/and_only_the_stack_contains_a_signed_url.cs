// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Chronicle.Mcp.Specs.Tools.for_DiagnosticTextScreen;
using Cratis.Chronicle.Mcp.Tools;

namespace Cratis.Chronicle.Mcp.Specs.Tools.for_FailedPartitionTools.when_listing_failed_partitions;

public class and_only_the_stack_contains_a_signed_url : given.a_failed_partition_query
{
    FailedPartitionDescriptor _row;

    void Establish() => _failure.Attempts.Single().StackTrace = SignedDiagnosticFixture.LongStack();

    async Task Because() => _row = (await FailedPartitionTools.ListFailedPartitions(_services, _configuration)).Single();

    [Fact] void should_keep_the_clean_reason() => _row.LastFailureReason.ShouldEqual("Sample failure");
    [Fact] void should_flag_withholding_even_without_a_displayed_stack() => _row.DiagnosticsRedacted.ShouldBeTrue();
    [Fact] void should_not_expose_the_stack() => Assert.DoesNotMatch("sample[.]invalid|not-usable|Fixture stack prefix", JsonSerializer.Serialize(_row));
}
