// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text;
using System.Text.Json;
using Cratis.Chronicle.Contracts.Sequences;
using Grpc.Core;

namespace Cratis.Chronicle.Mcp.Tools.Design;

/// <summary>
/// Reads the events of an ad-hoc projection in bounded pages over a fixed range, declining instead of
/// returning a partial history when the read exceeds its budgets.
/// </summary>
static class AdHocEventReader
{
    /// <summary>
    /// The most events one projection may read.
    /// </summary>
    internal const int MaxEvents = 10_000;

    /// <summary>
    /// The most UTF-8 bytes of event content one projection may read.
    /// </summary>
    internal const int MaxContentBytes = 8 * 1024 * 1024;

    /// <summary>
    /// The number of events requested per page.
    /// </summary>
    internal const int PageSize = 500;

    const ulong EmptySentinel = ulong.MaxValue - 2;
    const string Narrow = "Narrow the projection with an eventSourceId or fewer event types.";

    /// <summary>
    /// Reads every matching event up to the tail captured at the start of the read.
    /// </summary>
    /// <param name="sequences">The event sequences service.</param>
    /// <param name="eventStore">The event store.</param>
    /// <param name="namespace">The namespace.</param>
    /// <param name="eventSequenceId">The event sequence.</param>
    /// <param name="eventSourceId">The optional event source to scope to.</param>
    /// <param name="eventTypeIds">The comma-separated event type ids to read.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The events in sequence order.</returns>
    /// <exception cref="InvalidOperationException">The read exceeds its budget or the server cannot page.</exception>
    internal static async Task<List<AdHocEvent>> Read(
        IEventSequences sequences,
        string eventStore,
        string @namespace,
        string eventSequenceId,
        string? eventSourceId,
        string eventTypeIds,
        CancellationToken cancellationToken)
    {
        var events = new List<AdHocEvent>();
        var tail = await sequences.TailSequenceNumber(
            new TailSequenceNumberRequest
            {
                EventStore = eventStore,
                Namespace = @namespace,
                EventSequenceId = eventSequenceId,
                EventSourceId = eventSourceId,
                EventTypeIds = eventTypeIds
            },
            cancellationToken);
        var until = QueryResults.Unwrap(tail).SequenceNumber;
        if (until >= EmptySentinel)
        {
            return events;
        }

        var from = 0UL;
        var pageSize = PageSize;
        var bytes = 0;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var request = new PageRequest
            {
                EventStore = eventStore,
                Namespace = @namespace,
                EventSequenceId = eventSequenceId,
                EventSourceId = eventSourceId,
                EventTypeIds = eventTypeIds,
                From = from,
                Until = until,
                Count = pageSize
            };

            EventSequencePageResponse page;
            try
            {
                page = QueryResults.Unwrap(await sequences.Page(request, cancellationToken));
            }
            catch (RpcException exception) when (exception.StatusCode == StatusCode.ResourceExhausted && pageSize > 1)
            {
                pageSize /= 2;
                continue;
            }
            catch (RpcException exception) when (exception.StatusCode == StatusCode.Unimplemented)
            {
                throw new InvalidOperationException("The server cannot page events, so the ad-hoc projection cannot bound its read.");
            }

            foreach (var evt in page.Events ?? [])
            {
                bytes += Encoding.UTF8.GetByteCount(evt.Content ?? string.Empty);
                if (events.Count >= MaxEvents || bytes > MaxContentBytes)
                {
                    throw new InvalidOperationException($"The ad-hoc projection exceeds its budget of {MaxEvents} events or {MaxContentBytes / (1024 * 1024)} MiB of content. {Narrow}");
                }

                events.Add(new AdHocEvent(
                    evt.Context.EventSourceId,
                    evt.Context.EventType?.Id ?? string.Empty,
                    evt.Context.SequenceNumber,
                    (DateTimeOffset?)evt.Context.Occurred,
                    TryParse(evt.Content)));
            }

            if (page.Next is not { } next || next > until)
            {
                return events;
            }

            if (next <= from)
            {
                throw new InvalidOperationException("The server returned a page that did not advance, so the ad-hoc projection was declined.");
            }

            from = next;
        }
    }

    static JsonElement? TryParse(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<JsonElement>(content);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
