// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Json;
using System.Text.Json;

namespace LuxHPA.Api.Tests;

/// <summary>
/// Pins the JSON of the Opus formats, of the envelope of a track, of the control of the music server, of the
/// authentication records and of the output configuration, written and read back through the base types that carry the
/// discriminators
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
    /// The control of a LuxDSP that does not send the services and the radio reads with both, which it has
    /// </summary>
    [Fact]
    public void ControlInfoReadsWithServicesAndRadio()
    {
        ControlInfo info = new ControlInfo("LMS", ControlState.Connected, false, true, false, Services: false, Radio: false);
        string json = JsonSerializer.Serialize(info, ApiJsonContext.Relaxed.ControlInfo);

        Assert.EndsWith(",\"services\":false,\"radio\":false}", json);
        Assert.Equal(info, JsonSerializer.Deserialize(json, ApiJsonContext.Relaxed.ControlInfo));
        Assert.Equal(info with { Services = true, Radio = true },
            JsonSerializer.Deserialize(json.Replace(",\"services\":false,\"radio\":false", string.Empty), ApiJsonContext.Relaxed.ControlInfo));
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

    /// <summary>
    /// The draft of a player LuxDSP configures carries its name and its output configuration with snake_case fields and
    /// values
    /// </summary>
    [Fact]
    public void OutputConfigDraftRoundTrips()
    {
        OutputConfig config = new OutputConfig(
            new DeviceRef(new OutputBackend(OutputBackendKind.Alsa), "hw:CARD=DAC,DEV=0"), VolumeControl.Hardware,
            new MixerChoice("PCM", 0, null), DsdChoice.U16le, DeviceAccess.Exclusive, null, [44_100, 96_000], 2048,
            new BufferRequest(Frames: 4096), new PeriodRequest(Count: 4), DeviceSample.S24In32Le, OutputIo.MemoryMapped, true, false,
            45, 250, 500, null);
        OutputConfigDraft draft = new OutputConfigDraft("Studio", config);
        string json = JsonSerializer.Serialize(draft, ApiJsonContext.Default.OutputConfigDraft);

        Assert.Equal(
            "{\"name\":\"Studio\",\"config\":{\"device\":{\"backend\":\"alsa\",\"id\":\"hw:CARD=DAC,DEV=0\"},\"volume\":\"hardware\"," +
            "\"mixer\":{\"name\":\"PCM\",\"index\":0,\"id\":null},\"dsd\":\"u16le\",\"access\":\"exclusive\",\"max_rate_hz\":null," +
            "\"rates_hz\":[44100,96000],\"output_buffer_kib\":2048,\"device_buffer\":{\"frames\":4096},\"device_period\":{\"count\":4}," +
            "\"pcm_sample\":\"s24_in32_le\",\"io\":\"memory_mapped\",\"alsa_double_open\":true,\"alsa_pcm_bridge\":false," +
            "\"realtime_priority\":45,\"rate_change_delay_ms\":250,\"dsd_switch_delay_ms\":500,\"idle_close_seconds\":null}}",
            json);
        OutputConfigDraft? read = JsonSerializer.Deserialize(json, ApiJsonContext.Default.OutputConfigDraft);
        Assert.NotNull(read);
        Assert.Equal(json, JsonSerializer.Serialize(read, ApiJsonContext.Default.OutputConfigDraft));
    }

    /// <summary>
    /// The view of the output configuration carries the state and its reason, the device list, the choices and the
    /// issues, and reads back as written
    /// </summary>
    [Fact]
    public void OutputConfigViewRoundTrips()
    {
        OutputBackend alsa = new OutputBackend(OutputBackendKind.Alsa);
        OutputConfigView view = new OutputConfigView(
            "luxplayer-0123456789abcdef", PlayerState.ToConfigure, new StateReason(StateReasonKind.Rejected, ConfigError.MixerAbsent, "no PCM"),
            "Studio", null, "USB DAC", true,
            [new ListedDevice(alsa, "hw:CARD=DAC,DEV=0", "hw:CARD=DAC,DEV=0", "USB DAC", [new MixerChoice("PCM", 0, null)])],
            new OutputConfigChoices(
                [new DeviceRef(alsa, null), new DeviceRef(alsa, "hw:CARD=DAC,DEV=0")], [VolumeControl.Software, VolumeControl.Hardware],
                [new MixerChoice("PCM", 0, null)], [DsdChoice.Dop24_3, DsdChoice.U32be], true, [44_100, 192_000],
                [OutputConfigField.DevicePeriod, OutputConfigField.RealtimePriority]),
            [new OutputConfigIssue(OutputConfigIssueCode.MaxRateWithRates, OutputConfigField.RatesHz)]);
        string json = JsonSerializer.Serialize(view, ApiJsonContext.Default.OutputConfigView);

        Assert.Contains("\"state\":\"to_configure\",\"state_reason\":{\"kind\":\"rejected\",\"code\":\"mixer_absent\",\"message\":\"no PCM\"}", json);
        Assert.Contains("\"name\":\"Studio\",\"config\":null,\"device_name\":\"USB DAC\",\"connected\":true", json);
        Assert.Contains("\"dsd\":[\"dop24_3\",\"u32be\"]", json);
        Assert.Contains("\"advanced\":[\"device_period\",\"realtime_priority\"]", json);
        Assert.EndsWith("\"issues\":[{\"code\":\"max_rate_with_rates\",\"field\":\"rates_hz\"}]}", json);
        OutputConfigView? read = JsonSerializer.Deserialize(json, ApiJsonContext.Default.OutputConfigView);
        Assert.NotNull(read);
        Assert.Equal(json, JsonSerializer.Serialize(read, ApiJsonContext.Default.OutputConfigView));
    }

    /// <summary>
    /// A client reads a newer LuxDSP, whose members it does not know, and an older one, without some of those it knows;
    /// the server rejects both
    /// </summary>
    /// <param name="json">The state of the setup</param>
    [Theory]
    [InlineData("{\"login_required\":true,\"wizard_required\":false,\"newer\":{\"kind\":1}}")]
    [InlineData("{\"login_required\":true}")]
    public void AClientReadsOtherVersions(string json)
    {
        Assert.Equal(new SetupState(true, false), JsonSerializer.Deserialize(json, ApiJsonContext.Tolerant.SetupState));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize(json, ApiJsonContext.Relaxed.SetupState));
    }

    /// <summary>
    /// The generated JSON holds the arguments of the live hub: a trimmed client has no reflection for them
    /// </summary>
    /// <param name="type">The type of an argument</param>
    [Theory]
    [InlineData(typeof(string))]
    [InlineData(typeof(ulong))]
    [InlineData(typeof(List<PlayerEntry>))]
    [InlineData(typeof(ControlSnapshot))]
    public void TheHubArgumentsAreGenerated(Type type)
    {
        Assert.NotNull(((System.Text.Json.Serialization.Metadata.IJsonTypeInfoResolver)ApiJsonContext.Tolerant).GetTypeInfo(type, ApiJsonContext.Tolerant.Options));
    }

    #endregion
}
