// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Text;
using System.Text.Json.Serialization;

namespace LuxHPA.Api;

/// <summary>
/// The runtime settings as the API shows them: the password of the music server stays in the server
/// </summary>
/// <param name="Revision">Revision for optimistic concurrency: an update must carry the current one</param>
/// <param name="Source">
/// The music server LuxDSP plays from, with its stream and its control; <see langword="null"/> until one is configured
/// </param>
/// <param name="MaxPipelines">Maximum number of concurrent audio pipelines</param>
/// <param name="Engine">How SoX runs the playback chains</param>
public sealed record RuntimeSettings(
    long Revision,
    SourceSettings? Source,
    ulong MaxPipelines,
    EngineSettings Engine)
{
    /// <summary>
    /// The music server proposed to the user, until another source is saved; <see langword="null"/> without one
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ProposedSource? Proposed { get; init; }
}

/// <summary>
/// A music server on the machine of LuxDSP that its user has yet to enter
/// </summary>
/// <param name="Kind">Its kind, one whose server LuxDSP reads the files of</param>
/// <param name="Address">Its address, with its scheme and its port</param>
public sealed record ProposedSource(string Kind, string Address);

/// <summary>
/// The music server LuxDSP plays from, as the API shows it; the kind is one of those <see cref="SystemInfo.Sources"/>
/// lists
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(Lms), "lms")]
[JsonDerivedType(typeof(Roon), "roon")]
[JsonDerivedType(typeof(OpenSubsonic), "opensubsonic")]
[JsonDerivedType(typeof(Jellyfin), "jellyfin")]
[JsonDerivedType(typeof(Plex), "plex")]
public abstract record SourceSettings
{
    /// <summary>
    /// Lyrion Music Server
    /// </summary>
    /// <param name="Host">The host of the music server, a name or an IP address</param>
    /// <param name="Transport">The stream of the players</param>
    /// <param name="Control">The control of the music server; <see langword="null"/> plays without one</param>
    public sealed record Lms(string Host, TransportSettings Transport, LmsControl? Control) : SourceSettings;

    /// <summary>
    /// Roon
    /// </summary>
    /// <param name="Host">The host of the Core, a name or an IP address</param>
    /// <param name="Transport">The stream of the players</param>
    /// <param name="Control">The control of the Core; <see langword="null"/> plays without one</param>
    public sealed record Roon(string Host, TransportSettings Transport, RoonControl? Control) : SourceSettings;

    /// <summary>
    /// A music server LuxDSP reads the files of, and plays them from a queue of its own
    /// </summary>
    /// <param name="Address">The address of the server, with its scheme, its port and its path</param>
    /// <param name="AcceptedCertificate">
    /// The SHA-256 fingerprint of the certificate accepted although the machine of LuxDSP does not recognise it;
    /// <see langword="null"/> for none
    /// </param>
    /// <param name="Libraries">The music libraries to show; none for all of them</param>
    public abstract record MusicServer(
        string Address, string? AcceptedCertificate, IReadOnlyList<MusicLibrary> Libraries) : SourceSettings;

    /// <summary>
    /// A server with the OpenSubsonic interface, as Navidrome
    /// </summary>
    /// <param name="Address">The address of the server, with its scheme, its port and its path</param>
    /// <param name="Username">The user whose password is stored</param>
    /// <param name="AcceptedCertificate">
    /// The SHA-256 fingerprint of the certificate accepted although the machine of LuxDSP does not recognise it;
    /// <see langword="null"/> for none
    /// </param>
    /// <param name="Libraries">The music libraries to show; none for all of them</param>
    public sealed record OpenSubsonic(
        string Address,
        string Username,
        string? AcceptedCertificate,
        IReadOnlyList<MusicLibrary> Libraries) : MusicServer(Address, AcceptedCertificate, Libraries);

    /// <summary>
    /// Jellyfin
    /// </summary>
    /// <param name="Address">The address of the server, with its scheme, its port and its path</param>
    /// <param name="Username">The user LuxDSP is logged in as</param>
    /// <param name="AcceptedCertificate">
    /// The SHA-256 fingerprint of the certificate accepted although the machine of LuxDSP does not recognise it;
    /// <see langword="null"/> for none
    /// </param>
    /// <param name="Libraries">The music libraries to show; none for all of them</param>
    public sealed record Jellyfin(
        string Address,
        string Username,
        string? AcceptedCertificate,
        IReadOnlyList<MusicLibrary> Libraries) : MusicServer(Address, AcceptedCertificate, Libraries);

