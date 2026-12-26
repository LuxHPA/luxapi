// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxHPA.Api.Client;

/// <summary>
/// The lists LuxDSP gives a page at a time
/// </summary>
public static class PagedList
{
    #region Public methods

    /// <summary>
    /// Reads the items of a list, a page after the other: each page is asked once the items of the one before are taken
    /// </summary>
    /// <typeparam name="T">The items of the list</typeparam>
    /// <param name="page">Reads the page of the list from an offset, with the items asked</param>
    /// <param name="pageSize">The items of a page at most</param>
    /// <param name="offset">The first item</param>
    /// <param name="count">The items at most; the whole list without it</param>
    /// <returns>The items</returns>
    public static async IAsyncEnumerable<T> ReadAsync<T>(Func<int, int, Task<Page<T>>> page, int pageSize, int offset = 0, int count = int.MaxValue)
    {
        int read = 0;

        while (read < count)
        {
            Page<T> next = await page(offset + read, Math.Min(pageSize, count - read));
            foreach (T item in next.Items)
                yield return item;
            read += next.Items.Count;
            if (next.Items.Count == 0 || offset + read >= next.Total)
                yield break;
        }
    }

    #endregion
}
