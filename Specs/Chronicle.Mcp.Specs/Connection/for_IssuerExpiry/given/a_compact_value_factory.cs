// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text;

namespace Cratis.Chronicle.Mcp.Connection.for_IssuerExpiry.given;

public class a_compact_value_factory : Specification
{
    protected static string Encode(string json) => Convert.ToBase64String(Encoding.UTF8.GetBytes(json)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    protected static string Compact(string payloadJson) => $"{Encode("{\"alg\":\"none\"}")}.{Encode(payloadJson)}.fixture";
}
