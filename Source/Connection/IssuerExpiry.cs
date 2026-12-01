// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Buffers.Text;
using System.Text.Json;

namespace Cratis.Chronicle.Mcp.Connection;

/// <summary>
/// Reads the expiry an issuer stamped on a signed credential. The signature is not verified because the value is
/// only ever used to shorten how long a credential is retained, never to extend it.
/// </summary>
static class IssuerExpiry
{
    const int SegmentCount = 3;

    /// <summary>Gets the issuer expiry of a signed credential.</summary>
    /// <param name="credential">The credential in compact serialization.</param>
    /// <returns>The expiry, or <see langword="null"/> when the credential is not a signed credential with an integer expiry claim.</returns>
    internal static DateTimeOffset? Of(string? credential)
    {
        if (string.IsNullOrEmpty(credential)) return null;
        var segments = credential.Split('.');
        if (segments.Length != SegmentCount) return null;
        try
        {
            var payload = Base64Url.DecodeFromChars(segments[1]);
            using var document = JsonDocument.Parse(payload);
            if (document.RootElement.ValueKind != JsonValueKind.Object ||
                !document.RootElement.TryGetProperty("exp", out var claim) ||
                claim.ValueKind != JsonValueKind.Number ||
                !claim.TryGetInt64(out var seconds))
            {
                return null;
            }

            return DateTimeOffset.FromUnixTimeSeconds(seconds);
        }
        catch (Exception exception) when (exception is FormatException or JsonException or ArgumentOutOfRangeException)
        {
            return null;
        }
    }
}
