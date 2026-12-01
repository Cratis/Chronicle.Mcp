// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using NSubstitute;

namespace Cratis.Chronicle.Mcp.Connection.for_DestinationTokenProvider.when_persisting_a_cache_record;

public class and_the_issuer_expiry_is_far_away : given.a_token_provider
{
    DateTimeOffset _stored;

    void Establish() => _inner.GetAccessToken().Returns(SignedCredential("long", DateTimeOffset.UtcNow.AddDays(30)));

    async Task Because()
    {
        await _provider.GetAccessToken();
        using var document = JsonDocument.Parse(await File.ReadAllTextAsync(_cachePath, TestContext.Current.CancellationToken));
        _stored = document.RootElement.GetProperty("Expiry").GetDateTimeOffset();
    }

    [Fact(Skip = CachePlatform.RequiresLinux, SkipType = typeof(CachePlatform), SkipUnless = nameof(CachePlatform.IsSupported))]
    void should_retain_for_at_most_55_minutes() => (_stored <= DateTimeOffset.UtcNow.AddMinutes(55)).ShouldBeTrue();
}
