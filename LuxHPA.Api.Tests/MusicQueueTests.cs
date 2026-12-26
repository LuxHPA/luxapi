// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Presentation;

namespace LuxHPA.Api.Tests;

/// <summary>
/// What a queue holds besides the item that plays
/// </summary>
public sealed class MusicQueueTests
{
    #region Public methods

    /// <summary>
    /// Clearing a queue leaves its current item, which can be none or not among the items any more
    /// </summary>
    /// <param name="count">The items</param>
    /// <param name="current">The place of the current one</param>
    /// <param name="others">The items that clearing removes</param>
    [Theory]
    [InlineData(5, 4, 4)]
    [InlineData(1, 0, 0)]
    [InlineData(5, null, 5)]
    [InlineData(5, 5, 5)]
    [InlineData(5, -1, 5)]
    [InlineData(0, null, 0)]
    public void CountsTheItemsClearingRemoves(int count, int? current, int others) =>
        Assert.Equal(others, new QueueSummary(count, current, null, "1").Others());

    #endregion
}
