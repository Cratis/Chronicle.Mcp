// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using NSubstitute;

namespace Cratis.Chronicle.Mcp.Connection.for_DestinationTokenProvider.when_using_a_disk_cache;

public class and_the_storage_is_private : given.a_token_provider
{
    FileMetadata? _directoryMetadata;
    FileMetadata? _entryMetadata;
    CancellationToken _cancellation;

    async Task Because()
    {
        _cancellation = TestContext.Current.CancellationToken;
        _inner.GetAccessToken(_cancellation).Returns("fresh-token");
        Directory.Delete(_cacheDirectory);
        await _provider.GetAccessToken(_cancellation);
        using var reader = new DestinationTokenProvider(_inner, Destination, OpenStorage);
        _result = await reader.GetAccessToken(_cancellation);
        using var directory = LinuxFileHandles.OpenAnchor(_cacheDirectory);
        using var entry = LinuxFileHandles.OpenEntry(directory!, Path.GetFileName(_cachePath), LinuxFileHandles.Metadata).Handle;
        _directoryMetadata = LinuxFileHandles.Inspect(directory!);
        _entryMetadata = LinuxFileHandles.Inspect(entry!);
    }

    [Fact(Skip = CachePlatform.RequiresLinux, SkipType = typeof(CachePlatform), SkipUnless = nameof(CachePlatform.IsSupported))]
    void should_round_trip_the_token() => _result.ShouldEqual("fresh-token");

    [Fact(Skip = CachePlatform.RequiresLinux, SkipType = typeof(CachePlatform), SkipUnless = nameof(CachePlatform.IsSupported))]
    void should_authenticate_only_once() => _inner.Received(1).GetAccessToken(_cancellation);

    [Fact(Skip = CachePlatform.RequiresLinux, SkipType = typeof(CachePlatform), SkipUnless = nameof(CachePlatform.IsSupported))]
    void should_create_a_private_directory() => PrivateCacheDirectory.IsTrusted(_directoryMetadata, LinuxFileHandles.EffectiveUser, requireOwner: true, requirePrivate: true).ShouldBeTrue();

    [Fact(Skip = CachePlatform.RequiresLinux, SkipType = typeof(CachePlatform), SkipUnless = nameof(CachePlatform.IsSupported))]
    void should_create_a_private_regular_entry() => PrivateTokenStorage.IsPrivate(_entryMetadata, LinuxFileHandles.EffectiveUser).ShouldBeTrue();
}