    /// <summary>
    /// Plex
    /// </summary>
    /// <param name="Address">The address of the server, with its scheme, its port and its path</param>
    /// <param name="AcceptedCertificate">
    /// The SHA-256 fingerprint of the certificate accepted although the machine of LuxDSP does not recognise it;
    /// <see langword="null"/> for none
    /// </param>
    /// <param name="Libraries">The music libraries to show; none for all of them</param>
    public sealed record Plex(string Address, string? AcceptedCertificate, IReadOnlyList<MusicLibrary> Libraries)
        : MusicServer(Address, AcceptedCertificate, Libraries);
}

/// <summary>
/// A music library of a server
/// </summary>
/// <param name="Id">The id of the library, which stays when the library is renamed</param>
/// <param name="Name">The name of the library</param>
public sealed record MusicLibrary(string Id, string Name);

/// <summary>
/// The stream of the players of a source
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(SlimProto), "slimproto")]
[JsonDerivedType(typeof(Raat), "raat")]
public abstract record TransportSettings
{
    /// <summary>
    /// SlimProto: LuxDSP connects to the music server as a player
    /// </summary>
    /// <param name="Port">The SlimProto port of the music server</param>
    public sealed record SlimProto(ushort Port) : TransportSettings;

    /// <summary>
    /// RAAT, the protocol of the Roon audio devices: the Core finds the players and connects to LuxDSP
    /// </summary>
    public sealed record Raat : TransportSettings;
}

/// <summary>
/// The control of LMS through its web interface, on the host of the source
/// </summary>
/// <param name="Port">The port of the web interface</param>
/// <param name="Credentials">The user whose password is stored, when the password protection of LMS is on</param>
public sealed record LmsControl(ushort Port, LmsUser? Credentials);

/// <summary>
/// The control of Roon through the internal protocol of its Core, on TCP port 9332 of the host of the source
/// </summary>
/// <param name="ProfileId">The Roon profile the library, the searches and the plays use</param>
public sealed record RoonControl(string ProfileId);

/// <summary>
/// The LMS user whose password is stored
/// </summary>
/// <param name="Username">The user name</param>
public sealed record LmsUser(string Username);

/// <summary>
/// A save of the settings: credentials without a password keep the stored password of the same user
/// </summary>
/// <param name="Revision">The revision the settings were edited from</param>
/// <param name="Source">The music server, with its stream and its control</param>
/// <param name="MaxPipelines">Maximum number of concurrent audio pipelines</param>
/// <param name="Engine">How SoX runs the playback chains</param>
public sealed record SettingsUpdate(
    long Revision,
    SourceUpdate Source,
    ulong MaxPipelines,
    EngineSettings Engine);

/// <summary>
/// The music server in a save of the settings
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(Lms), "lms")]
[JsonDerivedType(typeof(Roon), "roon")]
[JsonDerivedType(typeof(OpenSubsonic), "opensubsonic")]
[JsonDerivedType(typeof(Jellyfin), "jellyfin")]
[JsonDerivedType(typeof(Plex), "plex")]
public abstract record SourceUpdate
{
    /// <summary>
    /// Lyrion Music Server
    /// </summary>
    /// <param name="Host">The host of the music server, a name or an IP address</param>
    /// <param name="Transport">The stream of the players</param>
    /// <param name="Control">The control of the music server; <see langword="null"/> plays without one</param>
    public sealed record Lms(string Host, TransportSettings Transport, LmsControlUpdate? Control) : SourceUpdate;

    /// <summary>
    /// Roon
    /// </summary>
    /// <param name="Host">The host of the Core, a name or an IP address</param>
    /// <param name="Transport">The stream of the players</param>
    /// <param name="Control">The control of the Core; <see langword="null"/> plays without one</param>
    public sealed record Roon(string Host, TransportSettings Transport, RoonControl? Control) : SourceUpdate;

