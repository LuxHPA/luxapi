// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;

namespace LuxHPA.Api.Tests;

/// <summary>
/// The lists read a page at a time
/// </summary>
public sealed class PagedListTests
{
    #region Public methods

    /// <summary>
    /// A reading takes the items asked and stops at the end of the list, without a request more
    /// </summary>
    /// <param name="offset">The first item</param>
    /// <param name="count">The items at most</param>
    /// <param name="expected">The requests, each an offset with the items asked</param>
    /// <param name="last">The last item read</param>
    [Theory]
    [InlineData(0, int.MaxValue, "0+4 4+4 8+4", 9)]
    [InlineData(3, 5, "3+4 7+1", 7)]
    [InlineData(6, 4, "6+4", 9)]
    public async Task ReadsTheItemsAsked(int offset, int count, string expected, int last)
    {
        int[] list = [.. Enumerable.Range(0, 10)];
        List<string> requests = new List<string>();

        List<int> read = await PagedList.ReadAsync((from, size) =>
        {
            requests.Add($"{from}+{size}");
            return Task.FromResult(new Page<int>(from, list.Length, list.Skip(from).Take(size).ToList()));
        }, 4, offset, count).ToListAsync();

        Assert.Equal(expected, string.Join(' ', requests));
        Assert.Equal(Enumerable.Range(offset, last - offset + 1), read);
    }

    #endregion
}
