// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;
using LuxHPA.Api.Json;

namespace LuxHPA.Api.Presentation;

/// <summary>
/// The albums of the lists: those of the sections that gather some of the library, and the ones whose format is asked apart
/// </summary>
public static class LibraryAlbums
{
    #region Public methods

    /// <summary>
    /// Reads albums of a section
    /// </summary>
    /// <param name="client">The API of LuxDSP</param>
    /// <param name="section"><see cref="LibrarySection.RecentlyPlayed"/>, <see cref="LibrarySection.RecentlyAdded"/> or
    /// <see cref="LibrarySection.FavoriteAlbums"/></param>
    /// <param name="playerId">The player of the music server, which the favorites are read for</param>
    /// <param name="offset">The index of the first album</param>
    /// <param name="count">The albums read at most</param>
    /// <param name="cancellationToken">Cancels the reading</param>
    /// <returns>The albums</returns>
    public static Task<Page<Album>> CollectionAsync(
        this MusicClient client, LibrarySection section, string? playerId, int offset, int count, CancellationToken cancellationToken) => section switch
    {
        LibrarySection.RecentlyPlayed => client.LibraryAsync("recently-played", null, offset, count, ApiJsonContext.Tolerant.PageAlbum, cancellationToken),
        LibrarySection.RecentlyAdded => client.LibraryAsync("new-music", null, offset, count, ApiJsonContext.Tolerant.PageAlbum, cancellationToken),
        LibrarySection.FavoriteAlbums => client.BrowseAsync(playerId!, "favorite-albums", null, offset, count, ApiJsonContext.Tolerant.PageAlbum, cancellationToken),
        _ => throw new ArgumentOutOfRangeException(nameof(section), section, null),
    };

    /// <summary>
    /// Whether the format of an album is still to ask to the music server, which tells it apart from the lists
    /// </summary>
    /// <param name="album">The album, as a list gave it</param>
    /// <param name="info">The control of the music server; null while none is connected</param>
    /// <returns>True for an album of the library that came without its format</returns>
    public static bool LacksFormat(this Album album, ControlInfo? info) =>
        album is { Codec: null, SampleRate: null, MixedFormats: false, FromService: false } && info?.AlbumFormats == true;

    #endregion
}
