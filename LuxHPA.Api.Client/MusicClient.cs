// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Json;
using System.Text.Json;

namespace LuxHPA.Api.Client;

/// <summary>
/// The music of a LuxDSP: the players of the music server, their queues and commands, the library and the playlists
/// </summary>
public abstract class MusicClient : ApiClient
{
    #region Constants

    /// <summary>
    /// The saved playlists read at a time, as many as LuxDSP gives at once
    /// </summary>
    private const int PLAYLISTS_SIZE = 200;

    #endregion

    #region Constructor

    /// <summary>
    /// Creates the client
    /// </summary>
    /// <param name="http">The client of the address of LuxDSP, with its cookies</param>
    /// <param name="json">The options of the JSON context of the API</param>
    protected MusicClient(HttpClient http, JsonSerializerOptions json)
        : base(http, json)
    {
    }

    #endregion

    #region Public methods

    /// <summary>
    /// The control of the music server and what it offers
    /// </summary>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The control of the music server</returns>
    public Task<ControlInfo> InfoAsync(CancellationToken cancellationToken)
    {
        return this.GetAsync("api/player", this.Info<ControlInfo>(), cancellationToken);
    }

    /// <summary>
    /// A page of the queue of a player of the music server
    /// </summary>
    /// <param name="playerId">The player of the music server</param>
    /// <param name="offset">The first item of the page</param>
    /// <param name="count">The items of the page</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The page</returns>
    public Task<QueuePage> QueueAsync(string playerId, int offset, int count, CancellationToken cancellationToken)
    {
        return this.PageAsync<QueuePage>($"api/player/{Uri.EscapeDataString(playerId)}/queue?", offset, count, cancellationToken);
    }

    /// <summary>
    /// Sends a command to a player of the music server
    /// </summary>
    /// <param name="playerId">The player of the music server</param>
    /// <param name="command">The command</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>A task that fails when the command was not carried out</returns>
    public Task CommandAsync(string playerId, PlayerCommand command, CancellationToken cancellationToken)
    {
        return this.SendAsync(HttpMethod.Post, $"api/player/{Uri.EscapeDataString(playerId)}/command", this.Json(command), cancellationToken);
    }

    /// <summary>
    /// Plays an item on a player of the music server
    /// </summary>
    /// <param name="playerId">The player of the music server</param>
    /// <param name="play">The item and how it plays</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>What the music server did</returns>
    public Task<ItemPlayResult> PlayAsync(string playerId, ItemPlay play, CancellationToken cancellationToken)
    {
        return this.SendAsync<ItemPlayResult>(HttpMethod.Post, $"api/player/{Uri.EscapeDataString(playerId)}/play", this.Json(play), cancellationToken);
    }

    /// <summary>
    /// Creates an empty saved playlist
    /// </summary>
    /// <param name="name">The name, which no other playlist has</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The new playlist</returns>
    public Task<Playlist> CreatePlaylistAsync(string name, CancellationToken cancellationToken)
    {
        return this.SendAsync<Playlist>(HttpMethod.Post, "api/playlists", this.Json(new NewPlaylist(name)), cancellationToken);
    }

    /// <summary>
    /// Changes a saved playlist
    /// </summary>
    /// <param name="playlistRef">The reference of the playlist</param>
    /// <param name="edit">The change</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>A task that fails when the playlist did not change</returns>
    public Task EditPlaylistAsync(string playlistRef, PlaylistEdit edit, CancellationToken cancellationToken)
    {
        return this.SendAsync(HttpMethod.Post, $"api/playlists/{Uri.EscapeDataString(playlistRef)}/edit", this.Json(edit), cancellationToken);
    }

