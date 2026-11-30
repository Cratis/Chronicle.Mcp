// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using NSubstitute;

namespace Cratis.Chronicle.Mcp.Connection.for_DestinationTokenProvider.when_publishing_a_cache_record;

public class and_refresh_fails : given.a_token_provider
{
    readonly InvalidOperationException _failure = new("Fixture refresh failure");
    Exception? _observed;

    void Establish()
    {
        Cache(Destination);
        _inner.Refresh().Returns(Task.FromException<string?>(_failure));
    }

    async Task Because()
    {
        _observed = await Catch.Exception(async () => await _provider.Refresh());
        _result = await _provider.GetAccessToken();
    }

    [Fact(Skip = CachePlatform.RequiresLinux, SkipType = typeof(CachePlatform), SkipUnless = nameof(CachePlatform.IsSupported))]
    void should_propagate_the_inner_error() => ReferenceEquals(_observed, _failure).ShouldBeTrue();

    [Fact(Skip = CachePlatform.RequiresLinux, SkipType = typeof(CachePlatform), SkipUnless = nameof(CachePlatform.IsSupported))]
    void should_not_reuse_the_invalidated_record() => _result.ShouldEqual("fresh-token");
}
