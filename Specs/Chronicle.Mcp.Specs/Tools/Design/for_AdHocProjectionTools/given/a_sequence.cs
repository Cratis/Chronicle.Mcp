// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Contracts;
using Cratis.Chronicle.Contracts.Queries;
using Cratis.Chronicle.Contracts.Sequences;
using Cratis.Chronicle.Mcp.Configuration;
using Cratis.Chronicle.Mcp.Tools.Design;
using Microsoft.Extensions.Options;
using NSubstitute;
using ProtoBuf.Grpc;

namespace Cratis.Chronicle.Mcp.Specs.Tools.Design.for_AdHocProjectionTools.given;

public class a_sequence : Specification
{
    protected IServices _services;
    protected IEventSequences _sequences;
    protected ChronicleConnectionConfiguration _configuration;
    protected ulong _tail;
    protected List<PageRequest> _pageRequests;
    protected List<TailSequenceNumberRequest> _tailRequests;
    protected Func<PageRequest, EventSequencePageResponse> _pages;

    void Establish()
    {
        _configuration = new(Options.Create(new McpServerOptions { UseCliConfiguration = false, EventStore = "Store", Namespace = "Tenant" }));
        _tail = 4;
        _pageRequests = [];
        _tailRequests = [];
        _pages = request => new() { Events = Matching(request.From.GetValueOrDefault(), request.Until.GetValueOrDefault(), request.Count, 0) };
        _services = Substitute.For<IServices>();
        _sequences = Substitute.For<IEventSequences>();
        _services.Sequences.Returns(_sequences);
        _sequences.TailSequenceNumber(Arg.Any<TailSequenceNumberRequest>(), Arg.Any<CallContext>()).Returns(call =>
        {
            _tailRequests.Add(call.Arg<TailSequenceNumberRequest>());
            return new QueryResult<EventSequenceTailResponse> { Data = new() { SequenceNumber = _tail } };
        });
        _sequences.Page(Arg.Any<PageRequest>(), Arg.Any<CallContext>()).Returns(call =>
        {
            _pageRequests.Add(call.Arg<PageRequest>());
            return new QueryResult<EventSequencePageResponse> { Data = _pages(call.Arg<PageRequest>()) };
        });
    }

    protected static AppendedEventResponse EventAt(ulong position, string content = "{\"Name\":\"Sample\"}") => new()
    {
        Context = new()
        {
            SequenceNumber = position,
            EventType = new() { Id = "Hired", Generation = 1 },
            EventSourceId = $"source-{position}"
        },
        Content = content
    };

    protected static List<AppendedEventResponse> Matching(ulong from, ulong until, int count, ulong skip) =>
        [.. Enumerable.Range(0, count).Select(offset => from + (ulong)offset).Where(position => position <= until).Select(position => EventAt(position))];

    protected static EventSequencePageResponse Page(ulong from, ulong until, int count) =>
        new() { Events = Matching(from, until, count, 0), Next = from + (ulong)count <= until ? from + (ulong)count : null };
}
