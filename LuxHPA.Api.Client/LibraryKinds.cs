// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxHPA.Api.Client;

/// <summary>
/// The lists of the library, each with the items it holds
/// </summary>
public static class LibraryKinds
{
    #region Static fields

    /// <summary>
    /// The artists
    /// </summary>
    public static readonly LibraryKind<Artist> Artists = new LibraryKind<Artist>("artists");

    /// <summary>
    /// The albums
    /// </summary>
    public static readonly LibraryKind<Album> Albums = new LibraryKind<Album>("albums");

    /// <summary>
    /// The tracks
    /// </summary>
    public static readonly LibraryKind<Track> Tracks = new LibraryKind<Track>("tracks");

    /// <summary>
    /// The genres
    /// </summary>
    public static readonly LibraryKind<Genre> Genres = new LibraryKind<Genre>("genres");

    /// <summary>
    /// The playlists
    /// </summary>
    public static readonly LibraryKind<Playlist> Playlists = new LibraryKind<Playlist>("playlists");

    /// <summary>
    /// The albums added last
    /// </summary>
    public static readonly LibraryKind<Album> NewMusic = new LibraryKind<Album>("new-music");

    /// <summary>
    /// The albums played last
    /// </summary>
    public static readonly LibraryKind<Album> RecentlyPlayed = new LibraryKind<Album>("recently-played");

    #endregion
}

/// <summary>
/// A list of the library
/// </summary>
/// <typeparam name="T">The items of the list</typeparam>
/// <param name="Name">The name of the list in the API</param>
public sealed record LibraryKind<T>(string Name);
