// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Json;
using System.Text.Json.Serialization;

namespace LuxHPA.Api;

/// <summary>
/// Log level of the server, from the most severe
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<ServerLogLevel>))]
public enum ServerLogLevel
{
    /// <summary>
    /// Errors only
    /// </summary>
    Error,

    /// <summary>
    /// Warnings and errors
    /// </summary>
    Warn,

    /// <summary>
    /// Information, warnings and errors
    /// </summary>
    Info,

    /// <summary>
    /// Every line: debugging details too
    /// </summary>
    Debug,
}

/// <summary>
/// A line of the server log
/// </summary>
/// <param name="Sequence">Increases by one per line, from 1; the cursor of the next read</param>
/// <param name="UnixMs">When it was written, in milliseconds since the Unix epoch</param>
/// <param name="Level">Its level</param>
/// <param name="Target">The part of the server that wrote it</param>
/// <param name="PlayerId">The player it concerns</param>
/// <param name="Message">The text</param>
public sealed record ServerLogLine(
    WireU64 Sequence,
    long UnixMs,
    ServerLogLevel Level,
    string Target,
    string? PlayerId,
    string Message);

/// <summary>
/// A page of server log lines and the sequence of the newest line kept
/// </summary>
/// <param name="Lines">The lines</param>
/// <param name="LatestSequence">The sequence of the newest line kept</param>
public sealed record ServerLogPage(IReadOnlyList<ServerLogLine> Lines, WireU64 LatestSequence);

/// <summary>
/// The level of the server log
/// </summary>
/// <param name="Level">The single level in force; <see langword="null"/> while <c>LUXDSP_LOG_LEVEL</c> sets the filter</param>
public sealed record LogLevelView(ServerLogLevel? Level);

/// <summary>
/// A change of the level of the server log
/// </summary>
/// <param name="Level">The level to set</param>
public sealed record LogLevelChange(ServerLogLevel Level);

/// <summary>
/// Log level of a player, from least to most verbose
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<PlayerLogLevel>))]
public enum PlayerLogLevel
{
    /// <summary>
    /// Errors only
    /// </summary>
    Error,

    /// <summary>
    /// Warnings and errors
    /// </summary>
    Warn,

    /// <summary>
    /// Information, warnings and errors
    /// </summary>
    Info,

    /// <summary>
    /// Every line: debug lines and the levels above
    /// </summary>
    Debug,
}

/// <summary>
/// A page of a player's log lines
/// </summary>
/// <param name="PlayerId">The player</param>
/// <param name="Lines">The lines after the requested sequence</param>
/// <param name="LatestSequence">The sequence of the newest line the server keeps of the player</param>
public sealed record PlayerLogPage(string PlayerId, IReadOnlyList<PlayerLogLine> Lines, WireU64 LatestSequence);

/// <summary>
/// A line of a player's log, as the server keeps it
/// </summary>
/// <param name="Sequence">The place of the line in the lines the server keeps of the player</param>
/// <param name="PlayerJiffies">The player's clock when it wrote the line</param>
/// <param name="UnixMs">The server's wall time of <paramref name="PlayerJiffies"/>, in milliseconds since the Unix epoch</param>
/// <param name="Level">The level of the line</param>
/// <param name="Component">The part of the player that wrote it</param>
/// <param name="Message">The text</param>
public sealed record PlayerLogLine(WireU64 Sequence, uint PlayerJiffies, ulong UnixMs, PlayerLogLevel Level, string Component, string Message);

/// <summary>
/// The log level saved for a player, which it runs at while connected
/// </summary>
/// <param name="PlayerId">The player</param>
/// <param name="Level">The saved level</param>
public sealed record PlayerLogLevelView(string PlayerId, PlayerLogLevel Level);

/// <summary>
/// A change of a player's log level
/// </summary>
/// <param name="Level">The level to set</param>
public sealed record PlayerLogLevelChange(PlayerLogLevel Level);