    /// <summary>
    /// A page of a list of the library
    /// </summary>
    /// <typeparam name="T">The items of the list</typeparam>
    /// <param name="kind">The list, one of <see cref="LibraryKinds"/></param>
    /// <param name="offset">The first item of the page</param>
    /// <param name="count">The items of the page</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <param name="sort">The order of the list, one of those the music server offers for it; null for its own</param>
    /// <param name="filter">The text the music server filters the list by, for a list it filters; null for the whole
    /// list</param>
    /// <returns>The page</returns>
    public Task<Page<T>> LibraryAsync<T>(
        LibraryKind<T> kind, int offset, int count, CancellationToken cancellationToken, LibrarySort? sort = null, string? filter = null)
    {
        string order = sort is null ? "" : "&sort=" + SnakeCaseEnumConverter<LibrarySort>.Name(sort.Value);
        string filtered = filter is null ? "" : "&filter=" + Uri.EscapeDataString(filter);
        return this.PageAsync<Page<T>>($"api/library/{kind.Name}?", offset, count, cancellationToken, order + filtered);
    }

    /// <summary>
    /// An artist of the library with a page of its albums
    /// </summary>
    /// <param name="artistRef">The artist</param>
    /// <param name="offset">The first entry of the page</param>
    /// <param name="count">The entries of the page</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The artist with the page</returns>
    public Task<ArtistDetail> ArtistAsync(string artistRef, int offset, int count, CancellationToken cancellationToken) =>
        this.PageAsync<ArtistDetail>($"api/library/artists/{Uri.EscapeDataString(artistRef)}?", offset, count, cancellationToken);

    /// <summary>
    /// An album with a page of its tracks
    /// </summary>
    /// <param name="albumRef">The album</param>
    /// <param name="offset">The first entry of the page</param>
    /// <param name="count">The entries of the page</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The album with the page</returns>
    public Task<AlbumDetail> AlbumAsync(string albumRef, int offset, int count, CancellationToken cancellationToken) =>
        this.PageAsync<AlbumDetail>($"api/library/albums/{Uri.EscapeDataString(albumRef)}?", offset, count, cancellationToken);

    /// <summary>
    /// A genre of the library with a page of its albums
    /// </summary>
    /// <param name="genreRef">The genre</param>
    /// <param name="offset">The first entry of the page</param>
    /// <param name="count">The entries of the page</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The genre with the page</returns>
    public Task<GenreDetail> GenreAsync(string genreRef, int offset, int count, CancellationToken cancellationToken) =>
        this.PageAsync<GenreDetail>($"api/library/genres/{Uri.EscapeDataString(genreRef)}?", offset, count, cancellationToken);

    /// <summary>
    /// A playlist with a page of its tracks
    /// </summary>
    /// <param name="playlistRef">The playlist</param>
    /// <param name="offset">The first entry of the page</param>
    /// <param name="count">The entries of the page</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The playlist with the page</returns>
    public Task<PlaylistDetail> PlaylistAsync(string playlistRef, int offset, int count, CancellationToken cancellationToken) =>
        this.PageAsync<PlaylistDetail>($"api/library/playlists/{Uri.EscapeDataString(playlistRef)}?", offset, count, cancellationToken);

    /// <summary>
    /// The artist of an album of the library with a page of its other albums
    /// </summary>
    /// <param name="albumRef">The album</param>
    /// <param name="offset">The first entry of the page</param>
    /// <param name="count">The entries of the page</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The artist with the page</returns>
    public Task<ArtistDetail> ArtistAlbumsAsync(string albumRef, int offset, int count, CancellationToken cancellationToken) =>
        this.PageAsync<ArtistDetail>($"api/library/albums/{Uri.EscapeDataString(albumRef)}/artist-albums?", offset, count, cancellationToken);

    /// <summary>
    /// A page of the albums similar to an album of the library
    /// </summary>
    /// <param name="albumRef">The album</param>
    /// <param name="offset">The first entry of the page</param>
    /// <param name="count">The entries of the page</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The page</returns>
    public Task<Page<Album>> SimilarAlbumsAsync(string albumRef, int offset, int count, CancellationToken cancellationToken) =>
        this.PageAsync<Page<Album>>($"api/library/albums/{Uri.EscapeDataString(albumRef)}/similar?", offset, count, cancellationToken);

