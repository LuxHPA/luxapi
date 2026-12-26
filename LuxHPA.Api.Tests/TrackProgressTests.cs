// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Live;

namespace LuxHPA.Api.Tests;

/// <summary>
/// The position in the track between two states of a player
/// </summary>
public sealed class TrackProgressTests
{
    #region Public methods

    /// <summary>
    /// The position moves on while the track plays, and a state with it there is the same playback; a seek and a pause
    /// are a change
    /// </summary>
    [Theory]
    [InlineData(PlayState.Playing, 60, PlayState.Playing, 70.5, true)]
    [InlineData(PlayState.Playing, 60, PlayState.Playing, 60, false)]
    [InlineData(PlayState.Playing, 60, PlayState.Paused, 70, false)]
    [InlineData(PlayState.Paused, 60, PlayState.Paused, 60, true)]
    public void TellsTheProgressFromAChange(PlayState before, double from, PlayState after, double to, bool movedOn)
    {
        PlayerSnapshot previous = Snapshot(before, from);

        Assert.Equal(movedOn, TrackProgress.MovedOn(previous, 10, Snapshot(after, to)));
        Assert.Equal(before == PlayState.Playing ? from + 10 : from, TrackProgress.Position(previous, 10));
    }

    #endregion

    #region Private methods

    /// <summary>
    /// A player on a track, with lists of its own as each message brings them
    /// </summary>
    /// <param name="state">What the player does</param>
    /// <param name="position">The position in the track</param>
    /// <returns>The state of the player</returns>
    private static PlayerSnapshot Snapshot(PlayState state, double position) => new PlayerSnapshot(
        new ControlPlayer("zone", "Zone", state, [TransportCommand.Next], false, RepeatMode.Off, RadioState.Off, new PlayerVolume(VolumeKind.Absolute, 1, [0, 1], false)),
        new NowPlaying("Title", "Artist", "Album", 300, position, null, null, null, null, null, null, false),
        new QueueSummary(1, 0, 300 - position, "1"));

    #endregion
}
