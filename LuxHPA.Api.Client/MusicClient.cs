// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace LuxHPA.Api.Client;

/// <summary>
/// The music of a LuxDSP: the players of the music server, their queues and commands, the library and the playlists.
/// Where an answer has more than one shape, or the client reads its own, the caller gives the JSON of the answer
/// </summary>
public abstract class MusicClient : ApiClient
{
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
        return this.SendAsync<ControlInfo>(HttpMethod.Get, "api/player", null, cancellationToken);
    }

    /// <summary>
    /// A page of the queue of a player of the music server
    /// </summary>
    /// <param name="playerId">The player of the music server</param>
    /// <param name="offset">The first item of the page</param>
    /// <param name="count">The items of the page</param>
    /// <param name="type">The JSON of the answer</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The page</returns>
    public Task<T> QueueAsync<T>(string playerId, int offset, int count, JsonTypeInfo<T> type, CancellationToken cancellationToken)
    {
        string uri = FormattableString.Invariant($"api/player/{Uri.EscapeDataString(playerId)}/queue?offset={offset}&count={count}");
        return this.GetAsync(uri, type, cancellationToken);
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
    /// A list of the library, or one of its items: <paramref name="kind"/> is <c>artists</c>, <c>albums</c>,
    /// <c>tracks</c>, <c>genres</c>, <c>playlists</c>, <c>new-music</c> or <c>recently-played</c>
    /// </summary>
    /// <param name="kind">The list</param>
    /// <param name="itemRef">The item of the list; null for the list itself</param>
    /// <param name="offset">The first entry of the page</param>
    /// <param name="count">The entries of the page</param>
    /// <param name="type">The JSON of the answer</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <param name="sort">The order of a list, one of those the music server offers for it; null for its own</param>
    /// <param name="filter">The text the music server filters a list by, for a list it filters; null for the whole
    /// list</param>
    /// <returns>The list or the item</returns>
    public Task<T> LibraryAsync<T>(
        string kind, string? itemRef, int offset, int count, JsonTypeInfo<T> type, CancellationToken cancellationToken, LibrarySort? sort = null,
        string? filter = null)
    {
        string item = itemRef is null ? "" : "/" + Uri.EscapeDataString(itemRef);
        string order = sort is null ? "" : "&sort=" + SnakeCaseEnumConverter<LibrarySort>.Name(sort.Value);
        string filtered = filter is null ? "" : "&filter=" + Uri.EscapeDataString(filter);
        return this.GetAsync(FormattableString.Invariant($"api/library/{kind}{item}?offset={offset}&count={count}{order}{filtered}"), type, cancellationToken);
    }

    /// <summary>
    /// A page of a list about an album of the library: <paramref name="list"/> is <c>artist-albums</c>, its artist with
    /// its other albums, or <c>similar</c>, the albums similar to it
    /// </summary>
    /// <param name="albumRef">The album</param>
    /// <param name="list">The list</param>
    /// <param name="offset">The index of the first album of the page</param>
    /// <param name="count">The albums at most</param>
    /// <param name="type">The JSON of the answer</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The list</returns>
    public Task<T> AlbumListAsync<T>(string albumRef, string list, int offset, int count, JsonTypeInfo<T> type, CancellationToken cancellationToken)
    {
        return this.GetAsync(FormattableString.Invariant($"api/library/albums/{Uri.EscapeDataString(albumRef)}/{list}?offset={offset}&count={count}"), type, cancellationToken);
    }

    /// <summary>
    /// What the music server knows of an album of the library, for its sheet of information
    /// </summary>
    /// <param name="albumRef">The album</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The information</returns>
    public Task<AlbumInfo> AlbumInfoAsync(string albumRef, CancellationToken cancellationToken)
    {
        return this.SendAsync<AlbumInfo>(HttpMethod.Get, $"api/library/albums/{Uri.EscapeDataString(albumRef)}/info", null, cancellationToken);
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
        return this.SendAsync<List<AlbumFormat>>(HttpMethod.Get, $"api/library/albums/formats?refs={refs}", null, cancellationToken);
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
        return this.SendAsync<List<IndexLetter>>(HttpMethod.Get, $"api/library/{kind}/index{order}", null, cancellationToken);
    }

    /// <summary>
    /// A list of a player of the music server: <paramref name="path"/> is <c>favorites</c>, <c>services</c>,
    /// <c>services/{ref}</c>, <c>folders/{ref}</c>, <c>radio</c> or
    /// <c>search/{kind}</c>, with the references escaped
    /// </summary>
    /// <param name="playerId">The player of the music server</param>
    /// <param name="path">The list</param>
    /// <param name="text">The text searched; null outside a search</param>
    /// <param name="offset">The first entry of the page</param>
    /// <param name="count">The entries of the page</param>
    /// <param name="type">The JSON of the answer</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The list</returns>
    public Task<T> BrowseAsync<T>(
        string playerId, string path, string? text, int offset, int count, JsonTypeInfo<T> type, CancellationToken cancellationToken)
    {
        string search = text is null ? "" : "text=" + Uri.EscapeDataString(text) + "&";
        string uri = FormattableString.Invariant($"api/player/{Uri.EscapeDataString(playerId)}/{path}?{search}offset={offset}&count={count}");
        return this.GetAsync(uri, type, cancellationToken);
    }

    #endregion
}
