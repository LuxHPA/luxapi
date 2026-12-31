// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxHPA.Api.Presentation;

/// <summary>
/// The control a volume is moved with
/// </summary>
public enum VolumeOffer
{
    /// <summary>
    /// None, for a fixed volume
    /// </summary>
    None,

    /// <summary>
    /// The mute alone
    /// </summary>
    Mute,

    /// <summary>
    /// − and + with the mute, for a volume that goes by steps and tells no level
    /// </summary>
    Steps,

    /// <summary>
    /// A slider over the levels, with the mute
    /// </summary>
    Slider,
}

/// <summary>
/// The control of a volume, and the position the user holds its slider at. A gesture belongs to the
/// <see cref="Levels"/> it started on: once the volume has other levels or belongs to another player or output, the
/// positions of that gesture are of the past and set nothing
/// </summary>
public sealed class VolumeSlider
{
    #region Fields

    /// <summary>
    /// The volume shown
    /// </summary>
    private PlayerVolume? _volume;

    /// <summary>
    /// What <see cref="_volume"/> belongs to
    /// </summary>
    private object? _owner;

    /// <summary>
    /// The position the user holds the slider at; <see langword="null"/> while it follows the volume
    /// </summary>
    private double? _held;

    #endregion

    #region Public methods

    /// <summary>
    /// Shows a volume. A slider held stays where it is while the levels and the owner are the same; otherwise it is
    /// let go
    /// </summary>
    /// <param name="volume">The volume; <see langword="null"/> for none</param>
    /// <param name="owner">What the volume belongs to, compared by equality, for a control that shows
    /// several in turn</param>
    public void Show(PlayerVolume? volume, object? owner = null)
    {
        List<double?> levels = volume is { Kind: VolumeKind.Absolute, Scale: { Count: > 1 } scale } ? scale : [];

        if (!Equals(owner, this._owner) || !levels.SequenceEqual(this.Levels))
        {
            this.Levels = [.. levels];
            this._held = null;
        }
        this._volume = volume;
        this._owner = owner;
    }

    /// <summary>
    /// Holds the slider at a position, until <see cref="Settle"/>
    /// </summary>
    /// <param name="levels">The <see cref="Levels"/> the gesture started on</param>
    /// <param name="position">The position</param>
    /// <returns>Whether the slider is held; false for a gesture on levels of the past</returns>
    public bool Hold(IReadOnlyList<double?> levels, double position)
    {
        if (!ReferenceEquals(levels, this.Levels))
            return false;
        this._held = position;
        return true;
    }

    /// <summary>
    /// Lets the slider follow the volume again, once the level of a gesture is set; a later gesture keeps it held
    /// </summary>
    /// <param name="levels">The <see cref="Levels"/> the gesture started on</param>
    /// <param name="position">The position the gesture ended at</param>
    public void Settle(IReadOnlyList<double?> levels, double position)
    {
        if (ReferenceEquals(levels, this.Levels) && this._held == position)
            this._held = null;
    }

    /// <summary>
    /// The level at a position of the slider
    /// </summary>
    /// <param name="position">The position</param>
    /// <returns>The level; <see langword="null"/> is silence</returns>
    public double? LevelAt(double position) => this.Levels[(int)Math.Round(position)];

    #endregion

    #region Properties

    /// <summary>
    /// The levels of the slider, from the lowest position to the highest; none without a slider. The list is another
    /// instance once the levels or the owner of the volume are others, and so tells the gestures of the past
    /// </summary>
    public IReadOnlyList<double?> Levels { get; private set; } = [];

    /// <summary>
    /// The control the volume is moved with
    /// </summary>
    public VolumeOffer Offer => this._volume switch
    {
        null or { Kind: VolumeKind.Fixed } => VolumeOffer.None,
        { Kind: VolumeKind.Incremental, Value: null } => VolumeOffer.Steps,
        _ => this.Levels.Count > 0 ? VolumeOffer.Slider : VolumeOffer.Mute,
    };

    /// <summary>
    /// The position of the slider: where the user holds it, otherwise the one of the volume, the lowest for a level
    /// outside the scale
    /// </summary>
    public double Position => this._held ?? Math.Max(0, this._volume?.Scale?.IndexOf(this._volume.Value) ?? 0);

    /// <summary>
    /// The highest position of the slider
    /// </summary>
    public int Maximum => this.Levels.Count - 1;

    /// <summary>
    /// The level shown: the one the user holds the slider at, otherwise the one of the volume
    /// </summary>
    public double? Level => this._held is double position ? this.LevelAt(position) : this._volume?.Value;

    #endregion
}
