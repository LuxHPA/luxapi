// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Json;
using Microsoft.Extensions.Localization;
using System.Globalization;
using System.Text.RegularExpressions;

namespace LuxHPA.Api.Presentation;

/// <summary>
/// Rates, sample formats, numbers and times as the interfaces show them, in the language and with the culture in use
/// </summary>
public sealed partial class Formats
{
    #region Constants

    /// <summary>
    /// The level of silence in dB
    /// </summary>
    internal const string SILENCE = "−∞ dB";

    #endregion

    #region Static fields

    /// <summary>
    /// The DSD names of the DSD bit rates
    /// </summary>
    private static readonly Dictionary<uint, string> s_dsdNames = new Dictionary<uint, string>
    {
        [2_822_400] = "DSD64",
        [5_644_800] = "DSD128",
        [11_289_600] = "DSD256",
        [22_579_200] = "DSD512",
        [45_158_400] = "DSD1024",
    };

    /// <summary>
    /// The PCM rates of the 44.1 and 48 kHz families, from the lowest: a set of rates that holds every one of them
    /// between its lowest and its highest is written as a range
    /// </summary>
    private static readonly uint[] s_familyRates = [44_100, 48_000, 88_200, 96_000, 176_400, 192_000, 352_800, 384_000, 705_600, 768_000];

    /// <summary>
    /// The units of the compact notation with their texts, from the smallest
    /// </summary>
    private static readonly CompactUnit[] s_compactUnits =
    [
        new CompactUnit(1e3m, "formats.compact.thousands"),
        new CompactUnit(1e6m, "formats.compact.millions"),
        new CompactUnit(1e9m, "formats.compact.billions"),
        new CompactUnit(1e12m, "formats.compact.trillions"),
    ];

    /// <summary>
    /// The CLDR minimum grouping digits of the languages whose value is not 1: how many digits the integer part needs
    /// beyond the first group before it is grouped, so that Italian writes <c>1024</c> but <c>10.240</c>
    /// </summary>
    private static readonly Dictionary<string, int> s_minimumGroupingDigits = new Dictionary<string, int> { ["it"] = 2 };

    #endregion

    #region Fields

    /// <summary>
    /// The texts of the formats
    /// </summary>
    private readonly IStringLocalizer<PresentationTexts> _localizer;

    #endregion

    #region Constructor

    /// <summary>
    /// Builds the formats
    /// </summary>
    /// <param name="localizer">The texts of the formats</param>
    public Formats(IStringLocalizer<PresentationTexts> localizer)
    {
        this._localizer = localizer;
    }

    #endregion

    #region Public methods

    /// <summary>
    /// The name of a SoX resampler quality, or the value itself when it has none
    /// </summary>
    /// <param name="quality">The quality as the server names it, as <c>very_high</c></param>
    /// <returns>The label</returns>
    public string ResamplerQualityLabel(string quality) => this._localizer.Labelled("formats.resamplerQuality.", quality);

    /// <summary>
    /// The name of a SoX resampler filter phase, or the value itself when it has none
    /// </summary>
    /// <param name="phase">The phase as the server names it, as <c>linear</c></param>
    /// <returns>The label</returns>
    public string ResamplerPhaseLabel(string phase) => this._localizer.Labelled("formats.resamplerPhase.", phase);

    /// <summary>
    /// The name of a Vulkan profile, or its name on the wire when it has no label
    /// </summary>
    /// <param name="profile">The profile</param>
    /// <returns>The label</returns>
    public string VulkanProfileLabel(VulkanProfile profile) =>
        this._localizer.Labelled("settings.vulkanProfiles.", SnakeCaseEnumConverter<VulkanProfile>.Name(profile));

    /// <summary>
    /// The output backend of a player as the interface shows it
    /// </summary>
    /// <param name="backend">The backend</param>
    /// <returns>The label</returns>
    public string BackendLabel(OutputBackend backend) => backend.Kind == OutputBackendKind.External
        ? this._localizer["formats.externalBackend", backend.Provider ?? string.Empty]
        : backend.Kind.ToString().ToLowerInvariant();

    /// <summary>
    /// A number in the language in use, with at most <paramref name="digits"/> decimals and group separators from the
    /// minimum grouping digits of the language
    /// </summary>
    /// <param name="value">The number</param>
    /// <param name="digits">The most decimals shown</param>
    /// <returns>The label</returns>
    public string NumberLabel(double value, int digits = 0) => Grouped(value, digits, 1);