    /// <summary>
    /// Plays items on a player of the music server, one request after the other, so that the queue has them in the order
    /// given: those to play next go from the last to the first, as each takes the place after the current track, and those
    /// after one played now go to the end of the queue. A request that fails stops the others
    /// </summary>
    /// <param name="playerId">The player of the music server</param>
    /// <param name="itemRefs">The items; one alone for a radio and for a shuffle</param>
    /// <param name="action">The action</param>
    /// <param name="cancellationToken">Stops the requests</param>
    /// <returns>A task that completes once the music server took them all</returns>
    public async Task PlayAsync(string playerId, IReadOnlyList<string> itemRefs, ItemAction action, CancellationToken cancellationToken)
    {
        foreach (string itemRef in action == ItemAction.PlayNext ? itemRefs.Reverse() : itemRefs)
        {
            await this.PlayAsync(playerId, new ItemPlay(itemRef, action), cancellationToken);
            if (action == ItemAction.PlayNow)
                action = ItemAction.AddToQueue;
        }
    }

    /// <summary>
    /// The saved playlists the music server edits, read a page at a time: tracks are added to these
    /// </summary>
    /// <param name="cancellationToken">Stops the requests</param>
    /// <returns>The playlists</returns>
    public IAsyncEnumerable<Playlist> EditablePlaylistsAsync(CancellationToken cancellationToken) => PagedList.ReadAsync(
        (offset, count) => this.LibraryAsync(LibraryKinds.Playlists, offset, count, cancellationToken), PLAYLISTS_SIZE)
        .Where(TakesTracks);

    /// <summary>
    /// Adds the tracks of items at the end of a saved playlist, one request after the other in the order given. A request
    /// that fails stops the others
    /// </summary>
    /// <param name="playlistRef">The playlist</param>
    /// <param name="itemRefs">The items</param>
    /// <param name="cancellationToken">Stops the requests</param>
    /// <returns>A task that completes once the music server added them all</returns>
    public async Task AddToPlaylistAsync(string playlistRef, IReadOnlyList<string> itemRefs, CancellationToken cancellationToken)
    {
        foreach (string itemRef in itemRefs)
            await this.EditPlaylistAsync(playlistRef, new PlaylistEdit.AddTracks(itemRef), cancellationToken);
    }

    /// <summary>
    /// Removes tracks from a saved playlist, one request after the other from the last position to the first, so that none
    /// moves those still to remove. A request that fails stops the others
    /// </summary>
    /// <param name="playlistRef">The playlist</param>
    /// <param name="positions">The positions of the tracks, in any order</param>
    /// <param name="cancellationToken">Stops the requests</param>
    /// <returns>A task that completes once the music server removed them all</returns>
    public async Task RemoveFromPlaylistAsync(string playlistRef, IEnumerable<int> positions, CancellationToken cancellationToken)
    {
        foreach (int position in positions.OrderDescending())
            await this.EditPlaylistAsync(playlistRef, new PlaylistEdit.RemoveTrack(position), cancellationToken);
    }

    /// <summary>
    /// What the music server knows of an album of the library, for its sheet of information
    /// </summary>
    /// <param name="albumRef">The album</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The information</returns>
    public Task<AlbumInfo> AlbumInfoAsync(string albumRef, CancellationToken cancellationToken)
    {
        return this.GetAsync($"api/library/albums/{Uri.EscapeDataString(albumRef)}/info", this.Info<AlbumInfo>(), cancellationToken);
    }

    /// <summary>
    /// The formats of albums of the library whose page carried none, in the order of <paramref name="albumRefs"/>
    /// </summary>
    /// <param name="albumRefs">The albums, at most 200</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The formats</returns>
    public Task<List<AlbumFormat>> AlbumFormatsAsync(IEnumerable<string> albumRefs, CancellationToken cancellationToken)
    {
        string refs = string.Join(",", albumRefs.Select(Uri.EscapeDataString));
        return this.GetAsync($"api/library/albums/formats?refs={refs}", this.Info<List<AlbumFormat>>(), cancellationToken);
    }

