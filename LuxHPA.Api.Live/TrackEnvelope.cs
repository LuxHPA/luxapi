// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxHPA.Api.Live;

/// <summary>
/// The envelope of the current track, as LuxDSP measured it so far: the levels of each channel along the whole track,
/// one point every <paramref name="Step"/>, 0 where a level is not known
/// </summary>
/// <param name="Left">The levels of the left channel</param>
/// <param name="Right">The levels of the right channel</param>
/// <param name="Step">The length of a point, as a share of the track</param>
public sealed record TrackEnvelope(byte[] Left, byte[] Right, double Step);

/// <summary>
/// Decodes the envelope of a track, once for each <see cref="Waveform"/>
/// </summary>
public sealed class EnvelopeDecoder
{
    #region Fields

    /// <summary>
    /// The waveform <see cref="_envelope"/> is decoded from
    /// </summary>
    private Waveform? _waveform;

    /// <summary>
    /// The envelope decoded last
    /// </summary>
    private TrackEnvelope? _envelope;

    #endregion

    #region Public methods

    /// <summary>
    /// The envelope of the current track
    /// </summary>
    /// <param name="snapshot">The state of the player; <see langword="null"/> for none</param>
    /// <returns>The envelope, the same object for the same waveform; <see langword="null"/> for a track without a
    /// duration or while LuxDSP measures none</returns>
    public TrackEnvelope? Decode(PlayerSnapshot? snapshot) => this.Decode(snapshot?.Waveform, snapshot?.NowPlaying?.Duration ?? 0);

    /// <summary>
    /// The envelope of a waveform
    /// </summary>
    /// <param name="waveform">The waveform; <see langword="null"/> for none</param>
    /// <param name="length">The length of the track, in seconds</param>
    /// <returns>The envelope, the same object for the same waveform; <see langword="null"/> without a waveform or a
    /// length</returns>
    public TrackEnvelope? Decode(Waveform? waveform, double length)
    {
        if (waveform is null || length <= 0)
            return null;
        if (!ReferenceEquals(waveform, this._waveform))
        {
            this._waveform = waveform;
            this._envelope = new TrackEnvelope(Convert.FromBase64String(waveform.Left), Convert.FromBase64String(waveform.Right), waveform.Step / length);
        }
        return this._envelope;
    }

    #endregion
}
