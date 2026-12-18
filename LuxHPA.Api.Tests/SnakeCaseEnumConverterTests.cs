// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Json;
using System.Text.Json;

namespace LuxHPA.Api.Tests;

/// <summary>
/// Pins the JSON names written and read by <see cref="SnakeCaseEnumConverter{T}"/>
/// </summary>
public sealed class SnakeCaseEnumConverterTests
{
    #region Constants

    /// <summary>
    /// The list of the members of <see cref="Quality"/> in the messages of a refused value
    /// </summary>
    private const string QUALITY_NAMES = "`quick`, `low`, `medium`, `generic`, `high`, `extreme`, `very_high`, `ultra`, `float`, `dd`";

    #endregion

    #region Public methods

    /// <summary>
    /// A member is written as its snake_case name, or as the name its attribute gives
    /// </summary>
    [Fact]
    public void WritesNames()
    {
        Assert.Equal("{\"quality\":\"dd\",\"phase\":\"linear\"}", JsonSerializer.Serialize(new Resampler(Quality.DoubleDouble, Phase.Linear), ApiJsonContext.Default.Resampler));
        Assert.Equal("{\"quality\":\"very_high\",\"phase\":\"minimum\"}", JsonSerializer.Serialize(new Resampler(Quality.VeryHigh, Phase.Minimum), ApiJsonContext.Default.Resampler));
        Assert.Equal("{\"kind\":\"vulkan\",\"profile\":\"precise\"}", JsonSerializer.Serialize<EngineBackend>(new EngineBackend.Vulkan(VulkanProfile.Precise), ApiJsonContext.Default.EngineBackend));
    }

    /// <summary>
    /// <see cref="SnakeCaseEnumConverter{T}.Name"/> gives the JSON name
    /// </summary>
    [Fact]
    public void NamesMembers()
    {
        Assert.Equal("shibata-A0", SnakeCaseEnumConverter<ShapingFilter>.Name(ShapingFilter.ShibataA0));
        Assert.Equal("very_high", SnakeCaseEnumConverter<Quality>.Name(Quality.VeryHigh));
        Assert.Equal("s16_le", SnakeCaseEnumConverter<DeviceSample>.Name(DeviceSample.S16Le));
    }

    /// <summary>
    /// The exact names read back as their members
    /// </summary>
    [Fact]
    public void ReadsNames()
    {
        Assert.Equal(new Resampler(Quality.VeryHigh, Phase.Linear), JsonSerializer.Deserialize("{\"quality\":\"very_high\",\"phase\":\"linear\"}", ApiJsonContext.Default.Resampler));
        Assert.Equal(new Resampler(Quality.DoubleDouble, Phase.Linear), JsonSerializer.Deserialize("{\"quality\":\"dd\",\"phase\":\"linear\"}", ApiJsonContext.Default.Resampler));
        Assert.Equal(new EngineBackend.Vulkan(VulkanProfile.Reference), JsonSerializer.Deserialize("{\"kind\":\"vulkan\",\"profile\":\"reference\"}", ApiJsonContext.Default.EngineBackend));
    }

    /// <summary>
    /// <see cref="SnakeCaseEnumConverter{T}.TryParse"/> takes the JSON names a query string gives, and only them
    /// </summary>
    [Fact]
    public void ParsesQueryNames()
    {
        Assert.True(SnakeCaseEnumConverter<LibrarySort>.TryParse("most_played", out LibrarySort parsed));
        Assert.Equal(LibrarySort.MostPlayed, parsed);
        Assert.False(SnakeCaseEnumConverter<LibrarySort>.TryParse("MostPlayed", out _));
        Assert.False(SnakeCaseEnumConverter<LibrarySort>.TryParse("1", out _));
    }

    /// <summary>
    /// Another spelling is refused with the list of the names
    /// </summary>
    [Fact]
    public void RefusesUnknownName()
    {
        JsonException exception = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize("{\"quality\":\"VeryHigh\",\"phase\":\"linear\"}", ApiJsonContext.Default.Resampler));

        Assert.Equal("unknown variant `VeryHigh`, expected one of " + QUALITY_NAMES, exception.Message);
    }

    /// <summary>
    /// A number is refused with the list of the names
    /// </summary>
    [Fact]
    public void RefusesNumber()
    {
        JsonException exception = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize("{\"quality\":3,\"phase\":\"linear\"}", ApiJsonContext.Default.Resampler));

        Assert.Equal("expected one of " + QUALITY_NAMES, exception.Message);
    }

    /// <summary>
    /// The converter registered on the context refuses an unknown <see cref="VulkanProfile"/>
    /// </summary>
    [Fact]
    public void RefusesUnknownVulkanProfile()
    {
        JsonException exception = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize("{\"kind\":\"vulkan\",\"profile\":\"x\"}", ApiJsonContext.Default.EngineBackend));

        Assert.Equal("unknown variant `x`, expected one of `fast`, `precise`, `reference`", exception.Message);
    }

    #endregion
}
