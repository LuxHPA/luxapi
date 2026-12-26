// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxHPA.Api.Presentation;

/// <summary>
/// A live value next to a step
/// </summary>
/// <param name="Text">The value</param>
/// <param name="Danger">Clipping or underruns</param>
/// <param name="Pulse">A chain that runs</param>
public sealed record SignalPathChip(string Text, bool Danger = false, bool Pulse = false);

/// <summary>
/// A parameter or a measurement of a step, shown in its details
/// </summary>
/// <param name="Label">What it is</param>
/// <param name="Value">Its value</param>
public sealed record SignalPathFact(string Label, string Value);

/// <summary>
/// The route of the path, as «FLAC 96 kHz 24-bit → PCM 96 kHz 24-bit»
/// </summary>
/// <param name="From">The format at the source</param>
/// <param name="To">The format at the player</param>
public sealed record SignalRoute(string From, string To);

/// <summary>
/// A row of the path: a step, or the heading of the chain of SoX
/// </summary>
/// <param name="Key">What keeps the details of the row open across updates</param>
/// <param name="Title">The name of the step</param>
/// <param name="Fact">The one-line fact of the step; empty for a heading</param>
/// <param name="Chips">The live values</param>
/// <param name="Details">The parameters and measurements shown on demand</param>
/// <param name="Code">The SoX command shown on demand; empty for none</param>
/// <param name="Problem">A live value is a problem</param>
/// <param name="Steps">The steps of the chain under a heading; empty for a step</param>
/// <param name="Second">A second line under the fact; null for none</param>
public sealed record SignalPathRow(
    string Key,
    string Title,
    string Fact,
    IReadOnlyList<SignalPathChip> Chips,
    IReadOnlyList<SignalPathFact> Details,
    string Code,
    bool Problem,
    IReadOnlyList<SignalPathRow> Steps,
    string? Second = null)
{
    #region Constants

    /// <summary>
    /// The key of the heading of the chain of SoX
    /// </summary>
    public const string CHAIN_KEY = "chain";

    #endregion

    #region Properties

    /// <summary>
    /// The row is the heading of the chain of SoX
    /// </summary>
    public bool IsChainHeading => this.Key == CHAIN_KEY;

    #endregion
}

/// <summary>
/// The steps of the current track of a player, the chain of SoX under one heading, and the problems of the whole path
/// </summary>
/// <param name="Clipping">A step clips</param>
/// <param name="Underruns">The underruns of the player</param>
/// <param name="Route">The formats at the source and at the player; null without a source or a transport</param>
/// <param name="Items">The rows of the path</param>
public sealed record SignalPathView(bool Clipping, ulong Underruns, SignalRoute? Route, IReadOnlyList<SignalPathRow> Items);
