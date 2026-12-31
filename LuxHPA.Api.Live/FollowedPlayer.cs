// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;
using Microsoft.Extensions.Logging;

namespace LuxHPA.Api.Live;

/// <summary>
/// The player of the music server a <see cref="LiveConnection"/> follows, with its latest state. LuxDSP counts the
/// revisions of the players and of the followed player together, and only a state newer than those seen counts. The
/// owner hands over the messages of the connection, on the one thread it uses the player from
/// </summary>
public sealed class FollowedPlayer
{
    #region Fields

    /// <summary>
    /// The connection that follows the player
    /// </summary>
    private readonly LiveConnection _connection;

    /// <summary>
    /// Runs an action on the thread of the owner
    /// </summary>
    private readonly Action<Action> _post;

    /// <summary>
    /// The clock of <see cref="ReceivedAt"/>, in milliseconds
    /// </summary>
    private readonly Func<long> _clock;

    /// <summary>
    /// The log
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// The revision of the players seen last
    /// </summary>
    private ulong _seen;

    /// <summary>
    /// Counts the followings, and the times the state started over: a following asked before the last one is over, and
    /// its answer dropped
    /// </summary>
    private int _readings;

    /// <summary>
    /// The connection opened again since the player was last followed: LuxDSP follows a player for each connection, so
    /// the player is followed again also when it is the same, and its state stays until the answer
    /// </summary>
    private bool _again;

    #endregion

    #region Constructor

    /// <summary>
    /// Creates the player of a connection, none until <see cref="Follow"/>
    /// </summary>
    /// <param name="connection">The connection that follows the player</param>
    /// <param name="post">Runs an action on the thread of the owner</param>
    /// <param name="clock">The clock of <see cref="ReceivedAt"/>, in milliseconds</param>
    /// <param name="logger">The log</param>
    public FollowedPlayer(LiveConnection connection, Action<Action> post, Func<long> clock, ILogger logger)
    {
        this._connection = connection;
        this._post = post;
        this._clock = clock;
        this._logger = logger;
        connection.Interrupted += () => post(() => this._readings++);
    }

    #endregion

    #region Public methods

    /// <summary>
    /// Follows no player, as the owner opens everything again
    /// </summary>
    public void Clear()
    {
        this._readings++;
        this.Id = null;
        this.Current = null;
    }

    /// <summary>
    /// The owner reads the state of LuxDSP again: a server that restarted counts its revisions from 1 again, so any
    /// revision counts as new
    /// </summary>
    /// <param name="reopened">The connection opened again, and follows nobody</param>
    public void ReadAgain(bool reopened)
    {
        this._readings++;
        this._seen = 0;
        this._again |= reopened;
    }

    /// <summary>
    /// Whether a list of players is newer than the states seen; it then counts as seen
    /// </summary>
    /// <param name="players">The players with their revision</param>
    /// <returns>True when it is newer</returns>
    public bool See(PlayerListLive players)
    {
        if (players.Revision <= this._seen)
            return false;
        this._seen = players.Revision;
        return true;
    }

    /// <summary>
    /// Follows a player, unless the connection follows it already. The answer raises <see cref="Answered"/>; a following
    /// that fails is asked again until LuxDSP answers it, another one takes its place or the connection drops
    /// </summary>
    /// <param name="playerId">The player to follow; <see langword="null"/> for none</param>
    /// <param name="cancellationToken">Stops the calls</param>
    /// <returns>True when the call is on its way</returns>
    public bool Follow(string? playerId, CancellationToken cancellationToken)
    {
        int reading;

        if (playerId == this.Id && this.Current is not null && !this._again)
            return false;
        if (playerId != this.Id)
            this.Current = null;
        this.Id = playerId;
        reading = ++this._readings;
        _ = Task.Run(() => RepeatedReading.RunAsync(
            async () =>
            {
                PlayerLive live = await this._connection.FollowAsync(playerId, cancellationToken);
                long at = this._clock();
                this._post(() =>
                {
                    if (reading != this._readings)
                        return;
                    bool changed = this.Take(live, at);
                    this._again = false;
                    if (changed)
                        this.Answered?.Invoke();
                });
            },
            () => reading == Volatile.Read(ref this._readings),
            error => this._logger.LogWarning(error, "player {Player} not followed", playerId), cancellationToken), cancellationToken);
        return true;
    }

    /// <summary>
    /// Takes a state of the player newer than those seen, and raises <see cref="TrackFailed"/> when a track failed since
    /// the one before. The failures count from the first state of the player, and again from the first one after the
    /// connection opened again: the ones before are old by then
    /// </summary>
    /// <param name="live">The state with its revision</param>
    /// <param name="at">When it arrived, on the clock of the player</param>
    /// <returns>True when the state changed</returns>
    public bool Take(PlayerLive live, long at)
    {
        if ((live.Revision <= this._seen && this.Current is not null)
            || this.Id is null
            || (live.Snapshot is not null && live.Snapshot.Player.Id != this.Id))
            return false;
        PlayerSnapshot? known = this._again ? null : this.Current;
        this._seen = Math.Max(this._seen, live.Revision);
        this.Current = live.Snapshot;
        this.ReceivedAt = at;
        if (known is not null && live.Snapshot?.Failed is FailedTrack failed && failed.Id != known.Failed?.Id)
            this.TrackFailed?.Invoke(failed.Title);
        return true;
    }

    #endregion

    #region Properties

    /// <summary>
    /// The player followed; <see langword="null"/> for none
    /// </summary>
    public string? Id { get; private set; }

    /// <summary>
    /// The state of <see cref="Id"/>, once the music server told it
    /// </summary>
    public PlayerSnapshot? Current { get; private set; }

    /// <summary>
    /// When <see cref="Current"/> arrived, the time of its position
    /// </summary>
    public long ReceivedAt { get; private set; }

    #endregion

    #region Events

    /// <summary>
    /// The answer to <see cref="Follow"/> changed the state. On the thread of the owner
    /// </summary>
    public event Action? Answered;

    /// <summary>
    /// The player could not play a track, told with its title. On the thread of the owner
    /// </summary>
    public event Action<string>? TrackFailed;

    #endregion
}
