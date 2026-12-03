// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Chronicle.Mcp.Tools.Design.Conformance;

/// <summary>
/// The tail of an event sequence together with its mutation epoch.
/// </summary>
/// <param name="Position">The last position, or no position for an empty sequence.</param>
/// <param name="Epoch">The mutation epoch, which is odd while a revision or redaction is in flight, or no value when the server does not report one.</param>
internal sealed record SequenceTail(long? Position, ulong? Epoch);
