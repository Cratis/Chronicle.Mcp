// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Chronicle.Mcp.Tools.Design.Conformance;

/// <summary>
/// Accepts a conformance snapshot only when no revision or redaction touched the sequence while it was read.
/// </summary>
static class ConformanceStability
{
    const int AttemptLimit = 3;

    /// <summary>
    /// Captures a snapshot bracketed by the sequence's mutation epoch, retrying while history changes.
    /// </summary>
    /// <param name="reads">The Chronicle metadata reader.</param>
    /// <param name="clock">The clock used to timestamp evidence.</param>
    /// <param name="capture">Reads the snapshot at the observed tail and capture time.</param>
    /// <param name="cancellationToken">The scan cancellation token.</param>
    /// <returns>A snapshot read while the mutation epoch stayed even and unchanged.</returns>
    /// <exception cref="ConformanceReadException">The server reports no mutation epoch, or the history never settled.</exception>
    internal static async Task<ConformanceSnapshot> Settle(
        ConformanceObservations reads,
        TimeProvider clock,
        Func<(long? Tail, DateTimeOffset CapturedAt), Task<ConformanceSnapshot>> capture,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < AttemptLimit; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await TryCapture(reads, clock, capture) is { } snapshot) return snapshot;
        }

        throw new ConformanceReadException(ConformanceReadException.Unstable);
    }

    static async Task<ConformanceSnapshot?> TryCapture(
        ConformanceObservations reads,
        TimeProvider clock,
        Func<(long? Tail, DateTimeOffset CapturedAt), Task<ConformanceSnapshot>> capture)
    {
        var opening = await reads.Tail();
        if (opening.Epoch is not { } epoch) throw new ConformanceReadException(ConformanceReadException.Unverifiable);
        if (epoch % 2 == 1) return null;

        var snapshot = await capture((opening.Position, clock.GetUtcNow()));
        var closing = await reads.Tail();
        if (closing.Epoch is not { } closingEpoch) throw new ConformanceReadException(ConformanceReadException.Unverifiable);
        return closingEpoch == epoch ? snapshot : null;
    }
}
