// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace Cratis.Chronicle.Mcp.Connection.for_DestinationTokenProvider.when_using_a_disk_cache;

public class and_an_existing_entry_is_not_private : given.a_token_provider
{
    string[] _outcomes;
    bool[] _unchanged;

    async Task Because()
    {
        var cancellation = TestContext.Current.CancellationToken;
        _outcomes = new string[6];
        _unchanged = new bool[6];
        for (var variant = 0; variant < _outcomes.Length; variant++)
        {
            var home = Path.Combine(_directory, variant.ToString());
            var path = Path.Combine(home, "entries", "cache.json");
            var sentinel = Path.Combine(home, "sentinel.json");
            var leaf = Path.GetDirectoryName(path)!;
            Directory.CreateDirectory(leaf);
            if (OperatingSystem.IsLinux())
            {
                File.SetUnixFileMode(home, DirectoryMode);
                File.SetUnixFileMode(leaf, DirectoryMode);
            }

            const string original = "unchanged fixture";
            await File.WriteAllTextAsync(sentinel, original, cancellation);
            if (OperatingSystem.IsLinux()) File.SetUnixFileMode(sentinel, FileMode);
            Arrange(variant, path, leaf, sentinel, original);
            using var provider = new DestinationTokenProvider(_inner, Destination, () => PrivateTokenStorage.TryOpen(path, home, _directory));
            var get = await provider.GetAccessToken();
            using var refresher = new DestinationTokenProvider(_inner, Destination, () => PrivateTokenStorage.TryOpen(path, home, _directory));
            var refresh = await refresher.Refresh();
            _outcomes[variant] = $"{get}/{refresh}";
            var sentinelContents = await File.ReadAllTextAsync(sentinel, cancellation);
            var entryUnchanged = variant == 4 ? Directory.Exists(path) : await File.ReadAllTextAsync(path, cancellation) == original;
            _unchanged[variant] = sentinelContents == original && entryUnchanged;
        }
    }

    [Fact(Skip = CachePlatform.RequiresLinux, SkipType = typeof(CachePlatform), SkipUnless = nameof(CachePlatform.IsSupported))]
    void should_use_the_inner_provider_for_get_and_refresh() => _outcomes.ShouldEqual(Enumerable.Repeat($"{FreshToken}/{RefreshedToken}", 6));

    [Fact(Skip = CachePlatform.RequiresLinux, SkipType = typeof(CachePlatform), SkipUnless = nameof(CachePlatform.IsSupported))]
    void should_leave_existing_entries_and_sentinels_alone() => _unchanged.All(unchanged => unchanged).ShouldBeTrue();

    static void Arrange(int variant, string path, string leaf, string sentinel, string original)
    {
        switch (variant)
        {
            case 0:
                File.WriteAllText(path, original);
                if (OperatingSystem.IsLinux()) File.SetUnixFileMode(path, FileMode | UnixFileMode.GroupRead);
                break;
            case 1:
                File.WriteAllText(path, original);
                if (OperatingSystem.IsLinux())
                {
                    File.SetUnixFileMode(path, FileMode);
                    File.SetUnixFileMode(leaf, DirectoryMode | UnixFileMode.GroupRead);
                }

                break;
            case 2:
                File.CreateSymbolicLink(path, sentinel);
                break;
            case 3:
                Link(sentinel, path);
                break;
            case 4:
                Directory.CreateDirectory(path);
                break;
            default:
                var originalDirectory = leaf + "-original";
                Directory.Move(leaf, originalDirectory);
                File.WriteAllText(Path.Combine(originalDirectory, Path.GetFileName(path)), original);
                Directory.CreateSymbolicLink(leaf, originalDirectory);
                break;
        }
    }

    static void Link(string source, string destination)
    {
        using var command = Process.Start(new ProcessStartInfo("ln") { ArgumentList = { source, destination }, UseShellExecute = false });
        command!.WaitForExit();
        command.ExitCode.ShouldEqual(0);
    }
}
