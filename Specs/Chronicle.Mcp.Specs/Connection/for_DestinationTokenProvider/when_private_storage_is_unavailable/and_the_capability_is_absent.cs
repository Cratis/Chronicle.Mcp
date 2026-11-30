// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Connections;
using NSubstitute;

namespace Cratis.Chronicle.Mcp.Connection.for_DestinationTokenProvider.when_private_storage_is_unavailable;

public class and_the_capability_is_absent : Specification
{
    ITokenProvider _inner;
    CancellationToken _cancellation;
    string? _initial;
    string? _updated;
    Exception? _failure;
    int _attempts;

    void Establish()
    {
        _inner = Substitute.For<ITokenProvider, IDisposable>();
        _cancellation = TestContext.Current.CancellationToken;
        _inner.GetAccessToken(_cancellation).Returns("initial fixture");
        _inner.Refresh(_cancellation).Returns("updated fixture");
        _inner.Refresh(Arg.Is<CancellationToken>(token => token != _cancellation))
            .Returns(call => Task.FromException<string?>(new OperationCanceledException(call.Arg<CancellationToken>())));
    }

    async Task Because()
    {
        using var provider = new DestinationTokenProvider(_inner, "example.invalid", () =>
        {
            _attempts++;
            return null;
        });
        _initial = await provider.GetAccessToken(_cancellation);
        _updated = await provider.Refresh(_cancellation);
        using var source = new CancellationTokenSource();
        _failure = await Catch.Exception(async () => await provider.Refresh(source.Token));
    }

    [Fact] void should_return_the_inner_result() => _initial.ShouldEqual("initial fixture");
    [Fact] void should_return_the_inner_refresh() => _updated.ShouldEqual("updated fixture");
    [Fact] void should_propagate_inner_cancellation() => (_failure is OperationCanceledException).ShouldBeTrue();
    [Fact] void should_dispose_the_inner_provider() => ((IDisposable)_inner).Received(1).Dispose();
    [Fact] void should_not_retry_unavailable_persistence() => _attempts.ShouldEqual(1);
}
