// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;

namespace LuxHPA.Api.Presentation;

/// <summary>
/// The search in the library and in the online services: its groups, read together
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
        Task<Page<Artist>> artists = client.SearchAsync(playerId, LibraryKinds.Artists, text, 0, GROUP_SIZE, cancellationToken);
        Task<Page<Album>> albums = client.SearchAsync(playerId, LibraryKinds.Albums, text, 0, GROUP_SIZE, cancellationToken);
        Task<Page<Track>> tracks = client.SearchAsync(playerId, LibraryKinds.Tracks, text, 0, GROUP_SIZE, cancellationToken);
        Task<Page<Playlist>> playlists = client.SearchAsync(playerId, LibraryKinds.Playlists, text, 0, GROUP_SIZE, cancellationToken);

        await Task.WhenAll(artists, albums, tracks, playlists);
        return new SearchMatches((await artists).Items, (await albums).Items, (await tracks).Items, (await playlists).Items);
    }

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