    /// <summary>
    /// A music server LuxDSP plays the files of
    /// </summary>
    /// <param name="Address">The address of the server, with its scheme, its port and its path</param>
    /// <param name="AcceptedCertificate">
    /// The SHA-256 fingerprint of the certificate accepted although the machine of LuxDSP does not recognise it;
    /// <see langword="null"/> for none
    /// </param>
    /// <param name="Libraries">The music libraries to show; none for all of them</param>
    public abstract record MusicServer(
        string Address, string? AcceptedCertificate, IReadOnlyList<MusicLibrary> Libraries) : SourceUpdate;

    /// <summary>
    /// A server with the OpenSubsonic interface, as Navidrome
    /// </summary>
    /// <param name="Address">The address of the server, with its scheme, its port and its path</param>
    /// <param name="Credentials">
    /// The user and, to change it, the password; a server at another address needs it again
    /// </param>
    /// <param name="AcceptedCertificate">
    /// The SHA-256 fingerprint of the certificate accepted although the machine of LuxDSP does not recognise it;
    /// <see langword="null"/> for none
    /// </param>
    /// <param name="Libraries">The music libraries to show; none for all of them</param>
    public sealed record OpenSubsonic(
        string Address,
        CredentialsUpdate Credentials,
        string? AcceptedCertificate,
        IReadOnlyList<MusicLibrary> Libraries) : MusicServer(Address, AcceptedCertificate, Libraries);

    /// <summary>
    /// Jellyfin, with the login stored for this address: only a login changes the user
    /// </summary>
    /// <param name="Address">The address of the server, with its scheme, its port and its path</param>
    /// <param name="AcceptedCertificate">
    /// The SHA-256 fingerprint of the certificate accepted although the machine of LuxDSP does not recognise it;
    /// <see langword="null"/> for none
    /// </param>
    /// <param name="Libraries">The music libraries to show; none for all of them</param>
    public sealed record Jellyfin(string Address, string? AcceptedCertificate, IReadOnlyList<MusicLibrary> Libraries)
        : MusicServer(Address, AcceptedCertificate, Libraries);

    /// <summary>
    /// Plex, with the login stored for this address: only a login changes the account
    /// </summary>
    /// <param name="Address">The address of the server, with its scheme, its port and its path</param>
    /// <param name="AcceptedCertificate">
    /// The SHA-256 fingerprint of the certificate accepted although the machine of LuxDSP does not recognise it;
    /// <see langword="null"/> for none
    /// </param>
    /// <param name="Libraries">The music libraries to show; none for all of them</param>
    public sealed record Plex(string Address, string? AcceptedCertificate, IReadOnlyList<MusicLibrary> Libraries)
        : MusicServer(Address, AcceptedCertificate, Libraries);
}

/// <summary>
/// The control of LMS in a save of the settings
/// </summary>
/// <param name="Port">The port of the web interface</param>
/// <param name="Credentials">The user and, to change it, the password</param>
public sealed record LmsControlUpdate(ushort Port, CredentialsUpdate? Credentials = null);

/// <summary>
/// The user of a music server in a save of the settings
/// </summary>
/// <param name="Username">The user name</param>
/// <param name="Password">The new password; absent to keep the stored one of the same user</param>
public sealed record CredentialsUpdate(string Username, string? Password = null)
{
    /// <summary>
    /// Lists the user name only: the password never reaches a log
    /// </summary>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Username = ").Append(this.Username);
        return true;
    }
}

/// <summary>
/// The options of the SoX processes that play
/// </summary>
public sealed record EngineSettings
{
    /// <summary>
    /// <c>--multi-threaded</c>: the effects spread their channels over threads
    /// </summary>
    public required bool MultiThreaded { get; init; }

    /// <summary>
    /// <c>--buffer</c>: samples per processing call; the SoX default when absent
    /// </summary>
    public uint? BufferSamples { get; init; }

    /// <summary>
    /// Where the chains run
    /// </summary>
    public required EngineBackend Backend { get; init; }
}

