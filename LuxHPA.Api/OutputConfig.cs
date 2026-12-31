// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Json;
using System.Text.Json.Serialization;

namespace LuxHPA.Api;

/// <summary>
/// The name and the output configuration of a player LuxDSP configures, as the user writes them
/// </summary>
/// <param name="Name">The name of the player</param>
/// <param name="Config">The output configuration</param>
public sealed record OutputConfigDraft(string Name, OutputConfig Config);

/// <summary>
/// The output configuration LuxDSP gives a player it configures
/// </summary>
/// <param name="Device">The device the player plays on</param>
/// <param name="Volume">Who applies the volume</param>
/// <param name="Mixer">The control of the hardware volume, on ALSA or ASIO</param>
/// <param name="Dsd">The DSD output; <see langword="null"/> plays no DSD</param>
/// <param name="Access">Shared or exclusive access</param>
/// <param name="MaxRateHz">The highest rate the player declares, with the standard rates up to it; not with <paramref name="RatesHz"/></param>
/// <param name="RatesHz">The rates the player declares; not with <paramref name="MaxRateHz"/></param>
/// <param name="OutputBufferKib">The output buffer of the player, in KiB; <see langword="null"/> takes its default</param>
/// <param name="DeviceBuffer">The buffer requested from the device</param>
/// <param name="DevicePeriod">The period requested from the device</param>
/// <param name="PcmSample">The PCM sample the player is limited to</param>
/// <param name="Io">How the player writes to the device</param>
/// <param name="AlsaDoubleOpen">ALSA opens the device twice</param>
/// <param name="AlsaPcmBridge">ALSA opens PCM at 44.1 kHz between PCM and native DSD at the same rate</param>
/// <param name="RealtimePriority">The real-time priority of the output thread</param>
/// <param name="RateChangeDelayMs">Silence at a change of rate, half before the change and half after it, in milliseconds</param>
/// <param name="DsdSwitchDelayMs">Silence at a switch between PCM and DSD, half before the switch and half after it, in milliseconds</param>
/// <param name="IdleCloseSeconds">Idle time after which the output closes; <see langword="null"/> keeps it open</param>
public sealed record OutputConfig(
    DeviceRef Device,
    VolumeControl Volume,
    MixerChoice? Mixer,
    DsdChoice? Dsd,
    DeviceAccess Access,
    uint? MaxRateHz,
    IReadOnlyList<uint>? RatesHz,
    uint? OutputBufferKib,
    BufferRequest? DeviceBuffer,
    PeriodRequest? DevicePeriod,
    DeviceSample? PcmSample,
    OutputIo? Io,
    bool AlsaDoubleOpen,
    bool AlsaPcmBridge,
    uint? RealtimePriority,
    uint RateChangeDelayMs,
    uint DsdSwitchDelayMs,
    uint? IdleCloseSeconds);

/// <summary>
/// A device of a player: its backend and its stable id
/// </summary>
/// <param name="Backend">The backend</param>
/// <param name="Id">The stable id; <see langword="null"/> is the default device of the system for the backend</param>
public sealed record DeviceRef(OutputBackend Backend, string? Id);

/// <summary>
/// A control of the hardware volume: an ALSA control of the card with its index, or the WASAPI endpoint of the DAC of
/// an ASIO driver with its id
/// </summary>
/// <param name="Name">The name of the control or of the endpoint</param>
/// <param name="Index">The index of the ALSA control</param>
/// <param name="Id">The id of the WASAPI endpoint</param>
public sealed record MixerChoice(string Name, uint? Index, string? Id);

/// <summary>
/// A device the player lists, with its controls of the hardware volume
/// </summary>
/// <param name="Backend">The backend</param>
/// <param name="Id">The stable id</param>
/// <param name="Name">The name the system gives</param>
/// <param name="Description">The description of the backend: for ALSA the readable name of the device</param>
/// <param name="Mixers">The controls of the ALSA card, or the WASAPI endpoints of an ASIO driver; empty for the other backends</param>
public sealed record ListedDevice(OutputBackend Backend, string Id, string Name, string? Description, IReadOnlyList<MixerChoice> Mixers);

