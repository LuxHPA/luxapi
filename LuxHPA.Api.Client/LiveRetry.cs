// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Net;

namespace LuxHPA.Api.Client;

/// <summary>
/// When a connection to the live hub is tried again: without end, after 0, 1, 2 and 5 seconds and then every 10, until
/// LuxDSP refuses the session
/// </summary>
public static class LiveRetry
{
    #region Static fields

    /// <summary>
    /// The waits before the first attempts
    /// </summary>
    private static readonly TimeSpan[] s_firstDelays = [TimeSpan.Zero, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5)];

    /// <summary>
    /// The wait before every attempt past <see cref="s_firstDelays"/>
    /// </summary>
    private static readonly TimeSpan s_steadyDelay = TimeSpan.FromSeconds(10);

    #endregion

    #region Public methods

    /// <summary>
    /// The wait before an attempt
    /// </summary>
    /// <param name="previousAttempts">The attempts that failed before it</param>
    /// <returns>The wait</returns>
    public static TimeSpan Delay(long previousAttempts) =>
        previousAttempts < s_firstDelays.Length ? s_firstDelays[previousAttempts] : s_steadyDelay;

    /// <summary>
    /// Whether <paramref name="error"/> is LuxDSP refusing the session
    /// </summary>
    /// <param name="error">Why the connection failed or closed</param>
    /// <returns>True for a refused session</returns>
    public static bool IsRefusal(Exception? error) =>
        error is HttpRequestException request && request.StatusCode == HttpStatusCode.Unauthorized;

    #endregion
}
