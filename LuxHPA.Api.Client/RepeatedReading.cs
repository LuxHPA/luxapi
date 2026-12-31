// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxHPA.Api.Client;

/// <summary>
/// A reading of LuxDSP repeated until LuxDSP answers it, after the waits of <see cref="LiveRetry"/>
/// </summary>
public static class RepeatedReading
{
    #region Public methods

    /// <summary>
    /// Runs <paramref name="read"/> until it succeeds, while <paramref name="wanted"/> says the answer still serves
    /// </summary>
    /// <param name="read">Reads and hands over the answer</param>
    /// <param name="wanted">Whether the answer still serves: a newer reading replaces this one</param>
    /// <param name="failed">Receives each failure</param>
    /// <param name="cancellationToken">Stops the readings</param>
    /// <returns>A task that completes once LuxDSP answered or the answer serves no more</returns>
    public static async Task RunAsync(Func<Task> read, Func<bool> wanted, Action<Exception> failed, CancellationToken cancellationToken)
    {
        for (long attempts = 0; wanted(); attempts++)
        {
            try
            {
                await read();
                return;
            }
            catch (Exception error)
            {
                cancellationToken.ThrowIfCancellationRequested();
                failed(error);
            }
            await Task.Delay(LiveRetry.Delay(attempts), cancellationToken);
        }
    }

    #endregion
}
