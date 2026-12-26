// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;
using LuxHPA.Api.Json;

namespace LuxHPA.Api.Presentation;

/// <summary>
/// The catalogs of a music server, whose items are folders, contents, stations and albums: the favorites, the online
/// services, the internet radio and the folders in them, each at its path in the API
/// </summary>
public static class MusicCatalogs
{
    #region Constants

    /// <summary>
    /// The path of the favorites
    /// </summary>
    public const string FAVORITES = "favorites";

    /// <summary>
    /// The path of the internet radio
    /// </summary>
    public const string RADIO = "radio";

    /// <summary>
    /// What the path of a folder starts with
    /// </summary>
    private const string FOLDERS = "folders/";

    #endregion

    #region Public methods

    /// <summary>
    /// The path of the top of an online service
    /// </summary>
    /// <param name="serviceRef">The reference of the service</param>
    /// <returns>The path</returns>
    public static string Service(string serviceRef) => $"services/{Uri.EscapeDataString(serviceRef)}";

    /// <summary>
    /// The path of a folder of any catalog
    /// </summary>
    /// <param name="folderRef">The reference of the folder</param>
    /// <returns>The path</returns>
    public static string Folder(string folderRef) => FOLDERS + Uri.EscapeDataString(folderRef);

    /// <summary>
    /// Reads items of a catalog: the favorites are a plain page, a service, the radio or a folder an object that holds one
    /// </summary>
    /// <param name="client">The API of LuxDSP</param>
    /// <param name="playerId">The player of the music server the catalog is read for</param>
    /// <param name="path">The path of the catalog</param>
    /// <param name="offset">The index of the first item</param>
    /// <param name="count">The items read at most</param>
    /// <param name="cancellationToken">Cancels the reading</param>
    /// <returns>The items</returns>
    public static async Task<Page<CatalogItem>> CatalogAsync(this MusicClient client, string playerId, string path, int offset, int count, CancellationToken cancellationToken)
    {
        if (path == FAVORITES)
            return await client.BrowseAsync(playerId, path, null, offset, count, ApiJsonContext.Tolerant.PageCatalogItem, cancellationToken);
        if (path.StartsWith(FOLDERS, StringComparison.Ordinal))
            return (await client.BrowseAsync(playerId, path, null, offset, count, ApiJsonContext.Tolerant.CatalogFolder, cancellationToken)).Items;
        return (await client.BrowseAsync(playerId, path, null, offset, count, ApiJsonContext.Tolerant.CatalogDetail, cancellationToken)).Items;
    }

    #endregion
}
