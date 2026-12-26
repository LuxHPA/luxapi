// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Json;

namespace LuxHPA.Api.Presentation;

/// <summary>
/// What a list of the library offers above it, as far as the music server does
/// </summary>
/// <param name="Sorts">The orders the music server sorts the list by, the first its own; none when it takes no choice</param>
/// <param name="Indexed">The music server tells where each letter starts</param>
/// <param name="Filtered">The music server filters the list by a text</param>
public sealed record LibraryTools(IReadOnlyList<LibrarySort> Sorts, bool Indexed, bool Filtered)
{
    #region Public methods

    /// <summary>
    /// The tools of a list
    /// </summary>
    /// <param name="list">The list, as the API names it</param>
    /// <param name="info">The control of the music server; null while none is connected</param>
    /// <returns>The tools; none while no control is read</returns>
    public static LibraryTools Of(string list, ControlInfo? info) => list switch
    {
        "artists" => new LibraryTools(info?.Sorts?.Artists ?? [], info?.Indexes?.Artists == true, info?.Filters?.Artists == true),
        "albums" => new LibraryTools(info?.Sorts?.Albums ?? [], info?.Indexes?.Albums == true, info?.Filters?.Albums == true),
        "tracks" => new LibraryTools(info?.Sorts?.Tracks ?? [], false, info?.Filters?.Tracks == true),
        "genres" => new LibraryTools(info?.Sorts?.Genres ?? [], info?.Indexes?.Genres == true, info?.Filters?.Genres == true),
        "playlists" => new LibraryTools(info?.Sorts?.Playlists ?? [], false, info?.Filters?.Playlists == true),
        _ => throw new ArgumentOutOfRangeException(nameof(list), list, null),
    };

    /// <summary>
    /// The order in force: the one the interface keeps, or the first one when the music server does not offer it
    /// </summary>
    /// <param name="kept">The name of the order kept; null for none</param>
    /// <returns>The order; null for a list that takes no choice</returns>
    public LibrarySort? Sort(string? kept) => this.Sorts.Count == 0 ? null : this.Sorts.FirstOrDefault(sort => sort.ToString() == kept, this.Sorts[0]);

    /// <summary>
    /// The key of the text of an order in the menu of a list: by name is by title for albums and tracks
    /// </summary>
    /// <param name="list">The list, as the API names it</param>
    /// <param name="sort">The order</param>
    /// <returns>The key of the text</returns>
    public static string TextKey(string list, LibrarySort sort) =>
        sort == LibrarySort.Name && list is ("albums" or "tracks") ? "music.sort.title" : "music.sort." + SnakeCaseEnumConverter<LibrarySort>.Name(sort);

    #endregion
}
