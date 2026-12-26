// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Localization;
using System.Globalization;

namespace LuxHPA.Api.Presentation;

/// <summary>
/// A row of the information of an album
/// </summary>
/// <param name="Label">What it says</param>
/// <param name="Value">Its value</param>
/// <param name="Technical">The value is a measure, a format or a path, in the technical type</param>
public sealed record AlbumFact(string Label, string Value, bool Technical = false)
{
    #region Public methods

    /// <summary>
    /// The rows of the information of an album, those the music server knows
    /// </summary>
    /// <param name="info">The information</param>
    /// <param name="formats">The labels of numbers</param>
    /// <param name="texts">The texts of the application</param>
    /// <returns>The rows</returns>
    public static List<AlbumFact> Of(AlbumInfo info, Formats formats, IStringLocalizer texts)
    {
        List<AlbumFact> rows = new List<AlbumFact>();
        string format = formats.AlbumLabel(info.Codec, info.SampleRate, info.BitDepth, info.MixedFormats);

        if (info.Year is int year)
            rows.Add(new AlbumFact(texts["music.info.year"], year.ToString(CultureInfo.CurrentCulture)));
        if (info.Duration is double duration)
            rows.Add(new AlbumFact(texts["music.info.duration"], Formats.TrackTimeLabel(duration), true));
        if (info.Tracks is int tracks)
            rows.Add(new AlbumFact(texts["music.info.tracks"], formats.NumberLabel(tracks)));
        if (info.Discs is int discs && discs > 1)
            rows.Add(new AlbumFact(texts["music.info.discs"], formats.NumberLabel(discs)));
        if (!string.IsNullOrEmpty(format))
            rows.Add(new AlbumFact(texts["music.info.format"], format, true));
        if (info.Added is DateTimeOffset added)
            rows.Add(new AlbumFact(texts["music.info.added"], added.ToLocalTime().ToString("d", CultureInfo.CurrentCulture)));
        if (!string.IsNullOrEmpty(info.Path))
            rows.Add(new AlbumFact(texts["music.info.path"], info.Path, true));
        if (info.DynamicRange is double range)
            rows.Add(new AlbumFact(texts["music.info.dynamicRange"], formats.NumberLabel(range)));
        return rows;
    }

    #endregion
}
