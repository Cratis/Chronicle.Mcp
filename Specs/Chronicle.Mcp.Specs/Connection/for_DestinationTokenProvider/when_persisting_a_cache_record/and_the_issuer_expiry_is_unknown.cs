// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using NSubstitute;

namespace Cratis.Chronicle.Mcp.Connection.for_DestinationTokenProvider.when_persisting_a_cache_record;

public class and_the_issuer_expiry_is_unknown : given.a_token_provider
{
    void Establish() => _inner.GetAccessToken().Returns("opaque-fixture");
    async Task Because() => _result = await _provider.GetAccessToken();

    [Fact(Skip = CachePlatform.RequiresLinux, SkipType = typeof(CachePlatform), SkipUnless = nameof(CachePlatform.IsSupported))]
    void should_return_the_credential() => _result.ShouldEqual("opaque-fixture");

    [Fact(Skip = CachePlatform.RequiresLinux, SkipType = typeof(CachePlatform), SkipUnless = nameof(CachePlatform.IsSupported))]
    void should_not_persist_it() => File.Exists(_cachePath).ShouldBeFalse();
}