    /// <summary>
    /// The name of a DSD bit rate, such as DSD64
    /// </summary>
    /// <param name="hz">The bit rate per channel</param>
    /// <returns>The name; null for another rate</returns>
    public static string? DsdName(uint hz) => s_dsdNames.GetValueOrDefault(hz);

    /// <summary>
    /// A PCM rate in kHz, or the DSD name of a DSD bit rate
    /// </summary>
    /// <param name="hz">The rate</param>
    /// <returns>The label</returns>
    public string RateLabel(uint hz) => DsdName(hz) ?? this._localizer["formats.kilohertz", Grouped(hz / 1000.0, 3, 1)];

    /// <summary>
    /// A set of PCM rates: a range when it holds every rate of both families between its ends, a list otherwise, in kHz
    /// </summary>
    /// <param name="rates">The rates</param>
    /// <returns>The label, as <c>44.1–768 kHz</c> or <c>44.1 · 48 · 96 kHz</c>; a dash without rates</returns>
    public string RateListLabel(IEnumerable<uint> rates)
    {
        List<uint> sorted = rates.Distinct().Order().ToList();
        if (sorted.Count == 0)
            return "—";
        if (sorted.Count == 1)
            return this.RateLabel(sorted[0]);

        uint highest = sorted[sorted.Count - 1];
        int first = Array.IndexOf(s_familyRates, sorted[0]);
        int last = Array.IndexOf(s_familyRates, highest);
        bool range = sorted.Count > 2 && first >= 0 && last >= 0 && last - first + 1 == sorted.Count && sorted.SequenceEqual(s_familyRates.Skip(first).Take(sorted.Count));
        string numbers;
        if (range)
        {
            numbers = $"{Grouped(sorted[0] / 1000.0, 3, 1)}–{Grouped(highest / 1000.0, 3, 1)}";
        }
        else
        {
            numbers = string.Join(" · ", sorted.Select(rate => Grouped(rate / 1000.0, 3, 1)));
        }
        return this._localizer["formats.kilohertz", numbers];
    }