/// <summary>
/// Where sox_ng2 runs the playback chains: on the CPU, in double or double-double, or on the Vulkan device with a profile
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(Cpu), "cpu")]
[JsonDerivedType(typeof(CpuReference), "cpu_reference")]
[JsonDerivedType(typeof(Vulkan), "vulkan")]
public abstract record EngineBackend
{
    /// <summary>
    /// The CPU, computing in double; members other than the kind are ignored
    /// </summary>
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Skip)]
    public sealed record Cpu : EngineBackend;

    /// <summary>
    /// The CPU computing in double-double, <c>--cpu-reference</c>; members other than the kind are ignored
    /// </summary>
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Skip)]
    public sealed record CpuReference : EngineBackend;

    /// <summary>
    /// The Vulkan device, running the chains under a profile
    /// </summary>
    /// <param name="Profile">The device profile the chains run with</param>
    public sealed record Vulkan(VulkanProfile Profile) : EngineBackend;
}

/// <summary>
/// A device profile of sox_ng2 on the Vulkan device
/// </summary>
public enum VulkanProfile
{
    /// <summary>
    /// FP32 arithmetic
    /// </summary>
    Fast,

    /// <summary>
    /// FP64 where the device has it, double-single FP32 otherwise
    /// </summary>
    Precise,

    /// <summary>
    /// FP64 double-double; requires hardware <c>shaderFloat64</c>
    /// </summary>
    Reference,
}

/// <summary>
/// A reachability check of the stream of a source, saved or not
/// </summary>
/// <param name="Host">The host of the music server, a name or an IP address</param>
/// <param name="Port">The port of the stream</param>
public sealed record SourceCheckRequest(string Host, ushort Port);

/// <summary>
/// A read of the profiles of a Roon Core
/// </summary>
/// <param name="Host">The host of the Core</param>
public sealed record RoonProfilesRequest(string Host);

/// <summary>
/// A profile of a Roon Core
/// </summary>
/// <param name="Id">The id of the profile, which stays when the profile is renamed</param>
/// <param name="Name">The name of the profile</param>
public sealed record RoonProfile(string Id, string Name);

/// <summary>
/// A music server found on the network of LuxDSP, or among those of an account
/// </summary>
/// <param name="Name">The name of the server</param>
/// <param name="Address">The address of the server, with its scheme and its port</param>
public sealed record FoundServer(string Name, string Address);

/// <summary>
/// A login to a Jellyfin server with the password, which serves only for this: the source is saved with it
/// </summary>
/// <param name="Source">The source to save</param>
/// <param name="Credentials">The user and the password; absent for a user without one</param>
public sealed record JellyfinPasswordLogin(SourceUpdate.Jellyfin Source, CredentialsUpdate Credentials);

/// <summary>
/// A login to a music server the user approves with a code, where they are logged in
/// </summary>
/// <param name="Code">The code</param>
/// <param name="Link">The page the code is typed at; <see langword="null"/> when it is typed in the server</param>
public sealed record LoginCode(string Code, string? Link = null);

/// <summary>
/// What became of a login with a code
/// </summary>
/// <param name="Settings">
/// The settings saved with the login; <see langword="null"/> until the user approves the code, and for a login to an
/// account
/// </param>
/// <param name="Servers">
/// The servers of the account to choose among, once the user approved a login without an address;
/// <see langword="null"/> before it and for a login to a server
/// </param>
public sealed record LoginOutcome(RuntimeSettings? Settings, IReadOnlyList<FoundServer>? Servers = null);

/// <summary>
/// The choice of a Plex server among those of the account of a login: the source is saved with it
/// </summary>
/// <param name="Source">The source to save, at the address of the server</param>
/// <param name="Code">The code of the login the user approved</param>
public sealed record PlexServerLogin(SourceUpdate.Plex Source, LoginCode Code);

/// <summary>
/// The result of a reachability check
/// </summary>
/// <param name="Host">The host checked</param>
/// <param name="Port">The port checked</param>
/// <param name="Reachable">A TCP connection opened</param>
/// <param name="Error">The code of why it did not: <c>connection_refused</c>, <c>unreachable</c>, <c>timeout</c> or <c>connection_failed</c></param>
/// <param name="Milliseconds">How long the check took</param>
public sealed record SourceCheck(string Host, ushort Port, bool Reachable, string? Error, ulong Milliseconds);
