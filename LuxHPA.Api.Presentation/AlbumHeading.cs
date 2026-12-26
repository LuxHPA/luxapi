// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Globalization;

namespace LuxHPA.Api.Presentation;

/// <summary>
/// The data of an album beside its cover, each only when the music server has it
/// </summary>
/// <param name="Year">The year of release</param>
/// <param name="Tracks">The count of the tracks, as «12 tracks»</param>
/// <param name="Duration">The duration of the whole album</param>
/// <param name="Format">The format of the tracks</param>
public sealed record AlbumHeading(string? Year, string? Tracks, string? Duration, string? Format)
{
    #region Public methods

    /// <summary>
    /// The data in the information of an album
    /// </summary>
    /// <param name="info">The information</param>
    /// <param name="formats">The labels of numbers</param>
    /// <param name="withCodec">The format starts with the codec</param>
    /// <returns>The data</returns>
    public static AlbumHeading Of(AlbumInfo info, Formats formats, bool withCodec = true)
    {
        string format = formats.AlbumLabel(info.Codec, info.SampleRate, info.BitDepth, info.MixedFormats, withCodec);

        return new AlbumHeading(
            info.Year?.ToString(CultureInfo.CurrentCulture),
            info.Tracks is int tracks ? formats.TracksLabel(tracks) : null,
            info.Duration is double duration ? Formats.TrackTimeLabel(duration) : null,
            string.IsNullOrEmpty(format) ? null : format);
    }

    #endregion
}
