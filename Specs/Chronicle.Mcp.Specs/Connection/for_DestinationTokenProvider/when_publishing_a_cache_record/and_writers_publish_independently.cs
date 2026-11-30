// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Chronicle.Mcp.Connection.for_DestinationTokenProvider.when_publishing_a_cache_record;

public class and_writers_publish_independently : given.a_token_provider
{
    bool _observedOnlyCompleteRecords;

    async Task Because()
    {
        var oldRecord = "original fixture"u8.ToArray();
        var leftRecord = "first fixture"u8.ToArray();
        var rightRecord = "second fixture"u8.ToArray();
        using var reader = OpenStorage()!;
        using var left = OpenStorage();
        using var right = OpenStorage();
        reader.TryWrite(oldRecord).ShouldBeTrue();
        var cancellation = TestContext.Current.CancellationToken;
        var publish = Task.WhenAll(
            Task.Run(() => left!.TryWrite(leftRecord), cancellation),
            Task.Run(() => right!.TryWrite(rightRecord), cancellation));
        _observedOnlyCompleteRecords = Enumerable.Range(0, 24).All(_ => reader.TryRead(out var bytes) &&
            bytes is not null && (bytes.SequenceEqual(oldRecord) || bytes.SequenceEqual(leftRecord) || bytes.SequenceEqual(rightRecord)));
        (await publish).All(success => success).ShouldBeTrue();
    }

    [Fact(Skip = CachePlatform.RequiresLinux, SkipType = typeof(CachePlatform), SkipUnless = nameof(CachePlatform.IsSupported))]
    void should_only_read_complete_records() => _observedOnlyCompleteRecords.ShouldBeTrue();
}
