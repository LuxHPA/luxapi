// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;
using LuxHPA.Api.Json;
using LuxHPA.Api.Presentation;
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

    /// <summary>
    /// Each shelf of Home reads its own list, the playlists and the albums alike
    /// </summary>
    /// <param name="section">The shelf</param>
    /// <param name="path">The list it reads</param>
    /// <param name="item">What it shows</param>
    [Theory]
    [InlineData(LibrarySection.RecentlyPlayed, "/api/library/recently-played", "album Blue")]
    [InlineData(LibrarySection.RecentlyAdded, "/api/library/new-music", "album Blue")]
    [InlineData(LibrarySection.FavoriteAlbums, "/api/player/kitchen/favorite-albums", "album Blue")]
    [InlineData(LibrarySection.Playlists, "/api/library/playlists", "playlist Jazz")]
    public async Task ReadsTheShelvesOfHome(LibrarySection section, string path, string item)
    {
        Server server = new Server(answer: """{"offset":0,"total":1,"items":[{"title":"Blue","name":"Jazz"}]}""");

        List<string> items = await server.HomeShelfAsync(section, "kitchen", album => $"album {album.Title}", playlist => $"playlist {playlist.Name}", CancellationToken.None);

        Assert.Equal([item], items);
        Assert.Equal($"{path}?offset=0&count={LibraryLayout.SHELF_SIZE}", server.Addresses.Single());
    }

    /// <summary>
    /// Each reading of the music asks its own address, with the references and the texts escaped
    /// </summary>
    [Fact]
    public async Task AsksTheAddressOfWhatItReads()
    {
        Server server = new Server(answer: "{}");
        CancellationToken none = CancellationToken.None;

        await server.LibraryAsync(LibraryKinds.Artists, 0, 50, none);
        await server.LibraryAsync(LibraryKinds.Albums, 50, 25, none, LibrarySort.MostPlayed, "a&b");
        await server.ArtistAsync("a/1", 0, 50, none);
        await server.AlbumAsync("a/1", 0, 50, none);
        await server.GenreAsync("a/1", 0, 50, none);
        await server.PlaylistAsync("a/1", 0, 50, none);
        await server.ArtistAlbumsAsync("a/1", 0, 50, none);
        await server.SimilarAlbumsAsync("a/1", 0, 50, none);
        await server.SearchAsync("k:1", LibraryKinds.Tracks, "a&b", 0, 50, none);
        await server.ServicesAsync("k:1", 0, 50, none);
        await server.QueueAsync("k:1", 0, 50, none);

        Assert.Equal(
            [
                "/api/library/artists?offset=0&count=50",
                "/api/library/albums?offset=50&count=25&sort=most_played&filter=a%26b",
                "/api/library/artists/a%2F1?offset=0&count=50",
                "/api/library/albums/a%2F1?offset=0&count=50",
                "/api/library/genres/a%2F1?offset=0&count=50",
                "/api/library/playlists/a%2F1?offset=0&count=50",
                "/api/library/albums/a%2F1/artist-albums?offset=0&count=50",
                "/api/library/albums/a%2F1/similar?offset=0&count=50",
                "/api/player/k%3A1/search/tracks?text=a%26b&offset=0&count=50",
                "/api/player/k%3A1/services?offset=0&count=50",
                "/api/player/k%3A1/queue?offset=0&count=50",
            ],
            server.Addresses);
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
        /// <param name="answer">The answer to the others</param>
        public Server(int refused = 0, string answer = """{"outcome":"none"}""")
            : this([], [], refused, answer)
        {
        }

        /// <summary>
        /// Creates the server on the lists of what it is asked
        /// </summary>
        /// <param name="addresses">The addresses</param>
        /// <param name="bodies">The bodies</param>
        /// <param name="refused">The request it refuses</param>
        /// <param name="answer">The answer to the others</param>
        private Server(List<string> addresses, List<string> bodies, int refused, string answer)
            : base(new HttpClient(new Answers(request =>
            {
                addresses.Add(request.RequestUri!.PathAndQuery);
                if (request.Content is not null)
                    bodies.Add(request.Content.ReadAsStringAsync().Result);
                return addresses.Count == refused
                    ? new HttpResponseMessage(HttpStatusCode.NotFound)
                    : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(answer) };
            })) { BaseAddress = new Uri("http://luxdsp/") }, ApiJsonContext.Tolerant.Options)
        {
            this.Addresses = addresses;
            this.Bodies = bodies;
        }

        /// <summary>
        /// The addresses of the requests, in their order
        /// </summary>
        public List<string> Addresses { get; }

        /// <summary>
        /// The bodies of the requests, in their order
        /// </summary>
        public List<string> Bodies { get; }
    }

    #endregion
}
