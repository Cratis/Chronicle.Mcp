// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Chronicle.Connections;
using NSubstitute;

namespace Cratis.Chronicle.Mcp.Connection.for_DestinationTokenProvider.given;

public class a_token_provider : Specs.given.a_configuration_directory
{
    protected const UnixFileMode DirectoryMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    protected const UnixFileMode FileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
    protected const string Destination = "server.example:35000";
    protected ITokenProvider _inner;
    protected DestinationTokenProvider _provider;
    protected string _cachePath;
    protected string _cacheDirectory;
    protected string? _result;

    void Establish()
    {
        _inner = Substitute.For<ITokenProvider>();
        _inner.GetAccessToken().Returns("fresh-token");
        _inner.Refresh().Returns("refreshed-token");
        if (OperatingSystem.IsLinux())
        {
            File.SetUnixFileMode(_directory, DirectoryMode);
            _cacheDirectory = Directory.CreateDirectory(Path.Combine(_directory, "entries"), DirectoryMode).FullName;
            File.SetUnixFileMode(_cacheDirectory, DirectoryMode);
        }

        _cachePath = Path.Combine(_directory, "entries", "cache.json");
        _provider = new DestinationTokenProvider(_inner, Destination, OpenStorage);
    }

    protected void Cache(string? destination, DateTimeOffset? expiry = null) =>
        WriteFixture(JsonSerializer.Serialize(new
        {
            AccessToken = "cached-token",
            Expiry = expiry ?? DateTimeOffset.UtcNow.AddHours(1),
            Destination = destination
        }));

    protected void WriteFixture(string contents)
    {
        File.WriteAllText(_cachePath, contents);
        if (OperatingSystem.IsLinux()) File.SetUnixFileMode(_cachePath, FileMode);
    }

    internal PrivateTokenStorage? OpenStorage() => PrivateTokenStorage.TryOpen(_cachePath, _directory, _directory);

    protected string? ReadDestination()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(_cachePath));
        return document.RootElement.GetProperty("Destination").GetString();
    }

    void Destroy() => _provider.Dispose();
}