/// <summary>
/// The output configuration of a player with what it can be set to and what keeps it from playing
/// </summary>
/// <param name="PlayerId">The player</param>
/// <param name="State">Who configures the player and where its configuration stands</param>
/// <param name="StateReason">Why the player is <see cref="PlayerState.ToConfigure"/></param>
/// <param name="Name">The name LuxDSP gave the player; <see langword="null"/> until it is activated</param>
/// <param name="Config">The saved configuration; <see langword="null"/> until it is activated</param>
/// <param name="DeviceName">
/// The name the device of <paramref name="Config"/> had when it was saved, which names it while the player does not
/// list it; <see langword="null"/> for the default device of the system
/// </param>
/// <param name="Connected">The list, the choices and the checks need the player connected</param>
/// <param name="Devices">The devices the player lists; <see langword="null"/> when it is not connected or configures itself</param>
/// <param name="Choices">What the configuration can be set to; <see langword="null"/> as <paramref name="Devices"/></param>
/// <param name="Issues">Why the configuration does not play</param>
public sealed record OutputConfigView(
    string PlayerId,
    PlayerState State,
    StateReason? StateReason,
    string? Name,
    OutputConfig? Config,
    string? DeviceName,
    bool Connected,
    IReadOnlyList<ListedDevice>? Devices,
    OutputConfigChoices? Choices,
    IReadOnlyList<OutputConfigIssue> Issues);

/// <summary>
/// What the output configuration of a player can be set to, from its device list, the read of the chosen device and
/// its platform
/// </summary>
/// <param name="Devices">The default device of the system of each backend of the player, then the listed devices</param>
/// <param name="Volumes">The volume controls</param>
/// <param name="Mixers">The controls of the hardware volume of the chosen device</param>
/// <param name="Dsd">The DSD outputs of the chosen device</param>
/// <param name="Exclusive">The chosen device takes exclusive access</param>
/// <param name="RatesHz">The PCM rates of the chosen device, ascending</param>
/// <param name="Advanced">The advanced fields the backend of the chosen device takes</param>
public sealed record OutputConfigChoices(
    IReadOnlyList<DeviceRef> Devices,
    IReadOnlyList<VolumeControl> Volumes,
    IReadOnlyList<MixerChoice> Mixers,
    IReadOnlyList<DsdChoice> Dsd,
    bool Exclusive,
    IReadOnlyList<uint> RatesHz,
    IReadOnlyList<OutputConfigField> Advanced);

/// <summary>
/// Why an output configuration cannot play
/// </summary>
/// <param name="Code">What is wrong</param>
/// <param name="Field">The field involved</param>
public sealed record OutputConfigIssue(OutputConfigIssueCode Code, OutputConfigField? Field);

/// <summary>
/// A field of an <see cref="OutputConfig"/>
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<OutputConfigField>))]
public enum OutputConfigField
{
    /// <summary>
    /// <see cref="OutputConfig.Device"/>
    /// </summary>
    Device,

    /// <summary>
    /// <see cref="OutputConfig.Volume"/>
    /// </summary>
    Volume,

    /// <summary>
    /// <see cref="OutputConfig.Mixer"/>
    /// </summary>
    Mixer,

    /// <summary>
    /// <see cref="OutputConfig.Dsd"/>
    /// </summary>
    Dsd,

    /// <summary>
    /// <see cref="OutputConfig.Access"/>
    /// </summary>
    Access,

    /// <summary>
    /// <see cref="OutputConfig.MaxRateHz"/>
    /// </summary>
    MaxRateHz,

    /// <summary>
    /// <see cref="OutputConfig.RatesHz"/>
    /// </summary>
    RatesHz,

    /// <summary>
    /// <see cref="OutputConfig.OutputBufferKib"/>
    /// </summary>
    OutputBufferKib,

    /// <summary>
    /// <see cref="OutputConfig.DeviceBuffer"/>
    /// </summary>
    DeviceBuffer,

    /// <summary>
    /// <see cref="OutputConfig.DevicePeriod"/>
    /// </summary>
    DevicePeriod,

