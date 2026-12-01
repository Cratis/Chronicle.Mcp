// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Mcp.Tools.Design.Conformance;

namespace Cratis.Chronicle.Mcp.Connection;

/// <summary>
/// The message size limits and keep-alive policy of a Chronicle connection.
/// </summary>
/// <param name="MaxReceiveBytes">The largest message the connection accepts, or <see langword="null"/> for the client default.</param>
/// <param name="MaxSendBytes">The largest message the connection sends, or <see langword="null"/> for the client default.</param>
/// <param name="SkipKeepAlive">Whether the keep-alive watchdog that detects a dead node and fails over is disabled.</param>
internal sealed record ChronicleConnectionLimits(int? MaxReceiveBytes, int? MaxSendBytes, bool SkipKeepAlive)
{
    /// <summary>
    /// Gets the limits for a connection. The audit connection bounds what it receives but, like the main one, keeps the keep-alive watchdog so it fails over.
    /// </summary>
    /// <param name="audit">Whether the connection serves the conformance audit.</param>
    /// <returns>The limits for the connection.</returns>
    internal static ChronicleConnectionLimits For(bool audit) => new(audit ? ConformanceConnection.MaxReceiveBytes : null, null, SkipKeepAlive: false);
}
