// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.AspNetCore.Http.Connections.Client;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using LuxHPA.Api.Client;
using System.Text.Json;

namespace LuxHPA.Api.Live;

/// <summary>
/// The connection to the live hub of a LuxDSP; a client says how it reaches the hub with its session. Each start opens
/// its own connection, which reconnects by itself; when the server closes it in another way, a new one starts with the
/// same delays. The events of a connection count only while it is the current one, so that the close of a stopped
/// connection reaches nobody. A message is read only when its event has a handler as the connection starts. The events
/// come on the threads of the connection
/// </summary>
public abstract class LiveConnection
{
    #region Fields

    /// <summary>
    /// The JSON of the API as the client reads it
    /// </summary>
    private readonly JsonSerializerOptions _json;

    /// <summary>
    /// The log
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// Keeps the reading of the control plane and the current connection in step
    /// </summary>
    private readonly Lock _gate = new Lock();

    /// <summary>
    /// The current connection, the only one whose events count
    /// </summary>
    private HubConnection? _connection;

    /// <summary>
    /// The messages of the control plane are read whole; otherwise for the state of the control alone
    /// </summary>
    private bool _wholeControl = true;

    /// <summary>
    /// The token of the last start, which <see cref="Wake"/> starts again with
    /// </summary>
    private CancellationToken _running;

    #endregion

    #region Constructor

    /// <summary>
    /// Creates the connection, still closed
    /// </summary>
    /// <param name="json">The options of the JSON context of the API; <see cref="LiveJsonContext.Messages"/> for a client of
    /// <see cref="ControlStateSeen"/></param>
    /// <param name="logger">The log</param>
    protected LiveConnection(JsonSerializerOptions json, ILogger logger)
    {
        this._json = json;
        this._logger = logger;
    }

    #endregion

    #region Public methods

    /// <summary>
    /// Opens a connection in place of the one so far, and retries until it opens
    /// </summary>
    /// <param name="cancellationToken">Stops the retries and the reconnections</param>
    /// <returns>A task that completes once the connection opened, was refused or was replaced</returns>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        HubConnection started;
        HubConnection? previous;

        this._running = cancellationToken;
        started = this.CreateConnection(await this.AccessAsync(), cancellationToken);
        lock (this._gate)
        {
            this.ListenToControl(started);
            previous = this._connection;
            this._connection = started;
        }
        if (previous is not null)
            await previous.DisposeAsync();

