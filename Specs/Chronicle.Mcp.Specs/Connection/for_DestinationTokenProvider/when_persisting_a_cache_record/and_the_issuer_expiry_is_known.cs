// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;

namespace Cratis.Chronicle.Mcp.Connection.for_DestinationTokenProvider.when_persisting_a_cache_record;

public class and_the_issuer_expiry_is_known : given.a_token_provider
{
    DateTimeOffset _stored;

    async Task Because()
    {
        await _provider.GetAccessToken();
        using var document = JsonDocument.Parse(await File.ReadAllTextAsync(_cachePath, TestContext.Current.CancellationToken));
        _stored = document.RootElement.GetProperty("Expiry").GetDateTimeOffset();
    }

    [Fact(Skip = CachePlatform.RequiresLinux, SkipType = typeof(CachePlatform), SkipUnless = nameof(CachePlatform.IsSupported))]
    void should_not_outlive_the_issuer_expiry() => (_stored < DateTimeOffset.FromUnixTimeSeconds(IssuerExpiryTime.ToUnixTimeSeconds())).ShouldBeTrue();
}
