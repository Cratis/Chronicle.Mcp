// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using NSubstitute;

namespace Cratis.Chronicle.Mcp.Connection.for_DestinationTokenProvider.when_persisting_a_cache_record;

public class and_the_issuer_expiry_is_extreme : given.a_token_provider
{
    Exception _error;

    void Establish() => _inner.GetAccessToken().Returns(SignedCredential("extreme", DateTimeOffset.MinValue));
    async Task Because() => _error = await Catch.Exception(async () => _result = await _provider.GetAccessToken());

    [Fact(Skip = CachePlatform.RequiresLinux, SkipType = typeof(CachePlatform), SkipUnless = nameof(CachePlatform.IsSupported))] void should_not_throw() => _error.ShouldBeNull();
    [Fact(Skip = CachePlatform.RequiresLinux, SkipType = typeof(CachePlatform), SkipUnless = nameof(CachePlatform.IsSupported))] void should_not_persist_it() => File.Exists(_cachePath).ShouldBeFalse();
}
