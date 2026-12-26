// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxHPA.Api.Presentation;

/// <summary>
/// A part of the music of a server that an interface opens
/// </summary>
public enum LibrarySection
{
    /// <summary>
    /// The library, which opens its lists
    /// </summary>
    Library,

    /// <summary>
    /// The favorites of the music server
    /// </summary>
    Favorites,

    /// <summary>
    /// The albums added of late
    /// </summary>
    RecentlyAdded,

    /// <summary>
    /// The albums played of late
    /// </summary>
    RecentlyPlayed,

    /// <summary>
    /// The favorite albums of the library
    /// </summary>
    FavoriteAlbums,

    /// <summary>
    /// The online services
    /// </summary>
    Services,

    /// <summary>
    /// The radio
    /// </summary>
    Radio,

    /// <summary>
    /// The artists of the library
    /// </summary>
    Artists,

    /// <summary>
    /// The albums of the library
    /// </summary>
    Albums,

    /// <summary>
    /// The tracks of the library
    /// </summary>
    Tracks,

    /// <summary>
    /// The genres of the library
    /// </summary>
    Genres,

    /// <summary>
    /// The saved playlists
    /// </summary>
    Playlists,
}

/// <summary>
/// The sections the interfaces show and their order, by what the control of the music server offers
/// </summary>
public static class LibraryLayout
{
    #region Constants

    /// <summary>
    /// The items a shelf shows; the whole list opens apart
    /// </summary>
    public const int SHELF_SIZE = 20;

    #endregion

    #region Public methods

    /// <summary>
    /// The shelves of Home
    /// </summary>
    /// <param name="info">The control of the music server; null while none is connected</param>
    /// <returns>The sections; none until the control is read</returns>
    public static IReadOnlyList<LibrarySection> Shelves(ControlInfo? info) => info is null
        ? []
        : [LibrarySection.RecentlyPlayed, LibrarySection.RecentlyAdded, LibrarySection.FavoriteAlbums, LibrarySection.Playlists];

    /// <summary>
    /// The roots of the music: the library always, the others once the control is read, the services and the radio where
    /// the music server has them
    /// </summary>
    /// <param name="info">The control of the music server; null while none is connected</param>
    /// <returns>The sections</returns>
    public static IReadOnlyList<LibrarySection> Roots(ControlInfo? info)
    {
        List<LibrarySection> roots = [LibrarySection.Library];

        if (info is null)
            return roots;
        roots.AddRange([LibrarySection.Favorites, LibrarySection.RecentlyAdded, LibrarySection.RecentlyPlayed]);
        if (info.Services)
            roots.Add(LibrarySection.Services);
        if (info.Radio)
            roots.Add(LibrarySection.Radio);
        return roots;
    }

    /// <summary>
    /// The lists of the library: the tracks and the playlists only once the control is read
    /// </summary>
    /// <param name="info">The control of the music server; null while none is connected</param>
    /// <returns>The sections</returns>
    public static IReadOnlyList<LibrarySection> Lists(ControlInfo? info) => info is null
        ? [LibrarySection.Artists, LibrarySection.Albums, LibrarySection.Genres]
        : [LibrarySection.Artists, LibrarySection.Albums, LibrarySection.Tracks, LibrarySection.Genres, LibrarySection.Playlists];

    /// <summary>
    /// The key of the name of a section
    /// </summary>
    /// <param name="section">The section</param>
    /// <returns>The key of the text</returns>
    public static string TextKey(LibrarySection section) => section switch
    {
        LibrarySection.Library => "player.roots.library",
        LibrarySection.Favorites => "player.roots.favorites",
        LibrarySection.RecentlyAdded => "player.roots.recently_added",
        LibrarySection.RecentlyPlayed => "player.roots.recently_played",
        LibrarySection.FavoriteAlbums => "home.favoriteAlbums",
        LibrarySection.Services => "player.roots.services",
        LibrarySection.Radio => "player.roots.radio",
        LibrarySection.Artists => "player.library.artists",
        LibrarySection.Albums => "player.library.albums",
        LibrarySection.Tracks => "player.library.tracks",
        LibrarySection.Genres => "player.library.genres",
        LibrarySection.Playlists => "player.library.playlists",
        _ => throw new ArgumentOutOfRangeException(nameof(section), section, null),
    };

    #endregion
}
