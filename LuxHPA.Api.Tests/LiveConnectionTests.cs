// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Connections.Client;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using LuxHPA.Api.Client;
using LuxHPA.Api.Json;
using LuxHPA.Api.Live;
using System.Collections.Concurrent;
using System.Threading.Channels;

namespace LuxHPA.Api.Tests;

/// <summary>
/// The live connection and the player it follows, against a hub on the loopback interface that drops, restarts or
/// refuses the session
/// </summary>
public sealed class LiveConnectionTests : IAsyncLifetime
{
    #region Constants

    /// <summary>
    /// The player the tests follow
    /// </summary>
    private const string PLAYER = "zone";

    #endregion

    #region Static fields

    /// <summary>
    /// The longest wait for an event, over the first delays of the retries
    /// </summary>
    private static readonly TimeSpan s_patience = TimeSpan.FromSeconds(20);

    #endregion

    #region Fields

    /// <summary>
    /// The server running now
    /// </summary>
    private WebApplication _app = null!;

    /// <summary>
    /// What the hub of the server running now answers and saw
    /// </summary>
    private HubState _hub = null!;

    /// <summary>
    /// The connection under test
    /// </summary>
    private Connection _connection = null!;

    /// <summary>
    /// The events of the connection, in order
    /// </summary>
    private readonly Channel<string> _events = Channel.CreateUnbounded<string>();

    /// <summary>
    /// Stops the connection
    /// </summary>
    private readonly CancellationTokenSource _stop = new CancellationTokenSource();

    #endregion

    #region Public methods

    /// <summary>
    /// Starts the server and creates the connection to it, still closed
    /// </summary>
    public async Task InitializeAsync()
    {
        await this.StartServerAsync("http://127.0.0.1:0", 1);
        this._connection = new Connection(new Uri(this._app.Urls.Single()));
        this._connection.Opened += () => this._events.Writer.TryWrite("opened");
        this._connection.Interrupted += () => this._events.Writer.TryWrite("interrupted");
        this._connection.Refused += () => this._events.Writer.TryWrite("refused");
    }

    /// <summary>
    /// Stops the connection and the server
    /// </summary>
    public async Task DisposeAsync()
    {
        await this._stop.CancelAsync();
        await this._connection.StopAsync();
        await this._app.DisposeAsync();
        this._stop.Dispose();
    }

    /// <summary>
    /// A connection the server drops opens again with another id, and the same player is followed on it; its state
    /// stays until the answer
    /// </summary>
    [Fact]
    public async Task FollowsThePlayerOnTheConnectionOpenedAgain()
    {
        FollowedPlayer player = this.Player(out ChannelReader<ulong> answers);
        await this._connection.StartAsync(this._stop.Token);
        Assert.Equal("opened", await this.NextAsync(this._events.Reader));
        Assert.True(player.Follow(PLAYER, this._stop.Token));
        await this.NextAsync(answers);
        Assert.False(player.Follow(PLAYER, this._stop.Token));
        string first = Assert.Single(this._hub.Followers).ConnectionId;

        this._hub.Connections[first].Abort();
        Assert.Equal("interrupted", await this.NextAsync(this._events.Reader));
        Assert.Equal("opened", await this.NextAsync(this._events.Reader));
        player.ReadAgain(reopened: true);
        Assert.True(player.Follow(PLAYER, this._stop.Token));
        Assert.NotNull(player.Current);
        await this.NextAsync(answers);

        Assert.Equal(2, this._hub.Followers.Count);
        Assert.NotEqual(first, this._hub.Followers.Last().ConnectionId);
        Assert.All(this._hub.Followers, follower => Assert.Equal(PLAYER, follower.PlayerId));
        Assert.False(player.Follow(PLAYER, this._stop.Token));
    }

