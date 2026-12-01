// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Chronicle.Mcp.Connection.for_DestinationTokenProvider;

public class when_cache_is_in_its_last_minute : given.a_token_provider
{
    void Establish() => Cache(Destination, DateTimeOffset.UtcNow.AddSeconds(30));
    async Task Because() => _result = await _provider.GetAccessToken();

    [Fact(Skip = CachePlatform.RequiresLinux, SkipType = typeof(CachePlatform), SkipUnless = nameof(CachePlatform.IsSupported))] void should_acquire_a_fresh_token() => _result.ShouldEqual(FreshToken);
}
