// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Json;
using System.Text.Json;

namespace LuxHPA.Api.Tests;

/// <summary>
/// Pins the decimal strings written and read by <see cref="WireU64Converter"/>
/// </summary>
public sealed class WireU64ConverterTests
{
    #region Public methods

    /// <summary>
    /// A counter is written as a decimal string
    /// </summary>
    /// <param name="value">The counter</param>
    /// <param name="expected">The JSON string expected</param>
    [Theory]
    [InlineData(0UL, "\"0\"")]
    [InlineData(ulong.MaxValue, "\"18446744073709551615\"")]
    public void WritesDecimalString(ulong value, string expected)
    {
        string json = JsonSerializer.Serialize(new ServerLogPage([], value), ApiJsonContext.Default.ServerLogPage);

        Assert.Equal("{\"lines\":[],\"latest_sequence\":" + expected + "}", json);
    }

    /// <summary>
    /// A canonical decimal string, escaped or not, reads back as the counter
    /// </summary>
    /// <param name="token">The JSON value of the counter</param>
    /// <param name="expected">The counter expected</param>
    [Theory]
    [InlineData("\"0\"", 0UL)]
    [InlineData("\"18446744073709551615\"", ulong.MaxValue)]
    [InlineData("\"\\u0031\"", 1UL)]
    public void ReadsCanonicalString(string token, ulong expected)
    {
        ServerLogPage? page = JsonSerializer.Deserialize("{\"lines\":[],\"latest_sequence\":" + token + "}", ApiJsonContext.Default.ServerLogPage);

        Assert.Equal(expected, page!.LatestSequence.Value);
    }

    /// <summary>
    /// Other values are refused with the reason
    /// </summary>
    /// <param name="token">The JSON value of the counter</param>
    /// <param name="message">The message expected</param>
    [Theory]
    [InlineData("\"18446744073709551616\"", "decimal u64 out of range")]
    [InlineData("\"01\"", "non-canonical decimal u64")]
    [InlineData("\"\"", "non-canonical decimal u64")]
    [InlineData("\"1a\"", "non-canonical decimal u64")]
    [InlineData("5", "expected a canonical decimal u64 string")]
    [InlineData("\"1111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111111\"", "decimal u64 out of range")]
    public void RefusesOtherValues(string token, string message)
    {
        JsonException exception = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize("{\"lines\":[],\"latest_sequence\":" + token + "}", ApiJsonContext.Default.ServerLogPage));

        Assert.Equal(message, exception.Message);
    }

    #endregion
}