        if (await this.OpenAsync(started, cancellationToken) && this._connection == started)
        {
            this._logger.LogInformation("live connection to LuxDSP open");
            this.Opened?.Invoke();
        }
    }

    /// <summary>
    /// Closes the connection
    /// </summary>
    /// <returns>A task that completes once it is closed</returns>
    public async Task StopAsync()
    {
        HubConnection? stopped = this._connection;
        this._connection = null;
        if (stopped is not null)
            await stopped.DisposeAsync();
    }

    /// <summary>
    /// LuxDSP may be reachable again, or the client back from a suspension: a connection that waits to open starts again
    /// now, without the rest of its delay; an open one raises <see cref="Opened"/>, as the state may have changed
    /// meanwhile
    /// </summary>
    public void Wake()
    {
        HubConnectionState? state = this._connection?.State;

        if (state == HubConnectionState.Connected)
        {
            this.Opened?.Invoke();
        }
        else if (state == HubConnectionState.Disconnected && !this._running.IsCancellationRequested)
        {
            _ = this.StartAsync(this._running);
        }
    }

    /// <summary>
    /// Reads the messages of the control plane whole, raising <see cref="Changed"/>, or for the state of the control
    /// alone, raising <see cref="ControlStateSeen"/>
    /// </summary>
    /// <param name="whole">Whether the messages are read whole</param>
    public void ReadWholeControl(bool whole)
    {
        if (whole == this._wholeControl)
            return;
        this._wholeControl = whole;
        lock (this._gate)
        {
            if (this._connection is not null)
                this.ListenToControl(this._connection);
        }
    }

    /// <summary>
    /// The control plane with its revision
    /// </summary>
    /// <param name="cancellationToken">Stops the call</param>
    /// <returns>The control plane</returns>
    public Task<LiveSnapshot> SnapshotAsync(CancellationToken cancellationToken)
    {
        return this.Current.InvokeAsync<LiveSnapshot>("Snapshot", cancellationToken);
    }

    /// <summary>
    /// Follows a player of the music server, or none, and returns its state. LuxDSP follows it for the connection open
    /// now: one opened again follows nobody until the next call
    /// </summary>
    /// <param name="playerId">The player to follow; <see langword="null"/> for none</param>
    /// <param name="cancellationToken">Stops the call</param>
    /// <returns>The state of the player with the revision of the players</returns>
    public Task<PlayerLive> FollowAsync(string? playerId, CancellationToken cancellationToken)
    {
        return this.Current.InvokeAsync<PlayerLive>("Follow", playerId, cancellationToken);
    }

    /// <summary>
    /// The players of the music server
    /// </summary>
    /// <param name="cancellationToken">Stops the call</param>
    /// <returns>The players with their revision</returns>
    public Task<PlayerListLive> PlayersAsync(CancellationToken cancellationToken)
    {
        return this.Current.InvokeAsync<PlayerListLive>("Players", cancellationToken);
    }

    #endregion

    #region Protected methods

    /// <summary>
    /// How a new connection carries the session of the client, and what the client asks of its transport
    /// </summary>
    /// <returns>What sets the options of the connection</returns>
    protected abstract ValueTask<Action<HttpConnectionOptions>> AccessAsync();

    #endregion

    #region Private methods

    /// <summary>
    /// Has <paramref name="connection"/> read the messages of the control plane as <see cref="ReadWholeControl"/> says,
    /// and for the state of the control alone when nobody takes them whole
    /// </summary>
    /// <param name="connection">The connection</param>
    private void ListenToControl(HubConnection connection)
    {
        if (this._wholeControl && this.Changed is not null)
            this.Listen<ControlSnapshot>(connection, "Changed", (snapshot, revision) => this.Changed?.Invoke(snapshot, revision));
        else if (this.ControlStateSeen is not null)
            this.Listen<ControlHeader>(connection, "Changed", (header, revision) => this.ControlStateSeen?.Invoke(header, revision));
    }

    /// <summary>
    /// Has <paramref name="connection"/> read a message, in place of its reading so far, while it is the current one
    /// </summary>
    /// <typeparam name="T">What the message carries with its revision</typeparam>
    /// <param name="connection">The connection</param>
    /// <param name="message">The name of the message</param>
    /// <param name="take">Takes the message with its revision</param>
    private void Listen<T>(HubConnection connection, string message, Action<T, ulong> take)
    {
        connection.Remove(message);
        connection.On<T, ulong>(message, (value, revision) =>
        {
            if (this._connection == connection)
                take(value, revision);
        });
    }

    /// <summary>
    /// Creates a connection whose events count while it is the current one: a close that is not a refusal starts a new
    /// connection until <paramref name="cancellationToken"/> stops
    /// </summary>
    /// <param name="access">Sets the options of the connection</param>
    /// <param name="cancellationToken">Stops the new connections after a close</param>
    /// <returns>The connection, still closed</returns>
    private HubConnection CreateConnection(Action<HttpConnectionOptions> access, CancellationToken cancellationToken)
    {
        Uri hub = new Uri(this.Address ?? throw new InvalidOperationException("No LuxDSP address is set"), "hubs/live");
        HubConnection created = new HubConnectionBuilder()
            .WithUrl(hub, access)
            .AddJsonProtocol(json => json.PayloadSerializerOptions = this._json)
            .WithAutomaticReconnect(new LiveRetryPolicy())
            .Build();

        if (this.PlayerChanged is not null)
            this.Listen<PlayerSnapshot?>(created, "Player", (snapshot, revision) => this.PlayerChanged?.Invoke(new PlayerLive(snapshot, revision)));
        if (this.PlayersChanged is not null)
            this.Listen<List<PlayerEntry>>(created, "Players", (players, revision) => this.PlayersChanged?.Invoke(new PlayerListLive(players, revision)));
        created.Reconnecting += error =>
        {
            if (this._connection == created)
            {
                this._logger.LogInformation("live connection to LuxDSP interrupted, reconnecting: {Error}", error?.Message ?? "closed");
                this.Interrupted?.Invoke();
            }
            return Task.CompletedTask;
        };
        created.Reconnected += _ =>
        {
            if (this._connection == created)
            {
                this._logger.LogInformation("live connection to LuxDSP open again");
                this.Opened?.Invoke();
            }
            return Task.CompletedTask;
        };
        created.Closed += error =>
        {
            if (this._connection != created)
                return Task.CompletedTask;
            if (LiveRetry.IsRefusal(error))
            {
                this._logger.LogWarning("live connection to LuxDSP refused: {Error}", error!.Message);
                this.Refused?.Invoke();
            }
            else if (!cancellationToken.IsCancellationRequested)
            {
                this._logger.LogInformation("live connection to LuxDSP closed, opening it again: {Error}", error?.Message ?? "closed");
                this.Interrupted?.Invoke();
                _ = this.StartAsync(cancellationToken);
            }
            return Task.CompletedTask;
        };
        return created;
    }

    /// <summary>
    /// Opens <paramref name="connection"/>, retrying with the delays of <see cref="LiveRetry"/> while it is the
    /// current one; a refusal raises <see cref="Refused"/>
    /// </summary>
    /// <param name="connection">The connection</param>
    /// <param name="cancellationToken">Stops the retries</param>
    /// <returns>True once the connection opened; false when it was refused or replaced</returns>
    private async Task<bool> OpenAsync(HubConnection connection, CancellationToken cancellationToken)
    {
        for (long attempts = 0; ; attempts++)
        {
            if (this._connection != connection)
                return false;
            try
            {
                await connection.StartAsync(cancellationToken);
                return true;
            }
            catch (Exception error)
            {
                if (LiveRetry.IsRefusal(error))
                {
                    this._logger.LogWarning("live connection to LuxDSP refused: {Error}", error.Message);
                    if (this._connection == connection)
                        this.Refused?.Invoke();
                    return false;
                }
                if (cancellationToken.IsCancellationRequested)
                    throw;
                // The retries go on while LuxDSP is unreachable: the first failure says why
                if (attempts == 0)
                    this._logger.LogInformation("live connection to LuxDSP not open, retrying: {Error}", error.Message);
                await Task.Delay(LiveRetry.Delay(attempts), cancellationToken);
            }
        }
    }

    #endregion

    #region Properties

    /// <summary>
    /// The address of LuxDSP; <see langword="null"/> while the client has none
    /// </summary>
    protected abstract Uri? Address { get; }

    /// <summary>
    /// The current connection, for the calls of the hub
    /// </summary>
    private HubConnection Current => this._connection ?? throw new InvalidOperationException("The live connection is not started");

    #endregion

    #region Events

    /// <summary>
    /// The connection opened, or opened again: the state is to be read again
    /// </summary>
    public event Action? Opened;

    /// <summary>
    /// The connection dropped and is being opened again
    /// </summary>
    public event Action? Interrupted;

    /// <summary>
    /// LuxDSP refused the session: the connection stopped and does not retry
    /// </summary>
    public event Action? Refused;

    /// <summary>
    /// The control plane changed, with its revision
    /// </summary>
    public event Action<ControlSnapshot, ulong>? Changed;

    /// <summary>
    /// The control plane changed, with the state of its control and its revision, while the messages are read for that
    /// state alone. A new revision of the settings may name another music server in the same state
    /// </summary>
    public event Action<ControlHeader, ulong>? ControlStateSeen;

    /// <summary>
    /// The players of the music server changed, with the revision of the players
    /// </summary>
    public event Action<PlayerListLive>? PlayersChanged;

    /// <summary>
    /// The followed player changed, with the revision of the players
    /// </summary>
    public event Action<PlayerLive>? PlayerChanged;

    #endregion
}
