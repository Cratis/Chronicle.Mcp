// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Chronicle.Mcp.Specs.Tools.for_DiagnosticTextScreen;

internal static class SignedDiagnosticFixture
{
    internal const string Host = "https://sample.invalid/object";
    internal const string Neighbor = "Sample neighbor retained";
    internal const string MessagePrefix = "Fixture message prefix";
    internal const string StackPrefix = "Fixture stack prefix";

    internal static string Value => string.Concat("not", "-usable");

    internal static string Url(string queryPrefix, string name, string suffix, string? value = null) =>
        string.Concat(Host, queryPrefix, name, suffix, "=", value ?? Value);

    internal static string LongMessage() => string.Concat(MessagePrefix, new string('m', 2048), " (", Url("?", "s", "ig"), ").");

    internal static string LongStack() => string.Concat(StackPrefix, new string('s', 8192), "\n    at [", Url("?mode=fixture&amp;", "x-goog-", "signature"), "]");
}
