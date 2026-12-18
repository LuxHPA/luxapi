// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Json;
using System.Text.Json;

namespace LuxHPA.Api.Tests;

/// <summary>
/// Pins the JSON of the Opus formats, of the envelope of a track and of the authentication records, written and read back through the base types
/// that carry the discriminators
/// </summary>
public sealed class JsonRoundTripTests
{
    #region Public methods

    /// <summary>
    /// The envelope of a track carries its peaks as base64 next to the step, the duration and the position, as the server
    /// writes it
    /// </summary>
    [Fact]
    public void WaveformRoundTrips()
    {
        Waveform waveform = new Waveform(3, 0.25, 180.5, 12.75, "AQL/", "AAH+");
        string json = JsonSerializer.Serialize(waveform, ApiJsonContext.Relaxed.Waveform);

        Assert.Equal("{\"track\":3,\"step\":0.25,\"duration\":180.5,\"position\":12.75,\"left\":\"AQL/\",\"right\":\"AAH+\"}", json);
        Assert.Equal(waveform, JsonSerializer.Deserialize(json, ApiJsonContext.Relaxed.Waveform));
    }

    /// <summary>
    /// An Opus conversion is the <c>opus</c> kind with its bit rate
    /// </summary>
    [Fact]
    public void OpusConversionModeRoundTrips()
    {
        ConversionMode mode = new ConversionMode.Opus(128);
        string json = JsonSerializer.Serialize(mode, ApiJsonContext.Default.ConversionMode);

        Assert.Equal("{\"kind\":\"opus\",\"bitrate_kbps\":128}", json);
        Assert.Equal(mode, JsonSerializer.Deserialize(json, ApiJsonContext.Default.ConversionMode));
    }

    /// <summary>
    /// A declared Opus format is the <c>opus</c> format with its rate and channels
    /// </summary>
    [Fact]
    public void OpusAudioFormatRoundTrips()
    {
        AudioFormat format = new AudioFormat.Opus(48_000, 2);
        string json = JsonSerializer.Serialize(format, ApiJsonContext.Default.AudioFormat);

        Assert.Equal("{\"format\":\"opus\",\"sample_rate_hz\":48000,\"channels\":2}", json);
        Assert.Equal(format, JsonSerializer.Deserialize(json, ApiJsonContext.Default.AudioFormat));
    }

    /// <summary>
    /// The Opus output of a stage is the <c>opus</c> format with its rate, channels and bit rate
    /// </summary>
    [Fact]
    public void OpusStepFormatRoundTrips()
    {
        StepFormat format = new StepFormat.Opus(48_000, 2, 256);
        string json = JsonSerializer.Serialize(format, ApiJsonContext.Default.StepFormat);

        Assert.Equal("{\"format\":\"opus\",\"sample_rate_hz\":48000,\"channels\":2,\"bitrate_kbps\":256}", json);
        Assert.Equal(format, JsonSerializer.Deserialize(json, ApiJsonContext.Default.StepFormat));
    }

    /// <summary>
    /// The options of a player that does not declare Opus write its bit rates as null, and read them back so
    /// </summary>
    [Fact]
    public void ConversionOptionsWithoutOpusRoundTrip()
    {
        SectionOptions section = new SectionOptions(new SectionDefaults(null, null), [], [], [], [], [], [], []);
        ConversionOptions options = new ConversionOptions(
            section, section, [], [], new TrellisRanges(new Trellis(2, 4, 8), [1, 2], [3, 4], [5, 6]), null);
        string json = JsonSerializer.Serialize(options, ApiJsonContext.Default.ConversionOptions);
        ConversionOptions? read = JsonSerializer.Deserialize(json, ApiJsonContext.Default.ConversionOptions);

        Assert.EndsWith(",\"opus\":null}", json);
        Assert.NotNull(read);
        Assert.Null(read.Opus);
        Assert.Equal(json, JsonSerializer.Serialize(read, ApiJsonContext.Default.ConversionOptions));
    }

    /// <summary>
    /// A session without a new refresh token omits the member, one with it writes it
    /// </summary>
    [Fact]
    public void RefreshTokenIsOmittedWhenNull()
    {
        AuthSession browser = new AuthSession(true, "csrf");
        AuthSession app = new AuthSession(true, "csrf", "refresh");
        string browserJson = JsonSerializer.Serialize(browser, ApiJsonContext.Default.AuthSession);
        string appJson = JsonSerializer.Serialize(app, ApiJsonContext.Default.AuthSession);

        Assert.Equal("{\"authenticated\":true,\"csrf_token\":\"csrf\"}", browserJson);
        Assert.Equal(browser, JsonSerializer.Deserialize(browserJson, ApiJsonContext.Default.AuthSession));
        Assert.Equal("{\"authenticated\":true,\"csrf_token\":\"csrf\",\"refresh_token\":\"refresh\"}", appJson);
        Assert.Equal(app, JsonSerializer.Deserialize(appJson, ApiJsonContext.Default.AuthSession));
    }

    /// <summary>
    /// A login without the code of the second factor and without the name of a device reads them as null
    /// </summary>
    [Fact]
    public void LoginRequestReadsWithoutTotpAndDeviceName()
    {
        LoginRequest? login = JsonSerializer.Deserialize("{\"password\":\"secret\"}", ApiJsonContext.Default.LoginRequest);
        string json = JsonSerializer.Serialize(new LoginRequest("secret"), ApiJsonContext.Default.LoginRequest);

        Assert.Equal(new LoginRequest("secret"), login);
        Assert.Null(login!.Totp);
        Assert.Null(login.DeviceName);
        Assert.Equal("{\"password\":\"secret\",\"totp\":null,\"device_name\":null}", json);
        Assert.Equal(login, JsonSerializer.Deserialize(json, ApiJsonContext.Default.LoginRequest));
    }

    #endregion
}