    /// <summary>
    /// A stream in the short notation of audio players: <c>PCM 96 kHz 24-bit</c>, <c>DSD128</c>,
    /// <c>Opus 48 kHz · 192 kbps</c>; the channels only when they are not two
    /// </summary>
    /// <param name="format">The format</param>
    /// <returns>The label</returns>
    public string StreamLabel(StepFormat format)
    {
        string label;
        ushort channels;
        switch (format)
        {
            case StepFormat.Dsd dsd:
                label = this.RateLabel(dsd.BitRateHz);
                channels = dsd.Channels;
                break;
            case StepFormat.Pcm pcm:
                string depth;
                if (pcm.SampleType == PcmSampleType.Float)
                {
                    depth = this._localizer["formats.depthFloat", pcm.Bits];
                }
                else if (pcm.Bits != 0)
                {
                    depth = this._localizer["formats.depth", pcm.Bits];
                }
                else
                {
                    depth = this._localizer["formats.integer"];
                }
                label = $"PCM {this.RateLabel(pcm.SampleRateHz)} {depth}";
                channels = pcm.Channels;
                break;
            case StepFormat.Opus opus:
                label = $"Opus {this.RateLabel(opus.SampleRateHz)} · {this._localizer["formats.kbps", opus.BitrateKbps]}";
                channels = opus.Channels;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(format));
        }
        return channels == 2 ? label : $"{label} {this._localizer["formats.channelCount", channels]}";
    }

    /// <summary>
    /// The format of a source in the shortest notation: the container, then the bits and the rate in kHz, as
    /// «FLAC 24/96», only the rate without the bits, as «FLAC 96», or the container and the DSD rate, as «DSF · DSD64»;
    /// without a container, only the rest
    /// </summary>
    /// <param name="container">The container, as FLAC; empty when unknown</param>
    /// <param name="rateHz">The sample rate, or the bit rate per channel of DSD</param>
    /// <param name="bits">The bits of a PCM sample; 0 when unknown</param>
    /// <param name="dsd">Whether the source is DSD</param>
    /// <returns>The label</returns>
    public string SourceLabel(string container, uint rateHz, int bits, bool dsd)
    {
        if (dsd)
            return JoinedParts(container, this.RateLabel(rateHz));

        string quality = this.NumberLabel(rateHz / 1000.0, 1);
        if (bits > 0)
            quality = $"{bits}/{quality}";
        return string.IsNullOrEmpty(container) ? quality : $"{container} {quality}";
    }

    /// <summary>
    /// The format of a step of the signal path in the shortest notation, as «PCM 32/384», or its name alone for Opus
    /// </summary>
    /// <param name="container">The container or the kind of the signal; empty for the format alone</param>
    /// <param name="format">The format</param>
    /// <returns>The label</returns>
    public string SourceLabel(string container, StepFormat format) => format switch
    {
        StepFormat.Dsd dsd => this.SourceLabel(container, dsd.BitRateHz, 0, true),
        StepFormat.Pcm pcm => this.SourceLabel(container, pcm.SampleRateHz, pcm.Bits, false),
        _ => container,
    };

    /// <summary>
    /// The format of an album as <see cref="SourceLabel(string, uint, int, bool)"/> writes it, as «FLAC 24/96» or «DSF · DSD64», DSD by its
    /// rate, or without the codec, as «24/96» or «DSD64», where the room is short; mixed formats for an album whose
    /// tracks differ
    /// </summary>
    /// <param name="codec">The codec of the tracks; null when unknown</param>
    /// <param name="rateHz">The sample rate; null when unknown</param>
    /// <param name="bits">The bits per sample; null when unknown</param>
    /// <param name="mixed">The tracks have different formats</param>
    /// <param name="withCodec">The codec comes before the rate</param>
    /// <returns>The format; empty when the music server tells none</returns>
    public string AlbumLabel(string? codec, int? rateHz, int? bits, bool mixed, bool withCodec = true)
    {
        if (mixed)
            return this._localizer["formats.mixedFormats"];
        if (rateHz is int rate)
            return this.SourceLabel(withCodec ? codec ?? string.Empty : string.Empty, (uint)rate, bits ?? 0, DsdName((uint)rate) is not null);
        return codec ?? string.Empty;
    }

    /// <summary>
    /// The format beside the name of an album in a list, where there is room for one: an album of mixed formats has none
    /// there, and its details tell them
    /// </summary>
    /// <param name="album">The album</param>
    /// <returns>The format; null for none</returns>
    public string? AlbumLabel(Album album) => this.ListedAlbumLabel(album.Codec, album.SampleRate, album.BitDepth, album.MixedFormats);

    /// <inheritdoc cref="AlbumLabel(Album)"/>
    public string? AlbumLabel(AlbumFormat album) => this.ListedAlbumLabel(album.Codec, album.SampleRate, album.BitDepth, album.MixedFormats);

    /// <summary>
    /// The sample type and width of a PCM format
    /// </summary>
    /// <param name="format">The format</param>
    /// <returns>The label</returns>
    public string SampleLabel(AudioFormat.Pcm format)
    {
        if (format.SampleType == PcmSampleType.Float)
            return this._localizer["formats.float", format.SlotBits];
        if (format.ValidBits == format.SlotBits)
            return this._localizer["formats.bits", format.ValidBits];
        return this._localizer["formats.bitsInSlot", format.ValidBits, format.SlotBits];
    }

    /// <summary>
    /// A short local date and time of a server timestamp, or the timestamp itself when it is not one
    /// </summary>
    /// <param name="timestamp">An ISO 8601 time, or a SQLite one, which is UTC without a zone; empty for none</param>
    /// <returns>The label; <c>—</c> for none</returns>
    public string DateTimeLabel(string timestamp)
    {
        if (string.IsNullOrEmpty(timestamp))
            return "—";

        DateTimeStyles zone = timestamp.Contains('T') ? DateTimeStyles.AssumeLocal : DateTimeStyles.AssumeUniversal;
        return DateTimeOffset.TryParse(timestamp, CultureInfo.InvariantCulture, zone, out DateTimeOffset time)
            ? time.ToLocalTime().ToString(ShortDateTimePattern, CultureInfo.CurrentCulture)
            : timestamp;
    }

    /// <summary>
    /// The local time of a log line, to the millisecond, with the day and month when it is not today
    /// </summary>
    /// <param name="unixMs">The time in Unix milliseconds</param>
    /// <returns>The label</returns>
    public string LogTimeLabel(long unixMs)
    {
        DateTimeOffset time = DateTimeOffset.FromUnixTimeMilliseconds(unixMs).ToLocalTime();
        string clock = time.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);
        if (time.Date == DateTime.Today)
            return clock;

        // The day and month in the order and with the separator of the culture's short date
        string dayMonth = TwoDigits().Replace(YearPart().Replace(CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern, string.Empty), part => new string(part.Value[0], 2));
        return $"{time.ToString(dayMonth, CultureInfo.CurrentCulture)} {clock}";
    }

    /// <summary>
    /// A track time as <c>m:ss</c>, or <c>h:mm:ss</c> from one hour
    /// </summary>
    /// <param name="seconds">The time</param>
    /// <returns>The label</returns>
    public static string TrackTimeLabel(double seconds)
    {
        TimeSpan time = TimeSpan.FromSeconds(Math.Floor(Math.Max(0, seconds)));
        return time.ToString(time.TotalHours >= 1 ? @"h\:mm\:ss" : @"m\:ss", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// A value in dB with at most <paramref name="digits"/> decimals and a true minus sign: <c>−6 dB</c>
    /// </summary>
    /// <param name="db">The value</param>
    /// <param name="digits">The most decimals shown</param>
    /// <returns>The label</returns>
    public string DbLabel(double db, int digits = 1) =>
        Decibels(db, digits, this.NumberLabel(Math.Abs(db), digits));

    /// <summary>
    /// The level of a volume in dB, always with one decimal, which keeps its width while the volume moves:
    /// <c>−20.0 dB</c>
    /// </summary>
    /// <param name="db">The level; null for silence</param>
    /// <returns>The label</returns>
    public static string VolumeLabel(double? db) =>
        db is double level ? Decibels(level, 1, Math.Abs(level).ToString("0.0", CultureInfo.CurrentCulture)) : SILENCE;

    /// <summary>
    /// A running time in its two largest units: <c>2 h 05 min</c>, <c>11 min 27 s</c>
    /// </summary>
    /// <param name="time">The time</param>
    /// <returns>The label</returns>
    public string UptimeLabel(TimeSpan time)
    {
        if (time.TotalDays >= 1)
            return this._localizer["formats.uptimeDays", (int)time.TotalDays, time.Hours];
        if (time.TotalHours >= 1)
            return this._localizer["formats.uptimeHours", time.Hours, time.Minutes.ToString("00", CultureInfo.CurrentCulture)];
        if (time.TotalMinutes >= 1)
            return this._localizer["formats.uptimeMinutes", time.Minutes, time.Seconds.ToString("00", CultureInfo.CurrentCulture)];
        return this._localizer["formats.uptimeSeconds", time.Seconds];
    }

    /// <summary>
    /// The parts of a line that have a text, joined by a middle dot: <c>Mira Volante · Northern Lights</c>
    /// </summary>
    /// <param name="parts">The parts, in order; blank ones are left out</param>
    /// <returns>The line</returns>
    public static string JoinedParts(params IEnumerable<string?> parts) =>
        string.Join(" · ", parts.Where(part => !string.IsNullOrEmpty(part)));

    /// <summary>
    /// A count of tracks, as «12 tracks»
    /// </summary>
    /// <param name="count">The tracks</param>
    /// <returns>The label</returns>
    public string TracksLabel(int count) => this._localizer[count == 1 ? "formats.tracks.one" : "formats.tracks.other", count];

    /// <summary>
    /// The count of the tracks of a playlist
    /// </summary>
    /// <param name="playlist">The playlist</param>
    /// <returns>The label; null when the music server does not tell the count</returns>
    public string? TracksLabel(Playlist playlist) => playlist.TrackCount is int count ? this.TracksLabel(count) : null;

    /// <summary>
    /// What a player of the music server does, in words
    /// </summary>
    /// <param name="state">The state of the player; null for a player the music server does not list</param>
    /// <returns>The label</returns>
    public string PlayStateLabel(PlayState? state) => this._localizer[state switch
    {
        PlayState.Playing or PlayState.Loading => "status.playing",
        PlayState.Paused => "status.paused",
        _ => "status.idle",
    }];

    /// <summary>
    /// A count in the short compact notation of the language in use, at three significant digits: <c>1.23K</c>,
    /// <c>12,3 Mln</c>
    /// </summary>
    /// <param name="value">The count</param>
    /// <returns>The label</returns>
    public string CompactNumberLabel(ulong value)
    {
        decimal rounded = value;
        int digits = value.ToString(CultureInfo.InvariantCulture).Length;
        if (digits > 3)
        {
            decimal step = (decimal)Math.Pow(10, digits - 3);
            rounded = Math.Round(rounded / step, MidpointRounding.AwayFromZero) * step;
        }

        // The largest unit the count reaches, from the units sorted from the smallest
        CompactUnit? unit = null;
        foreach (CompactUnit candidate in s_compactUnits)
        {
            if (rounded >= candidate.Size)
                unit = candidate;
        }
        if (unit is null)
            return rounded.ToString(CultureInfo.CurrentCulture);

        // As in the compact notation of the browsers, the digits group from at least two digits beyond the first group
        return this._localizer[unit.Key, Grouped((double)(rounded / unit.Size), 2, 2)];
    }

    #endregion

    #region Private methods

    /// <summary>
    /// The format of an album in a list
    /// </summary>
    /// <param name="codec">The codec of the tracks; null when unknown</param>
    /// <param name="rateHz">The sample rate; null when unknown</param>
    /// <param name="bits">The bits per sample; null when unknown</param>
    /// <param name="mixed">The tracks have different formats</param>
    /// <returns>The format; null for none</returns>
    private string? ListedAlbumLabel(string? codec, int? rateHz, int? bits, bool mixed) =>
        !mixed && this.AlbumLabel(codec, rateHz, bits, false, false) is { Length: > 0 } format ? format : null;

    /// <summary>
    /// A level in dB with a true minus sign, which a level that rounds to zero goes without
    /// </summary>
    /// <param name="db">The level</param>
    /// <param name="digits">The decimals the level is rounded to</param>
    /// <param name="number">The level without its sign, as a text</param>
    /// <returns>The label</returns>
    private static string Decibels(double db, int digits, string number) =>
        (Math.Round(db, digits, MidpointRounding.AwayFromZero) < 0 ? "−" : string.Empty) + number + " dB";

    /// <summary>
    /// A number in the culture in use with at most <paramref name="digits"/> decimals, grouped when its rounded integer
    /// part has more digits than the first group plus the minimum grouping digits of the language, or
    /// <paramref name="leastMinimum"/> when that is greater
    /// </summary>
    /// <param name="value">The number</param>
    /// <param name="digits">The most decimals shown</param>
    /// <param name="leastMinimum">The least minimum grouping digits</param>
    /// <returns>The text of the number</returns>
    private static string Grouped(double value, int digits, int leastMinimum)
    {
        CultureInfo culture = CultureInfo.CurrentCulture;
        int minimum = Math.Max(leastMinimum, s_minimumGroupingDigits.GetValueOrDefault(culture.TwoLetterISOLanguageName, 1));
        bool grouped = Math.Round(Math.Abs(value), digits, MidpointRounding.AwayFromZero) >= Math.Pow(10, culture.NumberFormat.NumberGroupSizes[0] + minimum - 1);
        return value.ToString((grouped ? "#,0" : "0") + (digits == 0 ? string.Empty : "." + new string('#', digits)), culture);
    }

    /// <summary>
    /// The year of a date pattern with the separators around it
    /// </summary>
    /// <returns>The expression</returns>
    [GeneratedRegex("[^dM]*y+[^dM]*")]
    private static partial Regex YearPart();

    /// <summary>
    /// The day or the month of a date pattern
    /// </summary>
    /// <returns>The expression</returns>
    [GeneratedRegex("d+|M+")]
    private static partial Regex TwoDigits();

    #endregion

    #region Properties

    /// <summary>
    /// The short date with a two-digit year and the short time of the culture in use, as <c>12/5/26, 1:01 AM</c> and
    /// <c>05/12/26, 01:01</c>
    /// </summary>
    private static string ShortDateTimePattern
    {
        get
        {
            DateTimeFormatInfo format = CultureInfo.CurrentCulture.DateTimeFormat;
            return $"{format.ShortDatePattern.Replace("yyyy", "yy")}, {format.ShortTimePattern}";
        }
    }

    #endregion

    #region Nested classes

    /// <summary>
    /// A unit of the compact notation
    /// </summary>
    /// <param name="Size">The count the unit stands for</param>
    /// <param name="Key">The key of its text, which takes the count in the unit</param>
    private sealed record CompactUnit(decimal Size, string Key);

    #endregion
}
