// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Runtime.InteropServices;

namespace LuxHPA.Api.Live;

/// <summary>
/// The position in the track between two states of a player: LuxDSP tells it with each state, and it moves on by the
/// time since then while the track plays
/// </summary>
public static class TrackProgress
{
    #region Constants

    /// <summary>
    /// How far, in seconds, the position of the track can be from the one the previous state moves on to, for the new
    /// state to be the same playback going on
    /// </summary>
    private const double TOLERANCE_SECONDS = 1.0;

    #endregion

    #region Public methods

    /// <summary>
    /// The position in the current track, <paramref name="elapsed"/> seconds after its state arrived
    /// </summary>
    /// <param name="snapshot">The state of the player</param>
    /// <param name="elapsed">The seconds since the state arrived</param>
    /// <returns>The position in seconds; 0 without a track</returns>
    public static double Position(PlayerSnapshot snapshot, double elapsed)
    {
        if (snapshot.NowPlaying is null)
            return 0;
        return (snapshot.NowPlaying.Position ?? 0) + (snapshot.Player.State == PlayState.Playing ? elapsed : 0);
    }

    /// <summary>
    /// Whether <paramref name="next"/> is <paramref name="previous"/> with the playback moved on by
    /// <paramref name="elapsed"/>: the same player, track and queue, the position where the previous one leads within
    /// <see cref="TOLERANCE_SECONDS"/>, and the remaining time of the queue whatever it is
    /// </summary>
    /// <param name="previous">The state the playback moved on from</param>
    /// <param name="elapsed">The seconds between the arrivals of the two states</param>
    /// <param name="next">The state taken now</param>
    /// <returns>True when only the playback moved on</returns>
    public static bool MovedOn(PlayerSnapshot previous, double elapsed, PlayerSnapshot next)
    {
        ControlPlayer before = previous.Player;
        ControlPlayer after = next.Player;
        NowPlaying? track = previous.NowPlaying;
        NowPlaying? nextTrack = next.NowPlaying;

        if (before.Id != after.Id || before.Name != after.Name || before.State != after.State || before.Shuffle != after.Shuffle
            || before.Repeat != after.Repeat || before.Radio != after.Radio || !SameItems(before.Commands, after.Commands)
            || before.Volume.Kind != after.Volume.Kind || before.Volume.Value != after.Volume.Value || before.Volume.Muted != after.Volume.Muted
            || !SameItems(before.Volume.Scale, after.Volume.Scale))
            return false;
        if (previous.Queue.Count != next.Queue.Count || previous.Queue.CurrentIndex != next.Queue.CurrentIndex
            || previous.Queue.Version != next.Queue.Version)
            return false;
        if (track is null || nextTrack is null)
            return track is null && nextTrack is null;
        if (track.Line1 != nextTrack.Line1 || track.Line2 != nextTrack.Line2 || track.Line3 != nextTrack.Line3
            || track.Duration != nextTrack.Duration || track.ImageKey != nextTrack.ImageKey || track.Favorite != nextTrack.Favorite
            || track.Ref != nextTrack.Ref || track.AlbumRef != nextTrack.AlbumRef || track.ArtistRef != nextTrack.ArtistRef
            || track.StartsRadio != nextTrack.StartsRadio)
            return false;
        if (track.Position is null || nextTrack.Position is null)
            return track.Position is null && nextTrack.Position is null;
        return Math.Abs(nextTrack.Position.Value - Position(previous, elapsed)) <= TOLERANCE_SECONDS;
    }

    #endregion

    #region Private methods

    /// <summary>
    /// Whether two lists hold the same items in the same order
    /// </summary>
    /// <typeparam name="T">The type of the items</typeparam>
    /// <param name="first">The first list</param>
    /// <param name="second">The second list</param>
    /// <returns>True when they hold the same items, or are both null</returns>
    private static bool SameItems<T>(List<T>? first, List<T>? second)
    {
        if (first is null || second is null)
            return first is null && second is null;
        return CollectionsMarshal.AsSpan(first).SequenceEqual(CollectionsMarshal.AsSpan(second), null);
    }

    #endregion
}
