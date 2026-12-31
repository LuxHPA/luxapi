// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;

namespace LuxHPA.Api.Tests;

/// <summary>
/// A reading of LuxDSP repeated until LuxDSP answers it
/// </summary>
public sealed class RepeatedReadingTests
{
    #region Public methods

    /// <summary>
    /// A reading that fails is tried again until it succeeds
    /// </summary>
    /// <returns>A task that completes with the test</returns>
    [Fact]
    public async Task AFailedReadingIsTriedAgain()
    {
        int reads = 0;
        List<Exception> failures = [];

        await RepeatedReading.RunAsync(
            () => ++reads < 3 ? throw new TimeoutException() : Task.CompletedTask, () => true, failures.Add, CancellationToken.None);

        Assert.Equal(3, reads);
        Assert.Equal(2, failures.Count);
    }

    /// <summary>
    /// A reading overtaken by a newer one ends at its failure
    /// </summary>
    /// <returns>A task that completes with the test</returns>
    [Fact]
    public async Task AReadingOvertakenEnds()
    {
        int reads = 0;

        await RepeatedReading.RunAsync(
            () =>
            {
                reads++;
                throw new TimeoutException();
            }, () => reads == 0, _ => { }, CancellationToken.None);

        Assert.Equal(1, reads);
    }

    /// <summary>
    /// A reading stopped by its owner reports no failure
    /// </summary>
    /// <returns>A task that completes with the test</returns>
    [Fact]
    public async Task AStoppedReadingReportsNoFailure()
    {
        using CancellationTokenSource stop = new CancellationTokenSource();
        List<Exception> failures = [];

        await Assert.ThrowsAsync<OperationCanceledException>(() => RepeatedReading.RunAsync(
            () =>
            {
                stop.Cancel();
                throw new TimeoutException();
            }, () => true, failures.Add, stop.Token));

        Assert.Empty(failures);
    }

    #endregion
}