    /// <summary>
    /// A server that restarted counts its revisions from 1 again, and the states of the players it sends count
    /// </summary>
    [Fact]
    public async Task TakesTheRevisionsOfAServerThatRestarted()
    {
        await this.RestartServerAsync(1000);
        FollowedPlayer player = this.Player(out ChannelReader<ulong> answers);
        Channel<PlayerLive> sent = Channel.CreateUnbounded<PlayerLive>();
        this._connection.PlayerChanged += live => sent.Writer.TryWrite(live);
        await this._connection.StartAsync(this._stop.Token);
        Assert.Equal("opened", await this.NextAsync(this._events.Reader));
        Assert.True(player.See(await this._connection.PlayersAsync(this._stop.Token)));
        player.Follow(PLAYER, this._stop.Token);
        Assert.Equal(1001ul, await this.NextAsync(answers));

        await this.RestartServerAsync(1);
        Assert.Equal("interrupted", await this.NextAsync(this._events.Reader));
        Assert.Equal("opened", await this.NextAsync(this._events.Reader));
        player.ReadAgain(reopened: true);
        Assert.True(player.See(await this._connection.PlayersAsync(this._stop.Token)));
        Assert.True(player.Follow(PLAYER, this._stop.Token));
        Assert.Equal(2ul, await this.NextAsync(answers));

        await this._app.Services.GetRequiredService<IHubContext<TestHub>>().Clients.All.SendAsync("Player", Snapshot(PLAYER), 3ul);
        PlayerLive live = await this.NextAsync(sent.Reader);
        Assert.True(player.Take(live, 7));
        Assert.Equal((3ul, 7L), (live.Revision, player.ReceivedAt));
        Assert.False(player.Take(live, 8));
        Assert.False(player.Take(new PlayerLive(Snapshot("other"), 4), 8));
    }

    /// <summary>
    /// The answer to a following asked before the state started over is dropped
    /// </summary>
    [Fact]
    public async Task DropsTheAnswerOfTheReadingBefore()
    {
        Channel<Action> posted = Channel.CreateUnbounded<Action>();
        FollowedPlayer player = new FollowedPlayer(this._connection, action => posted.Writer.TryWrite(action), () => 0, NullLogger.Instance);
        await this._connection.StartAsync(this._stop.Token);
        player.Follow(PLAYER, this._stop.Token);
        Action answer = await this.NextAsync(posted.Reader);

        player.ReadAgain(reopened: false);
        answer();

        Assert.Null(player.Current);
    }

    /// <summary>
    /// A following LuxDSP fails is asked again on the same connection until LuxDSP answers it
    /// </summary>
    [Fact]
    public async Task AsksAgainAFollowingThatFailed()
    {
        FollowedPlayer player = this.Player(out ChannelReader<ulong> answers);
        this._hub.Failures = 2;
        await this._connection.StartAsync(this._stop.Token);

        player.Follow(PLAYER, this._stop.Token);
        await this.NextAsync(answers);

        Assert.Equal(PLAYER, player.Current?.Player.Id);
        Assert.Equal(3, this._hub.Followers.Count);
        Assert.Single(this._hub.Connections);
    }

    /// <summary>
    /// Another player takes the place of one whose following failed, which is asked no more
    /// </summary>
    [Fact]
    public async Task FollowsAnotherPlayerInPlaceOfAFailedOne()
    {
        Channel<Action> posted = Channel.CreateUnbounded<Action>();
        FollowedPlayer player = new FollowedPlayer(this._connection, action => posted.Writer.TryWrite(action), () => 0, NullLogger.Instance);
        this._hub.Failures = 2;
        await this._connection.StartAsync(this._stop.Token);
        player.Follow(PLAYER, this._stop.Token);
        await UntilAsync(() => this._hub.Followers.Count == 2);

        player.Follow("other", this._stop.Token);
        (await this.NextAsync(posted.Reader))();
        // Past the wait after which the first player would be asked again
        await Task.Delay(LiveRetry.Delay(1) * 1.5);

        Assert.Equal("other", player.Current?.Player.Id);
        Assert.Equal([PLAYER, PLAYER, "other"], this._hub.Followers.Select(follower => follower.PlayerId));
    }

