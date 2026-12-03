// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Chronicle.Mcp.Specs.Tools.for_DiagnosticTextScreen;
using Cratis.Chronicle.Mcp.Tools;

namespace Cratis.Chronicle.Mcp.Specs.Tools.for_FailedPartitionTools.when_explaining_a_failed_partition;

public class and_a_diagnostic_contains_a_signed_url : given.a_failed_partition_query
{
    void Establish()
    {
        var attempt = _failure.Attempts.Single();
        attempt.Messages = [SignedDiagnosticFixture.Neighbor, SignedDiagnosticFixture.LongMessage()];
        attempt.StackTrace = SignedDiagnosticFixture.LongStack();
    }

    async Task Because() => _result = await FailedPartitionTools.ExplainFailedPartition(_services, _configuration, FailureId);

    [Fact] void should_withhold_the_whole_message_without_changing_the_neighbor() => _result.Attempt!.Messages.ShouldEqual(SignedDiagnosticFixture.Neighbor, "[withheld]");
    [Fact] void should_withhold_the_whole_stack() => _result.Attempt!.StackTrace.ShouldEqual("[withheld]");
    [Fact] void should_flag_withholding() => _result.DiagnosticsRedacted.ShouldBeTrue();
    [Fact] void should_flag_original_message_length() => _result.Attempt!.MessageTextTruncated.ShouldBeTrue();
    [Fact] void should_flag_original_stack_length() => _result.Attempt!.StackTraceTruncated.ShouldBeTrue();
    [Fact] void should_not_expose_raw_diagnostics() => Assert.DoesNotMatch("sample[.]invalid|not-usable|Fixture (message|stack) prefix", JsonSerializer.Serialize(_result));
}
