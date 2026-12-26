// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;
using LuxHPA.Api.Json;
using System.Text.Json.Serialization.Metadata;

namespace LuxHPA.Api.Presentation;

/// <summary>
/// The search in the library and in the online services: its groups, read together, and the whole of one of them
/// </summary>
public static class MusicSearch
{
    #region Constants

    /// <summary>
    /// The matches read of each group
    /// </summary>
    private const int GROUP_SIZE = 50;

    #endregion

    #region Public methods

    /// <summary>
    /// Reads the first matches of every group, all at once
    /// </summary>
    /// <param name="client">The API of LuxDSP</param>
    /// <param name="playerId">The player of the music server the search is for</param>
    /// <param name="text">The text searched</param>
    /// <param name="cancellationToken">Cancels the reading</param>
    /// <returns>The matches</returns>
    public static async Task<SearchMatches> SearchAsync(this MusicClient client, string playerId, string text, CancellationToken cancellationToken)
    {
        Task<Page<Artist>> artists = client.SearchAsync(playerId, "artists", text, 0, GROUP_SIZE, ApiJsonContext.Tolerant.PageArtist, cancellationToken);
        Task<Page<Album>> albums = client.SearchAsync(playerId, "albums", text, 0, GROUP_SIZE, ApiJsonContext.Tolerant.PageAlbum, cancellationToken);
        Task<Page<Track>> tracks = client.SearchAsync(playerId, "tracks", text, 0, GROUP_SIZE, ApiJsonContext.Tolerant.PageTrack, cancellationToken);
        Task<Page<Playlist>> playlists = client.SearchAsync(playerId, "playlists", text, 0, GROUP_SIZE, ApiJsonContext.Tolerant.PagePlaylist, cancellationToken);

        await Task.WhenAll(artists, albums, tracks, playlists);
        return new SearchMatches((await artists).Items, (await albums).Items, (await tracks).Items, (await playlists).Items);
    }

    /// <summary>
    /// Reads matches of a group
    /// </summary>
    /// <param name="client">The API of LuxDSP</param>
    /// <param name="playerId">The player of the music server the search is for</param>
    /// <param name="group">The group, as the API names the lists of the library: <c>artists</c>, <c>albums</c>, <c>tracks</c> or <c>playlists</c></param>
    /// <param name="text">The text searched</param>
    /// <param name="offset">The index of the first match</param>
    /// <param name="count">The matches read at most</param>
    /// <param name="type">The JSON of the answer</param>
    /// <param name="cancellationToken">Cancels the reading</param>
    /// <typeparam name="T">The matches of the group</typeparam>
    /// <returns>The matches</returns>
    public static Task<Page<T>> SearchAsync<T>(
        this MusicClient client, string playerId, string group, string text, int offset, int count, JsonTypeInfo<Page<T>> type, CancellationToken cancellationToken) =>
        client.BrowseAsync(playerId, $"search/{group}", text, offset, count, type, cancellationToken);

    #endregion
}

/// <summary>
/// The first matches of a search, by group
/// </summary>
/// <param name="Artists">The artists</param>
/// <param name="Albums">The albums</param>
/// <param name="Tracks">The tracks</param>
/// <param name="Playlists">The playlists</param>
public sealed record SearchMatches(List<Artist> Artists, List<Album> Albums, List<Track> Tracks, List<Playlist> Playlists);
