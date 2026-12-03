// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Chronicle.Mcp.Connection.for_DestinationTokenProvider.when_publishing_a_cache_record;

public class and_replacement_is_refused : given.a_token_provider
{
    const string Original = "original cache fixture";
    bool _published;

    void Establish() => WriteFixture(Original);

    void Because()
    {
        using var storage = OpenStorage();
        _published = storage!.TryWrite("replacement fixture"u8.ToArray(), () =>
        {
            if (OperatingSystem.IsLinux()) File.SetUnixFileMode(_cachePath, FileMode | UnixFileMode.GroupRead);
        });
    }

    [Fact(Skip = CachePlatform.RequiresLinux, SkipType = typeof(CachePlatform), SkipUnless = nameof(CachePlatform.IsSupported))]
    void should_not_publish_the_replacement() => _published.ShouldBeFalse();

    [Fact(Skip = CachePlatform.RequiresLinux, SkipType = typeof(CachePlatform), SkipUnless = nameof(CachePlatform.IsSupported))]
    void should_leave_the_original_record_untouched() => File.ReadAllText(_cachePath).ShouldEqual(Original);

    [Fact(Skip = CachePlatform.RequiresLinux, SkipType = typeof(CachePlatform), SkipUnless = nameof(CachePlatform.IsSupported))]
    void should_remove_its_uncommitted_entry() => Directory.GetFileSystemEntries(_cacheDirectory).ShouldEqual(new[] { _cachePath });
}
