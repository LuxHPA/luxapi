// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;
using LuxHPA.Api.Json;
using Microsoft.Extensions.Localization;
using System.Net;

namespace LuxHPA.Api.Presentation;

/// <summary>
/// The failures of the requests to LuxDSP, of the tracks and of the control of the music server in the words of the user
/// </summary>
public static class FailureTexts
{
    #region Public methods

    /// <summary>
    /// A failure with its cause, when it is one the user can act on
    /// </summary>
    /// <param name="texts">The texts</param>
    /// <param name="failure">What failed</param>
    /// <param name="error">The failure</param>
    /// <returns>The text, as «Command not carried out: LuxDSP does not answer»</returns>
    public static string Failure(this IStringLocalizer texts, string failure, Exception error) =>
        texts.Cause(error) is string cause ? texts["music.failed", failure, cause] : failure;

    /// <summary>
    /// A track the player could not play
    /// </summary>
    /// <param name="texts">The texts</param>
    /// <param name="title">The title of the track</param>
    /// <returns>The text, as «Could not play: So What»</returns>
    public static string TrackFailure(this IStringLocalizer texts, string title) =>
        texts["music.failed", texts[MusicActions.PlayFailedKey(ItemAction.PlayNow)], title];

    /// <summary>
    /// The cause of the failure of a request to LuxDSP in the words of the user, when it is one the user can act on, as
    /// LuxDSP not answering or refusing the access
    /// </summary>
    /// <param name="texts">The texts</param>
    /// <param name="error">The failure</param>
    /// <returns>The cause; <see langword="null"/> for one the user cannot act on</returns>
    public static string? Cause(this IStringLocalizer texts, Exception error)
    {
        if (error is HttpRequestException || error is TaskCanceledException)
            return texts["errors.unreachable"].Value;
        if (error is not ApiException refused)
            return null;

        return refused.Status switch
        {
            // A success that fails holds no model of LuxDSP: something else answered at its address, as a proxy
            >= HttpStatusCode.OK and < HttpStatusCode.Ambiguous => texts["errors.unreachable"].Value,
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => texts["errors.denied"].Value,
            HttpStatusCode.NotFound => texts["errors.notFound"].Value,
            HttpStatusCode.Conflict when refused.Code == "playlist_exists" => texts["errors.playlistExists"].Value,
            HttpStatusCode.UnprocessableEntity or HttpStatusCode.NotImplemented => texts["errors.notSupported"].Value,
            _ => null,
        };
    }

    /// <summary>
    /// Why the control of the music server that is not connected keeps the music from playing
    /// </summary>
    /// <param name="texts">The texts</param>
    /// <param name="control">The state of the control</param>
    /// <returns>The text, as «The music server rejected the credentials»</returns>
    public static string Cause(this IStringLocalizer texts, ControlState control) =>
        texts[control == ControlState.None ? "server.noControl" : "control.state." + SnakeCaseEnumConverter<ControlState>.Name(control)];

    #endregion
}