    /// <summary>
    /// Where each initial letter starts in a list of the library: <paramref name="kind"/> is <c>artists</c>,
    /// <c>albums</c> or <c>genres</c>
    /// </summary>
    /// <param name="kind">The list</param>
    /// <param name="sort">The order of the list, as for its pages; null for its own</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The letters with items, in the order of the list</returns>
    public Task<List<IndexLetter>> IndexAsync(string kind, LibrarySort? sort, CancellationToken cancellationToken)
    {
        string order = sort is null ? "" : "?sort=" + SnakeCaseEnumConverter<LibrarySort>.Name(sort.Value);
        return this.GetAsync($"api/library/{kind}/index{order}", this.Info<List<IndexLetter>>(), cancellationToken);
    }

    /// <summary>
    /// A page of the matches of a search for a player of the music server, in the library and in the online services
    /// </summary>
    /// <typeparam name="T">The items searched</typeparam>
    /// <param name="playerId">The player of the music server</param>
    /// <param name="kind">What is searched: the artists, the albums, the tracks or the playlists</param>
    /// <param name="text">The text searched</param>
    /// <param name="offset">The first match of the page</param>
    /// <param name="count">The matches of the page</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The page</returns>
    public Task<Page<T>> SearchAsync<T>(
        string playerId, LibraryKind<T> kind, string text, int offset, int count, CancellationToken cancellationToken) =>
        this.PageAsync<Page<T>>(
            $"api/player/{Uri.EscapeDataString(playerId)}/search/{kind.Name}?text={Uri.EscapeDataString(text)}&", offset, count, cancellationToken);

    /// <summary>
    /// A page of the online services of the music server
    /// </summary>
    /// <param name="playerId">The player of the music server</param>
    /// <param name="offset">The first service of the page</param>
    /// <param name="count">The services of the page</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The page</returns>
    public Task<Page<Service>> ServicesAsync(string playerId, int offset, int count, CancellationToken cancellationToken) =>
        this.BrowseAsync<Page<Service>>(playerId, "services", offset, count, cancellationToken);

    /// <summary>
    /// A page of the albums among the favorites of a player of the music server
    /// </summary>
    /// <param name="playerId">The player of the music server</param>
    /// <param name="offset">The first album of the page</param>
    /// <param name="count">The albums of the page</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The page</returns>
    public Task<Page<Album>> FavoriteAlbumsAsync(string playerId, int offset, int count, CancellationToken cancellationToken) =>
        this.BrowseAsync<Page<Album>>(playerId, "favorite-albums", offset, count, cancellationToken);

    /// <summary>
    /// A page of a list of a player of the music server
    /// </summary>
    /// <typeparam name="T">The answer: a page, or an object that holds one</typeparam>
    /// <param name="playerId">The player of the music server</param>
    /// <param name="path">The path of the list under the player, with the references escaped</param>
    /// <param name="offset">The first entry of the page</param>
    /// <param name="count">The entries of the page</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The answer</returns>
    public Task<T> BrowseAsync<T>(string playerId, string path, int offset, int count, CancellationToken cancellationToken) =>
        this.PageAsync<T>($"api/player/{Uri.EscapeDataString(playerId)}/{path}?", offset, count, cancellationToken);

    #endregion

    #region Private methods

    /// <summary>
    /// Reads a page
    /// </summary>
    /// <typeparam name="T">The answer: a page, or an object that holds one</typeparam>
    /// <param name="uri">The address up to the page, with the <c>?</c> or the <c>&amp;</c> the page follows</param>
    /// <param name="offset">The first entry of the page</param>
    /// <param name="count">The entries of the page</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <param name="end">What follows the page in the address</param>
    /// <returns>The answer</returns>
    private Task<T> PageAsync<T>(string uri, int offset, int count, CancellationToken cancellationToken, string end = "") =>
        this.GetAsync(uri + FormattableString.Invariant($"offset={offset}&count={count}") + end, this.Info<T>(), cancellationToken);

    /// <summary>
    /// Whether tracks can be added to a playlist
    /// </summary>
    /// <param name="playlist">The playlist</param>
    /// <returns>True for a saved one the music server edits</returns>
    private static bool TakesTracks(Playlist playlist) => playlist.Editable && !playlist.FromService;

    #endregion
}
