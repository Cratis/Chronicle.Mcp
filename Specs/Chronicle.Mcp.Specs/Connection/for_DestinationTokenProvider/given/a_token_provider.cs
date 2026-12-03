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
    protected static readonly DateTimeOffset IssuerExpiryTime = DateTimeOffset.UtcNow.AddHours(2);
    protected static readonly string FreshToken = SignedCredential("fresh", IssuerExpiryTime);
    protected static readonly string CachedToken = SignedCredential("cached", IssuerExpiryTime);
    protected static readonly string RefreshedToken = SignedCredential("refreshed", IssuerExpiryTime);
    protected ITokenProvider _inner;
    protected DestinationTokenProvider _provider;
    protected string _cachePath;
    protected string _cacheDirectory;
    protected string? _result;
    protected DateTimeOffset _now;

    void Establish()
    {
        _inner = Substitute.For<ITokenProvider>();
        _inner.GetAccessToken().Returns(FreshToken);
        _inner.Refresh().Returns(RefreshedToken);
        if (OperatingSystem.IsLinux())
        {
            File.SetUnixFileMode(_directory, DirectoryMode);
            _cacheDirectory = Directory.CreateDirectory(Path.Combine(_directory, "entries"), DirectoryMode).FullName;
            File.SetUnixFileMode(_cacheDirectory, DirectoryMode);
        }

        _cachePath = Path.Combine(_directory, "entries", "cache.json");
        _now = DateTimeOffset.UtcNow;
        var clock = Substitute.For<TimeProvider>();
        clock.GetUtcNow().Returns(_ => _now);
        _provider = new DestinationTokenProvider(_inner, Destination, OpenStorage, clock);
    }

    protected static string SignedCredential(string subject, DateTimeOffset expiry)
    {
        static string Encode(string json) => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(json)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return $"{Encode("{\"alg\":\"none\"}")}.{Encode($"{{\"sub\":\"{subject}\",\"exp\":{expiry.ToUnixTimeSeconds()}}}")}.fixture";
    }

    protected void Cache(string? destination, DateTimeOffset? expiry = null, string? accessToken = null) =>
        WriteFixture(JsonSerializer.Serialize(new
        {
            AccessToken = accessToken ?? CachedToken,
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
