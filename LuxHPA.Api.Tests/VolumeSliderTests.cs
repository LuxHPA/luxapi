// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Presentation;

namespace LuxHPA.Api.Tests;

/// <summary>
/// The control of a volume and the gestures on its slider
/// </summary>
public sealed class VolumeSliderTests
{
    #region Static fields

    /// <summary>
    /// Silence and four levels
    /// </summary>
    private static readonly List<double?> s_scale = [null, -60, -40, -20, 0];

    #endregion

    #region Public methods

    /// <summary>
    /// Each kind of volume has its control
    /// </summary>
    [Fact]
    public void EachVolumeHasItsControl()
    {
        Assert.Equal(VolumeOffer.None, Shown(null).Offer);
        Assert.Equal(VolumeOffer.None, Shown(new PlayerVolume(VolumeKind.Fixed, null, null, false)).Offer);
        Assert.Equal(VolumeOffer.Steps, Shown(new PlayerVolume(VolumeKind.Incremental, null, null, false)).Offer);
        Assert.Equal(VolumeOffer.Mute, Shown(new PlayerVolume(VolumeKind.Incremental, -20, null, false)).Offer);
        Assert.Equal(VolumeOffer.Mute, Shown(new PlayerVolume(VolumeKind.Absolute, 0, [0], false)).Offer);
        Assert.Equal(VolumeOffer.Slider, Shown(Volume(-40)).Offer);
    }

    /// <summary>
    /// The slider follows the volume, silence at its lowest position, where a level outside the scale stands too
    /// </summary>
    /// <param name="level">The level of the volume</param>
    /// <param name="position">The position of the slider</param>
    [Theory]
    [InlineData(null, 0)]
    [InlineData(-40.0, 2)]
    [InlineData(0.0, 4)]
    [InlineData(-39.0, 0)]
    public void TheSliderFollowsTheVolume(double? level, double position)
    {
        VolumeSlider slider = Shown(Volume(level));

        Assert.Equal((position, 4, level), (slider.Position, slider.Maximum, slider.Level));
    }

    /// <summary>
    /// The slider held stays under the finger while the volume moves on the same scale, and follows it again once the
    /// level is set
    /// </summary>
    [Fact]
    public void TheSliderHeldStaysUntilItsLevelIsSet()
    {
        VolumeSlider slider = Shown(Volume(-60));
        IReadOnlyList<double?> levels = slider.Levels;

        Assert.True(slider.Hold(levels, 2.6));
        slider.Show(Volume(0));
        Assert.Equal((2.6, -20.0), (slider.Position, slider.Level));

        slider.Settle(levels, 2.6);
        Assert.Equal((4.0, 0.0), (slider.Position, slider.Level));
    }

    /// <summary>
    /// A gesture that starts while the level of the one before is being set keeps the slider
    /// </summary>
    [Fact]
    public void ALaterGestureKeepsTheSlider()
    {
        VolumeSlider slider = Shown(Volume(-60));

        slider.Hold(slider.Levels, 2);
        slider.Hold(slider.Levels, 3);
        slider.Settle(slider.Levels, 2);

        Assert.Equal(3, slider.Position);
    }

    /// <summary>
    /// A gesture is dropped once the volume has another scale, shorter or longer, or no slider for a moment
    /// </summary>
    /// <param name="levels">The levels of the other scale</param>
    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(101)]
    [InlineData(1)]
    public void AnotherScaleDropsTheGesture(int levels)
    {
        VolumeSlider slider = Shown(Volume(-60));
        IReadOnlyList<double?> held = slider.Levels;
        slider.Hold(held, 3);

        slider.Show(new PlayerVolume(VolumeKind.Absolute, -100, [.. Enumerable.Range(0, levels).Select(level => (double?)(level - 100))], false));
        Assert.Equal((0.0, -100.0), (slider.Position, slider.Level));
        Assert.False(slider.Hold(held, 4));
        Assert.Equal((0.0, -100.0), (slider.Position, slider.Level));

        slider.Show(Volume(-60));
        Assert.False(slider.Hold(held, 4));
        Assert.Equal(-60, slider.Level);
    }

    /// <summary>
    /// A gesture is dropped once the volume belongs to another player or output, also with the same levels
    /// </summary>
    [Fact]
    public void AnotherOwnerDropsTheGesture()
    {
        VolumeSlider slider = new VolumeSlider();
        slider.Show(Volume(-60), "speaker");
        IReadOnlyList<double?> held = slider.Levels;
        slider.Hold(held, 3);

        slider.Show(Volume(null), "headphones");

        Assert.False(slider.Hold(held, 4));
        Assert.Equal((0.0, null), (slider.Position, slider.Level));
    }

    /// <summary>
    /// The end of a gesture dropped lets go nothing of the gesture on the levels of now
    /// </summary>
    [Fact]
    public void TheEndOfADroppedGestureLeavesTheOneOfNow()
    {
        VolumeSlider slider = new VolumeSlider();
        slider.Show(Volume(-60), "speaker");
        IReadOnlyList<double?> held = slider.Levels;
        slider.Hold(held, 1);
        slider.Show(Volume(null), "headphones");
        slider.Hold(slider.Levels, 1);

        slider.Settle(held, 1);

        Assert.Equal(1, slider.Position);
    }

    #endregion

    #region Private methods

    /// <summary>
    /// A volume on <see cref="s_scale"/>, whose levels arrive in a list of their own each time
    /// </summary>
    /// <param name="level">The level</param>
    /// <returns>The volume</returns>
    private static PlayerVolume Volume(double? level) => new PlayerVolume(VolumeKind.Absolute, level, [.. s_scale], false);

    /// <summary>
    /// The control of a volume
    /// </summary>
    /// <param name="volume">The volume</param>
    /// <returns>The control</returns>
    private static VolumeSlider Shown(PlayerVolume? volume)
    {
        VolumeSlider slider = new VolumeSlider();

        slider.Show(volume);
        return slider;
    }

    #endregion
}
