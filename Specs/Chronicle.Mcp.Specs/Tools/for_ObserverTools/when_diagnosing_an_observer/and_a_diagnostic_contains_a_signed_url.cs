// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Chronicle.Mcp.Specs.Tools.for_DiagnosticTextScreen;
using Cratis.Chronicle.Mcp.Tools;

namespace Cratis.Chronicle.Mcp.Specs.Tools.for_ObserverTools.when_diagnosing_an_observer;

public class and_a_diagnostic_contains_a_signed_url : given.an_observer_query
{
    FailedPartitionAttemptExplanation Attempt => _result.Failures.Rows.Single().Attempt!;

    void Establish()
    {
        var failure = Failure("sample-partition");
        failure.Attempts =
        [
            new()
            {
                Occurred = Occurred,
                Messages = [SignedDiagnosticFixture.Neighbor, SignedDiagnosticFixture.LongMessage()],
                StackTrace = SignedDiagnosticFixture.LongStack()
            }
        ];
        WithFailures(failure);
    }

    async Task Because() => _result = await Diagnose();

    [Fact] void should_withhold_the_whole_message_without_changing_the_neighbor() => Attempt.Messages.ShouldEqual(SignedDiagnosticFixture.Neighbor, "[withheld]");
    [Fact] void should_withhold_the_whole_stack() => Attempt.StackTrace.ShouldEqual("[withheld]");
    [Fact] void should_flag_withholding_on_the_failure_row() => _result.Failures.Rows.Single().DiagnosticsRedacted.ShouldBeTrue();
    [Fact] void should_not_expose_raw_diagnostics() => Assert.DoesNotMatch("sample[.]invalid|not-usable|Fixture (message|stack) prefix", JsonSerializer.Serialize(_result));
}
