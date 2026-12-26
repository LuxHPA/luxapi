// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxHPA.Api.Presentation;

/// <summary>
/// The order of the repeat modes under one button
/// </summary>
public static class RepeatOrder
{
    #region Public methods

    /// <summary>
    /// The mode a press leads to: the queue, the track, then off again
    /// </summary>
    /// <param name="mode">The mode of the player</param>
    /// <returns>The mode to ask for</returns>
    public static RepeatMode Next(this RepeatMode mode) => mode switch
    {
        RepeatMode.Off => RepeatMode.All,
        RepeatMode.All => RepeatMode.One,
        _ => RepeatMode.Off,
    };

    #endregion
}
