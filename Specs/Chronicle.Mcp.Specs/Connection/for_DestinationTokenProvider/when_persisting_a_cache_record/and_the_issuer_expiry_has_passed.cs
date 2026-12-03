// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using NSubstitute;

namespace Cratis.Chronicle.Mcp.Connection.for_DestinationTokenProvider.when_persisting_a_cache_record;

public class and_the_issuer_expiry_has_passed : given.a_token_provider
{
    void Establish() => _inner.GetAccessToken().Returns(SignedCredential("expired", DateTimeOffset.UtcNow.AddMinutes(-5)));
    async Task Because() => _result = await _provider.GetAccessToken();

    [Fact(Skip = CachePlatform.RequiresLinux, SkipType = typeof(CachePlatform), SkipUnless = nameof(CachePlatform.IsSupported))]
    void should_not_persist_it() => File.Exists(_cachePath).ShouldBeFalse();
}