    /// <summary>
    /// A track that fails is told once, by its title; what failed before the player was followed, or while the
    /// connection was down, is not told
    /// </summary>
    [Fact]
    public async Task TellsTheTracksThatFailWhileItFollows()
    {
        FollowedPlayer player = this.Player(out ChannelReader<ulong> answers);
        List<string> failed = new List<string>();
        player.TrackFailed += failed.Add;
        this._hub.Failed = new FailedTrack(4, "Before");
        await this._connection.StartAsync(this._stop.Token);
        player.Follow(PLAYER, this._stop.Token);
        ulong seen = await this.NextAsync(answers);

        player.Take(new PlayerLive(Snapshot(PLAYER, this._hub.Failed), seen + 1), 0);
        Assert.Empty(failed);
        player.Take(new PlayerLive(Snapshot(PLAYER, new FailedTrack(5, "A")), seen + 2), 0);
        player.Take(new PlayerLive(Snapshot(PLAYER, new FailedTrack(5, "A")), seen + 3), 0);
        player.Take(new PlayerLive(Snapshot(PLAYER, new FailedTrack(6, "A")), seen + 4), 0);
        Assert.Equal(["A", "A"], failed);

        player.ReadAgain(reopened: true);
        this._hub.Failed = new FailedTrack(7, "Down");
        player.Follow(PLAYER, this._stop.Token);
        seen = await this.NextAsync(answers);
        Assert.Equal(["A", "A"], failed);
        player.Take(new PlayerLive(Snapshot(PLAYER, new FailedTrack(8, "B")), seen + 1), 0);
        Assert.Equal(["A", "A", "B"], failed);
    }

    /// <summary>
    /// The messages of the control plane give the state of its control alone while they are not read whole
    /// </summary>
    [Fact]
    public async Task ReadsTheStateOfTheControlAlone()
    {
        Channel<string> read = Channel.CreateUnbounded<string>();
        ControlSnapshot sent = new ControlSnapshot([], [], new RuntimeSettings(
            7, new SourceSettings.Plex("http://music:32400", null, []), 0,
            new EngineSettings { MultiThreaded = false, Backend = new EngineBackend.Cpu() }),
            0, ControlState.Unreachable);
        this._connection.ControlStateSeen += (header, revision) => read.Writer.TryWrite(string.Join(
            ' ', header.Control, header.Settings.Revision, (header.Settings.Source as SourceSettings.Plex)?.Address, revision));
        this._connection.Changed += (snapshot, revision) => read.Writer.TryWrite($"whole {snapshot.Control} {revision}");
        this._connection.ReadWholeControl(false);
        await this._connection.StartAsync(this._stop.Token);
        IHubContext<TestHub> hub = this._app.Services.GetRequiredService<IHubContext<TestHub>>();

        await hub.Clients.All.SendAsync("Changed", sent, 1ul);
        Assert.Equal("Unreachable 7 http://music:32400 1", await this.NextAsync(read.Reader));
        this._connection.ReadWholeControl(true);
        await hub.Clients.All.SendAsync("Changed", sent, 2ul);
        Assert.Equal("whole Unreachable 2", await this.NextAsync(read.Reader));
    }

    /// <summary>
    /// A refused session stops the connection
    /// </summary>
    [Fact]
    public async Task StopsWhenTheSessionIsRefused()
    {
        this._hub.Refuses = true;

        await this._connection.StartAsync(this._stop.Token).WaitAsync(s_patience);

        Assert.Equal("refused", await this.NextAsync(this._events.Reader));
        Assert.Equal(1, this._hub.Requests);
    }

    #endregion

    #region Private methods

    /// <summary>
    /// The player of the connection; the test waits for each answer before it uses the player again
    /// </summary>
    /// <param name="answers">The revision of the hub at each answer to a following</param>
    /// <returns>The player</returns>
    private FollowedPlayer Player(out ChannelReader<ulong> answers)
    {
        Channel<ulong> answered = Channel.CreateUnbounded<ulong>();
        FollowedPlayer player = new FollowedPlayer(this._connection, action => action(), () => 0, NullLogger.Instance);
        player.Answered += () => answered.Writer.TryWrite(this._hub.Revision);
        answers = answered.Reader;
        return player;
    }

    /// <summary>
    /// Starts a server in place of the one running, on its address
    /// </summary>
    /// <param name="revision">The first revision of the server</param>
    private async Task RestartServerAsync(ulong revision)
    {
        string address = this._app.Urls.Single();

        await this._app.DisposeAsync();
        await this.StartServerAsync(address, revision);
    }

    /// <summary>
    /// Starts a server with the live hub
    /// </summary>
    /// <param name="address">Where it listens</param>
    /// <param name="revision">Its first revision</param>
    private async Task StartServerAsync(string address, ulong revision)
    {
        HubState hub = new HubState { Revision = revision - 1 };
        WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls(address);
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton(hub);
        builder.Services.AddSignalR().AddJsonProtocol(json => json.PayloadSerializerOptions = ApiJsonContext.Relaxed.Options);
        WebApplication app = builder.Build();
        app.Use((context, next) =>
        {
            hub.Requests++;
            if (!hub.Refuses)
                return next(context);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        });
        app.MapHub<TestHub>("/hubs/live");
        await app.StartAsync();
        this._hub = hub;
        this._app = app;
    }

