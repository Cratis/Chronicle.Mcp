// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Chronicle.Mcp.Connection.for_DestinationTokenProvider.when_using_a_disk_cache;

public class and_metadata_is_not_admissible : Specification
{
    const uint EffectiveUser = 1000;
    const uint AnotherUser = 1001;
    bool[] _accepted;

    void Because()
    {
        var regular = new FileMetadata(0x8180, EffectiveUser, 1, default) { Size = 10 };
        var directory = new FileMetadata(0x41c0, EffectiveUser, 2, default);
        _accepted =
        [
            PrivateTokenStorage.IsPrivate(null, EffectiveUser),
            PrivateTokenStorage.IsPrivate(regular with { Owner = AnotherUser }, EffectiveUser),
            PrivateTokenStorage.IsPrivate(regular with { Links = 2 }, EffectiveUser),
            PrivateTokenStorage.IsPrivate(regular with { Mode = 0x81a0 }, EffectiveUser),
            PrivateTokenStorage.IsPrivate(directory, EffectiveUser),
            PrivateCacheDirectory.IsTrusted(null, EffectiveUser, requireOwner: true, requirePrivate: true),
            PrivateCacheDirectory.IsTrusted(directory with { Owner = AnotherUser }, EffectiveUser, requireOwner: false, requirePrivate: false),
            PrivateCacheDirectory.IsTrusted(directory with { Mode = 0x41d0 }, EffectiveUser, requireOwner: false, requirePrivate: false)
        ];
    }

    [Fact] void should_refuse_all_unverified_entries() => _accepted.Any(accepted => accepted).ShouldBeFalse();
}
