// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Json;
using System.Globalization;
using System.Text.Json;

namespace LuxHPA.Api.Tests;

/// <summary>
/// Pins the JSON form of doubles written and read by <see cref="ShortestDoubleConverter"/>
/// </summary>
public sealed class ShortestDoubleConverterTests
{
    #region Public methods

    /// <summary>
    /// Each value is written in the shortest form, with a decimal point or an exponent
    /// </summary>
    /// <param name="value">The value written</param>
    /// <param name="expected">The JSON number expected</param>
    [Theory]
    [InlineData(0.0, "0.0")]
    [InlineData(-0.0, "-0.0")]
    [InlineData(double.NaN, "null")]
    [InlineData(double.PositiveInfinity, "null")]
    [InlineData(double.NegativeInfinity, "null")]
    [InlineData(1.0, "1.0")]
    [InlineData(12.5, "12.5")]
    [InlineData(-12.5, "-12.5")]
    [InlineData(100.0, "100.0")]
    [InlineData(1e15, "1000000000000000.0")]
    [InlineData(9999999999999998.0, "9999999999999998.0")]
    [InlineData(1e16, "1e16")]
    [InlineData(1.5e16, "1.5e16")]
    [InlineData(1234567890123456.7, "1234567890123456.8")]
    [InlineData(0.1, "0.1")]
    [InlineData(0.3, "0.3")]
    [InlineData(0.0001, "0.0001")]
    [InlineData(0.00001, "0.00001")]
    [InlineData(1.5e-5, "0.000015")]
    [InlineData(1e-6, "1e-6")]
    [InlineData(1e-7, "1e-7")]
    [InlineData(1.25e-7, "1.25e-7")]
    [InlineData(double.MaxValue, "1.7976931348623157e308")]
    [InlineData(double.Epsilon, "5e-324")]
    [InlineData(123.456, "123.456")]
    [InlineData(-0.001, "-0.001")]
    [InlineData(1e21, "1e21")]
    [InlineData(1e300, "1e300")]
    public void WritesShortestForm(double value, string expected)
    {
        string json = JsonSerializer.Serialize(new LatencyPresence(0, 0, value), ApiJsonContext.Default.LatencyPresence);

        Assert.Equal("{\"samples\":0,\"rate_hz\":0,\"milliseconds\":" + expected + "}", json);
    }

    /// <summary>
    /// A JSON number reads back as the double
    /// </summary>
    [Fact]
    public void ReadsNumber()
    {
        LatencyPresence? latency = JsonSerializer.Deserialize("{\"samples\":0,\"rate_hz\":0,\"milliseconds\":1}", ApiJsonContext.Default.LatencyPresence);

        Assert.Equal(1.0, latency!.Milliseconds);
    }

    /// <summary>
    /// Any token other than a number is refused
    /// </summary>
    /// <param name="token">The JSON value of the double</param>
    [Theory]
    [InlineData("\"1\"")]
    [InlineData("null")]
    public void RefusesOtherTokens(string token)
    {
        JsonException exception = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize("{\"samples\":0,\"rate_hz\":0,\"milliseconds\":" + token + "}", ApiJsonContext.Default.LatencyPresence));

        Assert.Equal("expected a number", exception.Message);
    }

    /// <summary>
    /// The exponent is formatted with the invariant culture: under <c>sv-SE</c> its minus sign is the ASCII hyphen
    /// </summary>
    [Fact]
    public void FormatsExponentWithInvariantCulture()
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        string json;

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("sv-SE");
            json = JsonSerializer.Serialize(new LatencyPresence(0, 0, 1e-7), ApiJsonContext.Default.LatencyPresence);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }

        Assert.Equal("{\"samples\":0,\"rate_hz\":0,\"milliseconds\":1e-7}", json);
    }

    #endregion
}