    /// <summary>
    /// <see cref="OutputConfig.PcmSample"/>
    /// </summary>
    PcmSample,

    /// <summary>
    /// <see cref="OutputConfig.Io"/>
    /// </summary>
    Io,

    /// <summary>
    /// <see cref="OutputConfig.AlsaDoubleOpen"/>
    /// </summary>
    AlsaDoubleOpen,

    /// <summary>
    /// <see cref="OutputConfig.AlsaPcmBridge"/>
    /// </summary>
    AlsaPcmBridge,

    /// <summary>
    /// <see cref="OutputConfig.RealtimePriority"/>
    /// </summary>
    RealtimePriority,

    /// <summary>
    /// <see cref="OutputConfig.RateChangeDelayMs"/>
    /// </summary>
    RateChangeDelayMs,

    /// <summary>
    /// <see cref="OutputConfig.DsdSwitchDelayMs"/>
    /// </summary>
    DsdSwitchDelayMs,

    /// <summary>
    /// <see cref="OutputConfig.IdleCloseSeconds"/>
    /// </summary>
    IdleCloseSeconds,
}

/// <summary>
/// What keeps an output configuration from playing
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<OutputConfigIssueCode>))]
public enum OutputConfigIssueCode
{
    /// <summary>
    /// Hardware volume on ALSA or ASIO without a control
    /// </summary>
    MixerMissing,

    /// <summary>
    /// DSD on WASAPI without exclusive access
    /// </summary>
    DsdNeedsExclusive,

    /// <summary>
    /// 24 bits in 32 on WASAPI without exclusive access
    /// </summary>
    SampleNeedsExclusive,

    /// <summary>
    /// The device has no hardware volume
    /// </summary>
    HardwareVolumeUnavailable,

    /// <summary>
    /// The saved device is not in the list of the player
    /// </summary>
    DeviceNotOffered,

    /// <summary>
    /// DSD with software volume, which cannot scale a bitstream
    /// </summary>
    DsdWithSoftwareVolume,

    /// <summary>
    /// A highest rate and a list of rates together
    /// </summary>
    MaxRateWithRates,

    /// <summary>
    /// The player could not open the device to read it
    /// </summary>
    DeviceUnreadable,
}

/// <summary>
/// The DSD output of an <see cref="OutputConfig"/>: DoP in a PCM carrier, or native DSD in a word
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<DsdChoice>))]
public enum DsdChoice
{
    /// <summary>
    /// DoP in 32-bit samples
    /// </summary>
    Dop,

    /// <summary>
    /// DoP in 24-bit samples of four bytes
    /// </summary>
    Dop24,

    /// <summary>
    /// DoP in 24-bit samples of three bytes
    /// </summary>
    Dop24_3,

    /// <summary>
    /// Native DSD in the word the device declares
    /// </summary>
    Native,

    /// <summary>
    /// Native DSD in 8-bit words
    /// </summary>
    U8,

    /// <summary>
    /// Native DSD in 16-bit little-endian words
    /// </summary>
    U16le,

    /// <summary>
    /// Native DSD in 16-bit big-endian words
    /// </summary>
    U16be,

    /// <summary>
    /// Native DSD in 32-bit little-endian words
    /// </summary>
    U32le,

    /// <summary>
    /// Native DSD in 32-bit big-endian words
    /// </summary>
    U32be,
}

/// <summary>
/// Why a player rejected an output configuration
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<ConfigError>))]
public enum ConfigError
{
    /// <summary>
    /// The fields do not fit together, or a value is outside what the backend takes
    /// </summary>
    InvalidValue,

    /// <summary>
    /// The backend is not in the build of the player
    /// </summary>
    BackendUnavailable,

    /// <summary>
    /// The control of the hardware volume is not among those of the device
    /// </summary>
    MixerAbsent,

    /// <summary>
    /// The device could not be read
    /// </summary>
    DeviceUnreadable,

    /// <summary>
    /// The device gives no format with the configuration
    /// </summary>
    NoFormats,

    /// <summary>
    /// The player configures itself
    /// </summary>
    NotConfigurable,
}
