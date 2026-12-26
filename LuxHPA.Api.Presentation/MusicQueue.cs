// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Localization;

namespace LuxHPA.Api.Presentation;

/// <summary>
/// What is said of the queue of a player and of clearing it
/// </summary>
public static class MusicQueue
{
    #region Public methods

    /// <summary>
    /// The items clearing removes: all but the current one, which goes on playing
    /// </summary>
    /// <param name="queue">The queue</param>
    /// <returns>How many they are; all of them without a current item</returns>
    public static int Others(this QueueSummary queue) =>
        queue.CurrentIndex is int current && current >= 0 && current < queue.Count ? queue.Count - 1 : queue.Count;

    /// <summary>
    /// What clearing the queue does, as its confirmation says it
    /// </summary>
    /// <param name="queue">The queue</param>
    /// <param name="player">The name of the player</param>
    /// <param name="texts">The texts of the application</param>
    /// <returns>The text</returns>
    public static string ClearText(this QueueSummary queue, string player, IStringLocalizer texts)
    {
        int others = queue.Others();

        return texts[others == 1 ? "player.clearQueueText.one" : "player.clearQueueText.other", others, player];
    }

    /// <summary>
    /// The length of the queue: «12 tracks · 48 min left», or the tracks alone when the music server does not tell the time
    /// </summary>
    /// <param name="queue">The queue</param>
    /// <param name="formats">The labels of numbers</param>
    /// <param name="texts">The texts of the application</param>
    /// <returns>The label</returns>
    public static string Label(this QueueSummary queue, Formats formats, IStringLocalizer texts)
    {
        string tracks = formats.TracksLabel(queue.Count);

        if (queue.RemainingSeconds is not double seconds)
            return tracks;
        return texts["player.queueSummary", tracks, seconds >= 3600
            ? texts["player.hoursMinutes", (int)(seconds / 3600), (int)(seconds % 3600 / 60)]
            : texts["player.minutes", (int)Math.Round(seconds / 60)]];
    }

    #endregion
}
