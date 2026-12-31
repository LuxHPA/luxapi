// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;

namespace LuxHPA.Api.Presentation;

/// <summary>
/// The albums of the lists: those of the sections that gather some of the library, on the shelves of Home with the
/// playlists, the ones whose format is asked apart, and the artists of their tracks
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
        LibrarySection.RecentlyPlayed => client.LibraryAsync(LibraryKinds.RecentlyPlayed, offset, count, cancellationToken),
        LibrarySection.RecentlyAdded => client.LibraryAsync(LibraryKinds.NewMusic, offset, count, cancellationToken),
        LibrarySection.FavoriteAlbums => client.FavoriteAlbumsAsync(playerId!, offset, count, cancellationToken),
        _ => throw new ArgumentOutOfRangeException(nameof(section), section, null),
    };

    /// <summary>
    /// Reads the items of a shelf of Home
    /// </summary>
    /// <typeparam name="T">The items as the interface shows them</typeparam>
    /// <param name="client">The API of LuxDSP</param>
    /// <param name="section">The shelf, one of <see cref="LibraryLayout.Shelves"/></param>
    /// <param name="playerId">The player of the music server, which the favorites are read for</param>
    /// <param name="album">The item of an album</param>
    /// <param name="playlist">The item of a playlist</param>
    /// <param name="cancellationToken">Cancels the reading</param>
    /// <returns>The items</returns>
    public static async Task<List<T>> HomeShelfAsync<T>(
        this MusicClient client, LibrarySection section, string? playerId, Func<Album, T> album, Func<Playlist, T> playlist, CancellationToken cancellationToken)
    {
        if (section == LibrarySection.Playlists)
            return (await client.LibraryAsync(LibraryKinds.Playlists, 0, LibraryLayout.SHELF_SIZE, cancellationToken)).Items.Select(playlist).ToList();
        return (await client.CollectionAsync(section, playerId, 0, LibraryLayout.SHELF_SIZE, cancellationToken)).Items.Select(album).ToList();
    }

    /// <summary>
    /// Reads the shelves under the tracks of an album of the library, at the same time: the other albums of its artist,
    /// when the music server tells the artist, and the albums similar to it
    /// </summary>
    /// <param name="client">The API of LuxDSP</param>
    /// <param name="album">The album</param>
    /// <param name="cancellationToken">Cancels the reading</param>
    /// <returns>The shelves with an album at least, in their order; none for an album of an online service</returns>
    public static async Task<IReadOnlyList<AlbumShelf>> ShelvesAsync(this MusicClient client, Album album, CancellationToken cancellationToken)
    {
        string[] lists = album.FromService ? [] : album.ArtistRef is null ? [AlbumShelf.SIMILAR] : [AlbumShelf.ARTIST_ALBUMS, AlbumShelf.SIMILAR];
        AlbumShelf[] shelves = await Task.WhenAll(lists.Select(list => client.ShelfAsync(album.Ref, list, 0, LibraryLayout.SHELF_SIZE, cancellationToken)));

        return shelves.Where(shelf => shelf.Albums.Items.Count > 0).ToList();
    }

    /// <summary>
    /// Reads albums of a shelf of an album
    /// </summary>
    /// <param name="client">The API of LuxDSP</param>
    /// <param name="albumRef">The album under whose tracks the shelf is</param>
    /// <param name="list"><see cref="AlbumShelf.ARTIST_ALBUMS"/> or <see cref="AlbumShelf.SIMILAR"/></param>
    /// <param name="offset">The index of the first album</param>
    /// <param name="count">The albums read at most</param>
    /// <param name="cancellationToken">Cancels the reading</param>
    /// <returns>The shelf with these albums</returns>
    public static async Task<AlbumShelf> ShelfAsync(this MusicClient client, string albumRef, string list, int offset, int count, CancellationToken cancellationToken)
    {
        if (list == AlbumShelf.SIMILAR)
            return new AlbumShelf(list, null, await client.SimilarAlbumsAsync(albumRef, offset, count, cancellationToken));

        ArtistDetail artist = await client.ArtistAlbumsAsync(albumRef, offset, count, cancellationToken);
        return new AlbumShelf(list, artist.Artist.Name, artist.Albums);
    }

    /// <summary>
    /// Whether the format of an album is still to ask to the music server, which tells it apart from the lists
    /// </summary>
    /// <param name="album">The album, as a list gave it</param>
    /// <param name="info">The control of the music server; null while none is connected</param>
    /// <returns>True for an album of the library that came without its format</returns>
    public static bool LacksFormat(this Album album, ControlInfo? info) =>
        album is { Codec: null, SampleRate: null, MixedFormats: false, FromService: false } && info?.AlbumFormats == true;

    /// <summary>
    /// The artist of a track in the page of its album
    /// </summary>
    /// <param name="track">The track</param>
    /// <param name="album">The album</param>
    /// <returns>The artist; null for the one of the album, which the page says by itself</returns>
    public static string? ArtistOn(this Track track, Album album) => track.Artist != album.Artist ? track.Artist : null;

    #endregion
}
