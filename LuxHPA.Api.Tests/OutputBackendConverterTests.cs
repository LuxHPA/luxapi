// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Json;
using System.Text.Json;

namespace LuxHPA.Api.Tests;

/// <summary>
/// Pins the JSON of the output backends written and read by <see cref="OutputBackendConverter"/>
/// </summary>
public sealed class OutputBackendConverterTests
{
    #region Public methods

    /// <summary>
    /// A backend is written as its name, the external backend as a map with its provider
    /// </summary>
    /// <param name="kind">The backend</param>
    /// <param name="provider">The provider of the external backend</param>
    /// <param name="expected">The JSON expected</param>
    [Theory]
    [InlineData(OutputBackendKind.Alsa, null, "\"alsa\"")]
    [InlineData(OutputBackendKind.Oss, null, "\"oss\"")]
    [InlineData(OutputBackendKind.CoreAudio, null, "\"coreaudio\"")]
    [InlineData(OutputBackendKind.Wasapi, null, "\"wasapi\"")]
    [InlineData(OutputBackendKind.Asio, null, "\"asio\"")]
    [InlineData(OutputBackendKind.Stdout, null, "\"stdout\"")]
    [InlineData(OutputBackendKind.External, "p", "{\"external\":{\"provider\":\"p\"}}")]
    [InlineData(OutputBackendKind.External, null, "{\"external\":{\"provider\":null}}")]
    public void WritesBackend(OutputBackendKind kind, string? provider, string expected)
    {
        Assert.Equal(expected, JsonSerializer.Serialize(new OutputBackend(kind, provider), ApiJsonContext.Default.OutputBackend));
    }

    /// <summary>
    /// A name, or the external map with a provider, reads back as the backend
    /// </summary>
    /// <param name="json">The JSON read</param>
    /// <param name="kind">The backend expected</param>
    /// <param name="provider">The provider expected</param>
    [Theory]
    [InlineData("\"alsa\"", OutputBackendKind.Alsa, null)]
    [InlineData("\"coreaudio\"", OutputBackendKind.CoreAudio, null)]
    [InlineData("\"stdout\"", OutputBackendKind.Stdout, null)]
    [InlineData("{\"external\":{\"provider\":\"p\"}}", OutputBackendKind.External, "p")]
    public void ReadsBackend(string json, OutputBackendKind kind, string? provider)
    {
        Assert.Equal(new OutputBackend(kind, provider), JsonSerializer.Deserialize(json, ApiJsonContext.Default.OutputBackend));
    }

    /// <summary>
    /// A JSON <c>null</c> reads as no backend
    /// </summary>
    [Fact]
    public void ReadsNull()
    {
        Assert.Null(JsonSerializer.Deserialize("null", ApiJsonContext.Default.OutputBackend));
    }

    /// <summary>
    /// Anything else is refused, the external name and an external map without a provider string included
    /// </summary>
    /// <param name="json">The JSON read</param>
    [Theory]
    [InlineData("\"external\"")]
    [InlineData("\"x\"")]
    [InlineData("{\"external\":{\"provider\":null}}")]
    [InlineData("{\"external\":{}}")]
    [InlineData("{\"external\":5}")]
    [InlineData("5")]
    [InlineData("[]")]
    public void RefusesOtherValues(string json)
    {
        JsonException exception = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize(json, ApiJsonContext.Default.OutputBackend));

        Assert.Equal("unknown output backend", exception.Message);
    }

    #endregion
}
