// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;
using LuxHPA.Api.Json;
using System.Net;

namespace LuxHPA.Api.Tests;

/// <summary>
/// The requests of an action on more than one item: their order is the order of the queue and of the playlists
/// </summary>
public sealed class MusicClientTests
{
    #region Public methods

    /// <summary>
    /// The items reach the queue in the order given, whatever the action
    /// </summary>
    /// <param name="action">The action</param>
    /// <param name="expected">The requests, each an item with its action</param>
    [Theory]
    [InlineData(ItemAction.PlayNow, "a:play_now b:add_to_queue c:add_to_queue")]
    [InlineData(ItemAction.PlayNext, "c:play_next b:play_next a:play_next")]
    [InlineData(ItemAction.AddToQueue, "a:add_to_queue b:add_to_queue c:add_to_queue")]
    public async Task QueuesInTheOrderGiven(ItemAction action, string expected)
    {
        Server server = new Server();

        await server.PlayAsync("kitchen", ["a", "b", "c"], action, CancellationToken.None);

        Assert.Equal(expected, string.Join(' ', server.Bodies.Select(body =>
        {
            ItemPlay play = System.Text.Json.JsonSerializer.Deserialize(body, ApiJsonContext.Tolerant.ItemPlay)!;
            return $"{play.Ref}:{SnakeCaseEnumConverter<ItemAction>.Name(play.Action)}";
        })));
    }

    /// <summary>
    /// The tracks of a playlist are removed from the last one, and those added keep their order
    /// </summary>
    [Fact]
    public async Task EditsAPlaylistWithoutMovingWhatIsLeft()
    {
        Server server = new Server();

        await server.RemoveFromPlaylistAsync("list", [2, 9, 4], CancellationToken.None);
        await server.AddToPlaylistAsync("list", ["a", "b"], CancellationToken.None);

        PlaylistEdit[] expected =
        [
            new PlaylistEdit.RemoveTrack(9), new PlaylistEdit.RemoveTrack(4), new PlaylistEdit.RemoveTrack(2), new PlaylistEdit.AddTracks("a"), new PlaylistEdit.AddTracks("b"),
        ];
        Assert.Equal(expected, server.Bodies.Select(body => System.Text.Json.JsonSerializer.Deserialize(body, ApiJsonContext.Tolerant.PlaylistEdit)!));
    }

    /// <summary>
    /// A request refused stops those after it, and the failure reaches who asked
    /// </summary>
    [Fact]
    public async Task StopsAtTheFirstFailure()
    {
        Server server = new Server(2);

        await Assert.ThrowsAsync<ApiException>(() => server.PlayAsync("kitchen", ["a", "b", "c"], ItemAction.AddToQueue, CancellationToken.None));

        Assert.Equal(2, server.Bodies.Count);
    }

    #endregion

    #region Nested classes

    /// <summary>
    /// A LuxDSP that keeps what it is asked
    /// </summary>
    private sealed class Server : MusicClient
    {
        /// <summary>
        /// Creates the server
        /// </summary>
        /// <param name="refused">The request it refuses, the first being 1; none for zero</param>
        public Server(int refused = 0)
            : this(new List<string>(), refused)
        {
        }

        /// <summary>
        /// Creates the server on the list of what it is asked
        /// </summary>
        /// <param name="bodies">The list</param>
        /// <param name="refused">The request it refuses</param>
        private Server(List<string> bodies, int refused)
            : base(new HttpClient(new Answers(request =>
            {
                bodies.Add(request.Content!.ReadAsStringAsync().Result);
                return bodies.Count == refused
                    ? new HttpResponseMessage(HttpStatusCode.NotFound)
                    : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("""{"outcome":"none"}""") };
            })) { BaseAddress = new Uri("http://luxdsp/") }, ApiJsonContext.Tolerant.Options)
        {
            this.Bodies = bodies;
        }

        /// <summary>
        /// The bodies of the requests, in their order
        /// </summary>
        public List<string> Bodies { get; }
    }

    #endregion
}
