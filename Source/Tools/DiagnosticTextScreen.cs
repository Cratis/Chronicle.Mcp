// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace Cratis.Chronicle.Mcp.Tools;

/// <summary>
/// Withholds credential-like diagnostic text and tracks whether any field was withheld.
/// </summary>
internal sealed partial class DiagnosticTextScreen
{
    /// <summary>
    /// Normalized suffixes. Shorter suffixes also cover clientsecret, sharedaccesskey, and setcookie.
    /// Authorization assignments deliberately fail closed, even for harmless values such as denied.
    /// </summary>
    static readonly string[] _credentialKeySuffixes =
    [
        "password", "passwd", "pwd", "secret", "token", "apikey", "accesskey", "secretkey", "accountkey", "privatekey",
        "sharedaccesssignature", "credential", "credentials", "authorization", "cookie"
    ];

    static readonly string[] _signatureKeys = ["sig", "signature", "x-amz-signature", "x-goog-signature"];

    /// <summary>
    /// Gets whether any text screened by this instance was withheld.
    /// </summary>
    internal bool DiagnosticsRedacted { get; private set; }

    [GeneratedRegex("""(?<key>(?:[A-Za-z0-9_.-]+ +)?[A-Za-z0-9_.-]+)(?:\\?["'])?\s*[:=]""", RegexOptions.NonBacktracking)]
    private static partial Regex CandidateAssignment { get; }

    [GeneratedRegex(
        """\bbearer\s+[A-Za-z0-9._~+/=-]{16,}|://[^\s/?#@]*:[^\s/?#@]+@|-----BEGIN [A-Z0-9 ]*PRIVATE KEY(?: BLOCK)?-----""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]
    private static partial Regex StandaloneCredentialMarker { get; }

    [GeneratedRegex(
        """\b[a-z][a-z0-9+.-]*://[^\s<>"'`{}()]+""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]
    private static partial Regex Url { get; }

    /// <summary>
    /// Screens one complete diagnostic field before any clipping.
    /// </summary>
    /// <param name="text">The original diagnostic text.</param>
    /// <returns>The original text or a placeholder if a credential marker was found.</returns>
    [return: NotNullIfNotNull(nameof(text))]
    internal string? Apply(string? text)
    {
        if (text is null || !ContainsCredentialMarker(text)) return text;
        DiagnosticsRedacted = true;
        return "[withheld]";
    }

    static bool ContainsCredentialMarker(string text) =>
        StandaloneCredentialMarker.IsMatch(text) || HasSignedUrl(text) || CandidateAssignment.Matches(text).Any(HasCredentialKey);

    static bool HasSignedUrl(ReadOnlySpan<char> text)
    {
        foreach (var match in Url.EnumerateMatches(text))
        {
            if (HasSignatureParameter(text.Slice(match.Index, match.Length))) return true;
        }

        return false;
    }

    static bool HasSignatureParameter(ReadOnlySpan<char> url)
    {
        var query = QueryOf(url);
        foreach (var range in query.Split('&'))
        {
            var parameter = query[range];
            if (range.Start.Value > 0) parameter = SkipRenderedSeparator(parameter);
            if (IsSignatureParameter(parameter)) return true;
        }

        return false;
    }

    static ReadOnlySpan<char> QueryOf(ReadOnlySpan<char> url)
    {
        var fragment = url.IndexOf('#');
        if (fragment >= 0) url = url[..fragment];
        var start = url.IndexOf('?');
        return start < 0 ? [] : url[(start + 1)..];
    }

    static ReadOnlySpan<char> SkipRenderedSeparator(ReadOnlySpan<char> parameter) =>
        parameter.StartsWith("amp;", StringComparison.OrdinalIgnoreCase) ? parameter[4..] : parameter;

    static bool IsSignatureParameter(ReadOnlySpan<char> parameter)
    {
        var equals = parameter.IndexOf('=');
        return equals > 0 && IsSignatureKey(parameter[..equals]);
    }

    static bool IsSignatureKey(ReadOnlySpan<char> encoded)
    {
        Span<char> decoded = stackalloc char[16]; // Length of x-goog-signature.
        var length = 0;
        while (!encoded.IsEmpty)
        {
            if (length == decoded.Length || !TryReadAscii(ref encoded, out var character)) return false;
            decoded[length++] = char.ToLowerInvariant(character);
        }

        return MatchesSignatureKey(decoded[..length]);
    }

    static bool MatchesSignatureKey(ReadOnlySpan<char> key)
    {
        foreach (var signatureKey in _signatureKeys)
        {
            if (key.Equals(signatureKey, StringComparison.Ordinal)) return true;
        }

        return false;
    }

    static bool TryReadAscii(ref ReadOnlySpan<char> input, out char character)
    {
        character = input[0];
        input = input[1..];
        if (character != '%') return character <= 0x7f;
        if (input.Length < 2) return false;
        var high = HexValue(input[0]);
        var low = HexValue(input[1]);
        if (high is < 0 or > 7 || low < 0) return false;
        input = input[2..];
        character = (char)((high << 4) | low);
        return true;
    }

    static int HexValue(char digit) => digit switch
    {
        >= '0' and <= '9' => digit - '0',
        >= 'a' and <= 'f' => digit - 'a' + 10,
        >= 'A' and <= 'F' => digit - 'A' + 10,
        _ => -1
    };

    static bool HasCredentialKey(Match assignment)
    {
        var key = NormalizeKey(assignment.Groups["key"].Value);
        return _credentialKeySuffixes.Any(suffix => key.EndsWith(suffix, StringComparison.Ordinal));
    }

    static string NormalizeKey(string key) => new(key.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
}
