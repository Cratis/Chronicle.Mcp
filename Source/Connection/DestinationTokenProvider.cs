// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Chronicle.Connections;

namespace Cratis.Chronicle.Mcp.Connection;

/// <summary>
/// Caches tokens only for their recorded destination, never reading CLI-owned token files.
/// </summary>
public sealed class DestinationTokenProvider : ITokenProvider, IDisposable
{
    static readonly TimeSpan _expiryMargin = TimeSpan.FromSeconds(60);
    static readonly TimeSpan _maximumRetention = TimeSpan.FromMinutes(55);
    readonly SemaphoreSlim _lock = new(1, 1);
    readonly ITokenProvider _innerProvider;
    readonly string _destination;
    readonly Func<PrivateTokenStorage?> _openStorage;
    readonly TimeProvider _timeProvider;
    bool _storageUnavailable;
    string? _retainedToken;
    DateTimeOffset _retainedUntil;

    /// <summary>Initializes a destination-bound provider with optional private storage.</summary>
    /// <param name="innerProvider">The provider authenticating against the configured destination.</param>
    /// <param name="cachePath">The MCP-owned cache file path.</param>
    /// <param name="destination">The normalized destination.</param>
    public DestinationTokenProvider(ITokenProvider innerProvider, string cachePath, string destination)
        : this(innerProvider, destination, () => OpenPrivateStorage(cachePath), TimeProvider.System)
    {
    }

    /// <summary>Initializes a provider with a scoped storage capability.</summary>
    /// <param name="innerProvider">The provider authenticating against the configured destination.</param>
    /// <param name="destination">The normalized destination.</param>
    /// <param name="openStorage">Opens private storage or reports that it is unavailable.</param>
    /// <param name="timeProvider">The clock used to judge expiry; the system clock when omitted.</param>
    internal DestinationTokenProvider(ITokenProvider innerProvider, string destination, Func<PrivateTokenStorage?> openStorage, TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
        _innerProvider = innerProvider;
        _destination = destination;
        _openStorage = openStorage;
    }

    /// <inheritdoc/>
    public Task<string?> GetAccessToken(CancellationToken cancellationToken = default) => GetToken(refresh: false, cancellationToken);

    /// <inheritdoc/>
    public Task<string?> Refresh(CancellationToken cancellationToken = default) => GetToken(refresh: true, cancellationToken);

    /// <inheritdoc/>
    public void Dispose()
    {
        _lock.Dispose();
        if (_innerProvider is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }

    static PrivateTokenStorage? OpenPrivateStorage(string cachePath) => LinuxFileHandles.IsSupported
        ? PrivateTokenStorage.TryOpen(cachePath, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile))
        : null;

    static bool IsStorageFailure(Exception exception) => exception is IOException or UnauthorizedAccessException or DllNotFoundException or EntryPointNotFoundException;

    async Task<string?> GetToken(bool refresh, CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            using var storage = UseStorage(_openStorage);
            if (storage is null) _storageUnavailable = true;
            if (storage is not null && ResolveCachedToken(storage, refresh) is { } cached) return cached;

            var token = refresh
                ? await _innerProvider.Refresh(cancellationToken)
                : await _innerProvider.GetAccessToken(cancellationToken);
            if (storage is not null && token is not null)
            {
                WriteCache(storage, token);
            }

            return token;
        }
        finally
        {
            _lock.Release();
        }
    }

    string? ResolveCachedToken(PrivateTokenStorage storage, bool refresh) => UseStorage(() =>
    {
        if (refresh) return storage.TryInvalidate() ? null : DisableStorage<string>();
        if (!storage.TryRead(out var bytes)) return DisableStorage<string>();
        if (bytes is null) return null;
        try
        {
            var cache = JsonSerializer.Deserialize<TokenCache>(bytes);
            var now = _timeProvider.GetUtcNow();
            var threshold = now + _expiryMargin;
            return cache is not null && cache.Destination == _destination && cache.Expiry > threshold && IssuerExpiry.Of(cache.AccessToken) > threshold ? cache.AccessToken : null;
        }
        catch (JsonException)
        {
            return null;
        }
    });

    T? UseStorage<T>(Func<T?> operation)
        where T : class
    {
        if (_storageUnavailable) return null;
        try
        {
            return operation();
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
            return DisableStorage<T>();
        }
    }

    void WriteCache(PrivateTokenStorage storage, string token)
    {
        if (_storageUnavailable) return;
        try
        {
            var issuerExpiry = IssuerExpiry.Of(token);
            var now = _timeProvider.GetUtcNow();
            if (issuerExpiry is null || issuerExpiry.Value <= now + _expiryMargin) return;
            var retainedUntil = RetentionDeadline(token, issuerExpiry.Value, now);
            var record = new TokenCache(token, retainedUntil, _destination);
            _storageUnavailable = !storage.TryWrite(JsonSerializer.SerializeToUtf8Bytes(record));
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
            _storageUnavailable = true;
        }
    }

    DateTimeOffset RetentionDeadline(string token, DateTimeOffset issuerExpiry, DateTimeOffset now)
    {
        if (token != _retainedToken)
        {
            _retainedToken = token;
            _retainedUntil = issuerExpiry < now + _maximumRetention ? issuerExpiry : now + _maximumRetention;
        }

        return _retainedUntil;
    }

    T? DisableStorage<T>()
        where T : class
    {
        _storageUnavailable = true;
        return null;
    }

    sealed record TokenCache(string AccessToken, DateTimeOffset Expiry, string? Destination);
}
