// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using NSubstitute;

namespace Cratis.Chronicle.Mcp.Connection.for_DestinationTokenProvider.when_persisting_a_cache_record;

public class and_the_inner_provider_reuses_a_credential : given.a_token_provider
{
    DateTimeOffset _first;
    DateTimeOffset _second;

    void Establish() => _inner.Refresh().Returns(FreshToken);

    async Task Because()
    {
        await _provider.GetAccessToken();
        _first = await StoredExpiry();
        await Task.Delay(1100, TestContext.Current.CancellationToken);
        await _provider.Refresh();
        _second = await StoredExpiry();
    }

    async Task<DateTimeOffset> StoredExpiry()
    {
        using var document = JsonDocument.Parse(await File.ReadAllTextAsync(_cachePath, TestContext.Current.CancellationToken));
        return document.RootElement.GetProperty("Expiry").GetDateTimeOffset();
    }

    [Fact(Skip = CachePlatform.RequiresLinux, SkipType = typeof(CachePlatform), SkipUnless = nameof(CachePlatform.IsSupported))]
    void should_not_move_the_expiry_forward() => _second.ShouldEqual(_first);
}