    /// <summary>
    /// The next item, within <see cref="s_patience"/>
    /// </summary>
    /// <typeparam name="T">The type of the items</typeparam>
    /// <param name="items">The items</param>
    /// <returns>The item</returns>
    private Task<T> NextAsync<T>(ChannelReader<T> items) => items.ReadAsync(this._stop.Token).AsTask().WaitAsync(s_patience);

    /// <summary>
    /// Waits for a condition, within <see cref="s_patience"/>
    /// </summary>
    /// <param name="condition">The condition</param>
    private static async Task UntilAsync(Func<bool> condition)
    {
        using CancellationTokenSource late = new CancellationTokenSource(s_patience);

        while (!condition())
            await Task.Delay(TimeSpan.FromMilliseconds(10), late.Token);
    }

    /// <summary>
    /// A player that plays nothing
    /// </summary>
    /// <param name="playerId">The id of the player</param>
    /// <param name="failed">The last track that failed</param>
    /// <returns>Its state</returns>
    private static PlayerSnapshot Snapshot(string playerId, FailedTrack? failed = null) => new PlayerSnapshot(
        new ControlPlayer(playerId, "Zone", PlayState.Stopped, [], false, RepeatMode.Off, RadioState.Off, new PlayerVolume(VolumeKind.Fixed, null, null, false)),
        null,
        new QueueSummary(0, null, null, "1"),
        Failed: failed);

    #endregion

    #region Nested classes

    /// <summary>
    /// The connection of a client without a session
    /// </summary>
    /// <param name="address">The address of the server</param>
    private sealed class Connection(Uri address) : LiveConnection(LiveJsonContext.Messages, NullLogger.Instance)
    {
        /// <inheritdoc />
        protected override Uri? Address => address;

        /// <inheritdoc />
        protected override ValueTask<Action<HttpConnectionOptions>> AccessAsync() => ValueTask.FromResult<Action<HttpConnectionOptions>>(_ => { });
    }

    /// <summary>
    /// What the hub of a server answers and saw
    /// </summary>
    private sealed class HubState
    {
        /// <summary>
        /// The last revision
        /// </summary>
        public ulong Revision { get; set; }

        /// <summary>
        /// The server refuses the session of every request
        /// </summary>
        public bool Refuses { get; set; }

        /// <summary>
        /// The next calls of <c>Follow</c> that fail
        /// </summary>
        public int Failures { get; set; }

        /// <summary>
        /// The last track that failed on the player
        /// </summary>
        public FailedTrack? Failed { get; set; }

        /// <summary>
        /// The requests received
        /// </summary>
        public int Requests { get; set; }

        /// <summary>
        /// The open connections by id
        /// </summary>
        public ConcurrentDictionary<string, HubCallerContext> Connections { get; } = new ConcurrentDictionary<string, HubCallerContext>();

        /// <summary>
        /// The calls of <c>Follow</c>, in order
        /// </summary>
        public ConcurrentQueue<(string ConnectionId, string? PlayerId)> Followers { get; } = new ConcurrentQueue<(string ConnectionId, string? PlayerId)>();
    }

    /// <summary>
    /// The part of the live hub about the players
    /// </summary>
    /// <param name="state">What the hub answers and saw</param>
    private sealed class TestHub(HubState state) : Hub
    {
        /// <inheritdoc />
        public override Task OnConnectedAsync()
        {
            state.Connections[this.Context.ConnectionId] = this.Context;
            return Task.CompletedTask;
        }

        /// <summary>
        /// Follows a player
        /// </summary>
        /// <param name="playerId">The player</param>
        /// <returns>Its state with the next revision</returns>
        public PlayerLive Follow(string? playerId)
        {
            state.Followers.Enqueue((this.Context.ConnectionId, playerId));
            if (state.Failures-- > 0)
                throw new HubException("The music server does not answer");
            return new PlayerLive(playerId is null ? null : Snapshot(playerId, state.Failed), ++state.Revision);
        }

        /// <summary>
        /// The players
        /// </summary>
        /// <returns>No players, with the next revision</returns>
        public PlayerListLive Players() => new PlayerListLive([], ++state.Revision);
    }

    #endregion
}
