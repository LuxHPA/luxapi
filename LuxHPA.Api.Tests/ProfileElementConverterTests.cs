// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Json;
using System.Text.Json;

namespace LuxHPA.Api.Tests;

/// <summary>
/// Pins the JSON of the profile elements written and read by <see cref="ProfileElementConverter"/> and
/// <see cref="ChannelsConverter"/>
/// </summary>
public sealed class ProfileElementConverterTests
{
    #region Public methods

    /// <summary>
    /// Each kind is written as one object: the common fields, the type, then the fields of the kind
    /// </summary>
    [Fact]
    public void WritesEveryKind()
    {
        Assert.Equal("{\"id\":\"e\",\"name\":\"n\",\"bypass\":false,\"type\":\"eq\",\"channels\":\"all\",\"shape\":\"low_shelf\",\"frequency_hz\":100.0,\"q\":0.7,\"gain_db\":3.0}", JsonSerializer.Serialize(new EqElement("e", "n", false, new Channels(null), EqShape.LowShelf, 100, 0.7, 3), ApiJsonContext.Default.ProfileElement));
        Assert.Equal("{\"id\":\"e\",\"name\":\"n\",\"bypass\":false,\"type\":\"eq\",\"channels\":\"all\",\"shape\":\"peak\",\"frequency_hz\":100.0,\"q\":0.7}", JsonSerializer.Serialize(new EqElement("e", "n", false, new Channels(null), EqShape.Peak, 100, 0.7), ApiJsonContext.Default.ProfileElement));
        Assert.Equal("{\"id\":\"f\",\"name\":\"n\",\"bypass\":true,\"type\":\"fir\",\"impulse_id\":\"imp\"}", JsonSerializer.Serialize(new FirElement("f", "n", true, "imp"), ApiJsonContext.Default.ProfileElement));
        Assert.Equal("{\"id\":\"g\",\"name\":\"n\",\"bypass\":false,\"type\":\"gain\",\"channels\":[1],\"gain_db\":2.0}", JsonSerializer.Serialize(new GainElement("g", "n", false, new Channels([1]), 2), ApiJsonContext.Default.ProfileElement));
        Assert.Equal("{\"id\":\"d\",\"name\":\"n\",\"bypass\":false,\"type\":\"delay\",\"channels\":\"all\",\"delay_ms\":1.25}", JsonSerializer.Serialize(new DelayElement("d", "n", false, new Channels(null), 1.25), ApiJsonContext.Default.ProfileElement));
        Assert.Equal("{\"id\":\"c\",\"name\":\"n\",\"bypass\":false,\"type\":\"crossfeed\",\"preset\":\"chu_moy\",\"cutoff_hz\":700.0,\"feed_db\":4.5}", JsonSerializer.Serialize(new CrossfeedElement("c", "n", false, CrossfeedPreset.ChuMoy, 700, 4.5), ApiJsonContext.Default.ProfileElement));
        Assert.Equal("{\"id\":\"ff\",\"name\":\"n\",\"bypass\":false,\"type\":\"firfit\",\"knots\":[{\"frequency_hz\":20.0,\"gain_db\":1.0}],\"taps\":4095}", JsonSerializer.Serialize(new FirfitElement("ff", "n", false, [new FirfitKnot(20, 1)], 4095), ApiJsonContext.Default.ProfileElement));
        Assert.Equal("{\"id\":\"b\",\"name\":\"n\",\"bypass\":false,\"type\":\"biquad\",\"channels\":\"all\",\"b0\":1.0,\"b1\":0.0,\"b2\":0.0,\"a0\":1.0,\"a1\":0.0,\"a2\":0.0}", JsonSerializer.Serialize(new BiquadElement("b", "n", false, new Channels(null), 1, 0, 0, 1, 0, 0), ApiJsonContext.Default.ProfileElement));
    }

    /// <summary>
    /// Each kind written reads back as the same element
    /// </summary>
    [Fact]
    public void RoundTripsEveryKind()
    {
        ProfileElement[] elements =
        [
            new EqElement("e", "n", false, new Channels(null), EqShape.LowShelf, 100, 0.7, 3),
            new FirElement("f", "n", true, "imp"),
            new GainElement("g", "n", false, new Channels(null), 2),
            new DelayElement("d", "n", false, new Channels(null), 1.25),
            new CrossfeedElement("c", "n", false, CrossfeedPreset.ChuMoy, 700, 4.5),
            new BiquadElement("b", "n", false, new Channels(null), 1, 0, 0, 1, 0, 0),
        ];
        foreach (ProfileElement element in elements)
            Assert.Equal(element, JsonSerializer.Deserialize(JsonSerializer.Serialize(element, ApiJsonContext.Default.ProfileElement), ApiJsonContext.Default.ProfileElement));
    }

    /// <summary>
    /// A curve exported before it had its taps reads with the default
    /// </summary>
    [Fact]
    public void ReadsACurveWithoutTaps()
    {
        ProfileElement? element = JsonSerializer.Deserialize("{\"id\":\"a\",\"name\":\"b\",\"bypass\":false,\"type\":\"firfit\",\"knots\":[{\"frequency_hz\":20.0,\"gain_db\":1.0}]}", ApiJsonContext.Default.ProfileElement);
        Assert.Equal(2047u, Assert.IsType<FirfitElement>(element).Taps);
    }

