// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Localization;

namespace LuxHPA.Api.Presentation;

/// <summary>
/// A shelf under the tracks of an album, or a page of its whole list
/// </summary>
/// <param name="List">What it shows, as the API names it: <see cref="ARTIST_ALBUMS"/> or <see cref="SIMILAR"/></param>
/// <param name="Artist">The name of the artist of the albums; null for the similar ones</param>
/// <param name="Albums">The albums</param>
public sealed record AlbumShelf(string List, string? Artist, Page<Album> Albums)
{
    #region Constants

    /// <summary>
    /// The other albums of the artist of an album
    /// </summary>
    public const string ARTIST_ALBUMS = "artist-albums";

    /// <summary>
    /// The albums similar to an album
    /// </summary>
    public const string SIMILAR = "similar";

    #endregion

    #region Public methods

    /// <summary>
    /// The title of the shelf and of the page of its whole list
    /// </summary>
    /// <param name="texts">The texts of the application</param>
    /// <returns>The title</returns>
    public string Title(IStringLocalizer texts) => this.List == ARTIST_ALBUMS ? texts["music.moreFrom", this.Artist!] : texts["music.similarAlbums"];

    #endregion
}
