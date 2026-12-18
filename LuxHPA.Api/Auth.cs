// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Text;
using System.Text.Json.Serialization;

namespace LuxHPA.Api;

/// <summary>
/// The public health check: whether the audio engine is ready and a music server is configured
/// </summary>
/// <param name="Status">Always <c>ok</c></param>
/// <param name="AudioReady">The SoX engine passed its startup verification</param>
/// <param name="AudioProblems">Why the SoX engine failed its startup verification; absent when audio is ready</param>
/// <param name="SourceProblem">
/// Why the players cannot play from a music server: <c>no_source</c> while none is configured; absent once one is
/// </param>
public sealed record HealthResponse(
    string Status,
    bool AudioReady,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<EngineProblem>? AudioProblems = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? SourceProblem = null);

/// <summary>
/// A login. A direct connection opens its session without checking anything; through the proxy the login needs the
/// password of the remote access and the code of the second factor
/// </summary>
/// <param name="Password">The password</param>
/// <param name="Totp">The code of the second factor, six digits; <see langword="null"/> without one</param>
/// <param name="DeviceName">
/// The name of the device of an app, which receives the refresh token in the answer; <see langword="null"/> for a
/// browser, which receives it in a cookie
/// </param>
public sealed record LoginRequest(string Password, string? Totp = null, string? DeviceName = null)
{
    /// <summary>
    /// Lists the name of the device only: the password and the code never reach a log
    /// </summary>
    private bool PrintMembers(StringBuilder builder)
    {
        if (this.DeviceName is null)
            return false;
        builder.Append("DeviceName = ").Append(this.DeviceName);
        return true;
    }
}

/// <summary>
/// A refresh of the session through the proxy: the refresh token of an app, or none for the cookie of a browser
/// </summary>
/// <param name="Token">The refresh token of the app; <see langword="null"/> when the cookie carries it</param>
public sealed record RefreshRequest(string? Token = null)
{
    /// <summary>
    /// Lists nothing: the token never reaches a log
    /// </summary>
    private bool PrintMembers(StringBuilder builder) => false;
}

/// <summary>
/// A valid session and the CSRF token its state-changing requests send
/// </summary>
/// <param name="Authenticated">Always <see langword="true"/></param>
/// <param name="CsrfToken">The value of the <c>X-CSRF-Token</c> header</param>
/// <param name="RefreshToken">
/// The new refresh token of an app, after a login or a refresh through the proxy; absent otherwise
/// </param>
public sealed record AuthSession(
    bool Authenticated,
    string CsrfToken,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? RefreshToken = null)
{
    /// <summary>
    /// Lists whether the session is open only: the tokens never reach a log
    /// </summary>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Authenticated = ").Append(this.Authenticated);
        return true;
    }
}

/// <summary>
/// What the first-start procedure still needs
/// </summary>
/// <param name="LoginRequired">The request came through the proxy: a session needs the login</param>
/// <param name="WizardRequired">The first-start procedure has not been completed yet</param>
public sealed record SetupState(bool LoginRequired, bool WizardRequired);