    /// <summary>
    /// The fields are read in any order, and of a field given twice the last one counts
    /// </summary>
    [Fact]
    public void ReadsFieldsInAnyOrder()
    {
        Assert.Equal(new FirElement("a", "b", false, "i"), JsonSerializer.Deserialize("{\"type\":\"fir\",\"impulse_id\":\"i\",\"id\":\"a\",\"name\":\"b\",\"bypass\":false}", ApiJsonContext.Default.ProfileElement));
        Assert.Equal(new FirElement("z", "b", false, "i"), JsonSerializer.Deserialize("{\"id\":\"a\",\"id\":\"z\",\"name\":\"b\",\"bypass\":false,\"type\":\"fir\",\"impulse_id\":\"i\"}", ApiJsonContext.Default.ProfileElement));
    }

    /// <summary>
    /// A malformed element is refused with the reason
    /// </summary>
    /// <param name="json">The element read</param>
    /// <param name="message">The message expected</param>
    [Theory]
    [InlineData("{\"name\":\"b\",\"bypass\":false,\"type\":\"fir\",\"impulse_id\":\"i\"}", "missing field `id`")]
    [InlineData("{\"id\":\"a\",\"bypass\":false,\"type\":\"fir\",\"impulse_id\":\"i\"}", "missing field `name`")]
    [InlineData("{\"id\":\"a\",\"name\":\"b\",\"type\":\"fir\",\"impulse_id\":\"i\"}", "missing field `bypass`")]
    [InlineData("{\"id\":\"a\",\"name\":\"b\",\"bypass\":false,\"impulse_id\":\"i\"}", "missing field `type`")]
    [InlineData("{\"id\":\"a\",\"name\":\"b\",\"bypass\":false,\"type\":5,\"impulse_id\":\"i\"}", "unknown variant `5`, expected one of `eq`, `fir`, `gain`, `delay`, `crossfeed`, `firfit`, `biquad`")]
    [InlineData("{\"id\":\"a\",\"name\":\"b\",\"bypass\":false,\"type\":\"zzz\",\"impulse_id\":\"i\"}", "unknown variant `zzz`, expected one of `eq`, `fir`, `gain`, `delay`, `crossfeed`, `firfit`, `biquad`")]
    [InlineData("null", "invalid type: null, expected an element object")]
    [InlineData("[]", "invalid type: array, expected an element object")]
    [InlineData("5", "invalid type: number, expected an element object")]
    public void RefusesMalformedElement(string json, string message)
    {
        JsonException exception = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize(json, ApiJsonContext.Default.ProfileElement));

        Assert.Equal(message, exception.Message);
    }

    /// <summary>
    /// A field unknown to the kind is refused
    /// </summary>
    [Fact]
    public void RefusesUnknownField()
    {
        JsonException exception = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize("{\"id\":\"a\",\"name\":\"b\",\"bypass\":false,\"type\":\"fir\",\"impulse_id\":\"i\",\"extra\":1}", ApiJsonContext.Default.ProfileElement));

        Assert.StartsWith("The JSON property 'extra' could not be mapped", exception.Message);
    }

    /// <summary>
    /// The channels are <c>all</c> or a list of indices
    /// </summary>
    /// <param name="channels">The JSON of the channels</param>
    /// <param name="expected">The channels written back</param>
    [Theory]
    [InlineData("\"all\"", "\"all\"")]
    [InlineData("[0,65535]", "[0,65535]")]
    [InlineData("[]", "[]")]
    public void ReadsChannels(string channels, string expected)
    {
        ProfileElement element = JsonSerializer.Deserialize("{\"id\":\"a\",\"name\":\"b\",\"bypass\":false,\"type\":\"gain\",\"channels\":" + channels + ",\"gain_db\":0}", ApiJsonContext.Default.ProfileElement)!;

        Assert.Equal("{\"id\":\"a\",\"name\":\"b\",\"bypass\":false,\"type\":\"gain\",\"channels\":" + expected + ",\"gain_db\":0.0}", JsonSerializer.Serialize(element, ApiJsonContext.Default.ProfileElement));
    }

    /// <summary>
    /// Other channels are refused with the reason
    /// </summary>
    /// <param name="channels">The JSON of the channels</param>
    /// <param name="message">The message expected</param>
    [Theory]
    [InlineData("[65536]", "a channel index is an integer from 0 to 65535")]
    [InlineData("[-1]", "a channel index is an integer from 0 to 65535")]
    [InlineData("[\"1\"]", "a channel index is an integer from 0 to 65535")]
    [InlineData("\"left\"", "channels must be \"all\" or a list of channel indices")]
    public void RefusesOtherChannels(string channels, string message)
    {
        JsonException exception = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize("{\"id\":\"a\",\"name\":\"b\",\"bypass\":false,\"type\":\"gain\",\"channels\":" + channels + ",\"gain_db\":0}", ApiJsonContext.Default.ProfileElement));

        Assert.Equal(message, exception.Message);
    }

    #endregion
}
