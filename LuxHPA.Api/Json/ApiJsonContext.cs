// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LuxHPA.Api.Json;

/// <summary>
/// The JSON of the API: <c>snake_case</c>, unknown members and duplicate members rejected, every member without a
/// default required
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
    AllowOutOfOrderMetadataProperties = true,
    AllowDuplicateProperties = false,
    Converters = [typeof(SocketAddressConverter), typeof(SnakeCaseEnumConverter<VulkanProfile>), typeof(ShortestDoubleConverter)])]
[JsonSerializable(typeof(ErrorEnvelope))]
[JsonSerializable(typeof(HealthResponse))]
[JsonSerializable(typeof(LoginRequest))]
[JsonSerializable(typeof(AuthSession))]
[JsonSerializable(typeof(RefreshRequest))]
[JsonSerializable(typeof(RemoteAccess))]
[JsonSerializable(typeof(TotpSetup))]
[JsonSerializable(typeof(TotpActivation))]
[JsonSerializable(typeof(PasswordUpdate))]
[JsonSerializable(typeof(SetupState))]
[JsonSerializable(typeof(RuntimeSettings))]
[JsonSerializable(typeof(SettingsUpdate))]
[JsonSerializable(typeof(SourceCheckRequest))]
[JsonSerializable(typeof(SourceCheck))]
[JsonSerializable(typeof(SystemInfo))]
[JsonSerializable(typeof(EngineCheck))]
[JsonSerializable(typeof(ServerLogPage))]
[JsonSerializable(typeof(LogLevelView))]
[JsonSerializable(typeof(LogLevelChange))]
[JsonSerializable(typeof(List<RegisteredPlayer>))]
[JsonSerializable(typeof(List<PlayerStatus>))]
[JsonSerializable(typeof(AssignmentRequest))]
[JsonSerializable(typeof(ProfileAssignmentResponse))]
[JsonSerializable(typeof(PlayerLogPage))]
[JsonSerializable(typeof(PlayerLogLevelView))]
[JsonSerializable(typeof(PlayerLogLevelChange))]
[JsonSerializable(typeof(PrivateZoneView))]
[JsonSerializable(typeof(PrivateZoneChange))]
[JsonSerializable(typeof(ConversionView))]
[JsonSerializable(typeof(OutputConfigView))]
[JsonSerializable(typeof(OutputConfigDraft))]
[JsonSerializable(typeof(PlayerConversion))]
[JsonSerializable(typeof(ConversionSection.Pcm), TypeInfoPropertyName = "ConversionSectionPcm")]
[JsonSerializable(typeof(ConversionSection.Dsd), TypeInfoPropertyName = "ConversionSectionDsd")]
[JsonSerializable(typeof(AudioFormat.Pcm), TypeInfoPropertyName = "AudioFormatPcm")]
[JsonSerializable(typeof(AudioFormat.Dsd), TypeInfoPropertyName = "AudioFormatDsd")]
[JsonSerializable(typeof(AudioFormat.Opus), TypeInfoPropertyName = "AudioFormatOpus")]
[JsonSerializable(typeof(DeviceFormat.Pcm), TypeInfoPropertyName = "DeviceFormatPcm")]
[JsonSerializable(typeof(DeviceFormat.Dsd), TypeInfoPropertyName = "DeviceFormatDsd")]
[JsonSerializable(typeof(StepFormat.Pcm), TypeInfoPropertyName = "StepFormatPcm")]
[JsonSerializable(typeof(StepFormat.Dsd), TypeInfoPropertyName = "StepFormatDsd")]
[JsonSerializable(typeof(StepFormat.Opus), TypeInfoPropertyName = "StepFormatOpus")]
[JsonSerializable(typeof(ConversionMode.Automatic), TypeInfoPropertyName = "ConversionModeAutomatic")]
[JsonSerializable(typeof(ConversionMode.Opus), TypeInfoPropertyName = "ConversionModeOpus")]
[JsonSerializable(typeof(Depth.Automatic), TypeInfoPropertyName = "DepthAutomatic")]
[JsonSerializable(typeof(Depth.Fixed), TypeInfoPropertyName = "DepthFixed")]
[JsonSerializable(typeof(PcmRate.Source), TypeInfoPropertyName = "PcmRateSource")]
[JsonSerializable(typeof(PcmRate.DacMaximum), TypeInfoPropertyName = "PcmRateDacMaximum")]
[JsonSerializable(typeof(PcmRate.Fixed), TypeInfoPropertyName = "PcmRateFixed")]
[JsonSerializable(typeof(DsdRate.Source), TypeInfoPropertyName = "DsdRateSource")]
[JsonSerializable(typeof(DsdRate.DacMaximum), TypeInfoPropertyName = "DsdRateDacMaximum")]
[JsonSerializable(typeof(DsdRate.Fixed), TypeInfoPropertyName = "DsdRateFixed")]
[JsonSerializable(typeof(List<ProfileListing>))]
[JsonSerializable(typeof(AudioProfile))]
[JsonSerializable(typeof(ProfileDocument))]
[JsonSerializable(typeof(EqElement))]
[JsonSerializable(typeof(FirElement))]
[JsonSerializable(typeof(GainElement))]
[JsonSerializable(typeof(DelayElement))]
[JsonSerializable(typeof(CrossfeedElement))]
[JsonSerializable(typeof(FirfitElement))]
[JsonSerializable(typeof(BiquadElement))]
[JsonSerializable(typeof(ProfileUpdate))]
[JsonSerializable(typeof(ProfileImportPreview))]
[JsonSerializable(typeof(ProfileCatalog))]
[JsonSerializable(typeof(ResponseRequest))]
[JsonSerializable(typeof(ProfileResponse))]
[JsonSerializable(typeof(List<FirImpulse>))]
[JsonSerializable(typeof(FirImpulse))]
[JsonSerializable(typeof(ImpulseUpdate))]
[JsonSerializable(typeof(VariantResponse))]
[JsonSerializable(typeof(SampleRates))]
[JsonSerializable(typeof(ControlSnapshot))]
[JsonSerializable(typeof(LiveSnapshot))]
[JsonSerializable(typeof(SourceSettings.Lms), TypeInfoPropertyName = "SourceSettingsLms")]
[JsonSerializable(typeof(SourceSettings.Roon), TypeInfoPropertyName = "SourceSettingsRoon")]
[JsonSerializable(typeof(SourceSettings.OpenSubsonic), TypeInfoPropertyName = "SourceSettingsOpenSubsonic")]
[JsonSerializable(typeof(SourceSettings.Jellyfin), TypeInfoPropertyName = "SourceSettingsJellyfin")]
[JsonSerializable(typeof(SourceSettings.Plex), TypeInfoPropertyName = "SourceSettingsPlex")]
[JsonSerializable(typeof(SourceUpdate.Lms), TypeInfoPropertyName = "SourceUpdateLms")]
[JsonSerializable(typeof(SourceUpdate.Roon), TypeInfoPropertyName = "SourceUpdateRoon")]
[JsonSerializable(typeof(SourceUpdate.OpenSubsonic), TypeInfoPropertyName = "SourceUpdateOpenSubsonic")]
[JsonSerializable(typeof(SourceUpdate.Jellyfin), TypeInfoPropertyName = "SourceUpdateJellyfin")]
[JsonSerializable(typeof(SourceUpdate.Plex), TypeInfoPropertyName = "SourceUpdatePlex")]
[JsonSerializable(typeof(TransportSettings.SlimProto), TypeInfoPropertyName = "TransportSettingsSlimProto")]
[JsonSerializable(typeof(TransportSettings.Raat), TypeInfoPropertyName = "TransportSettingsRaat")]
[JsonSerializable(typeof(ControlInfo))]
[JsonSerializable(typeof(List<PlayerEntry>))]
[JsonSerializable(typeof(RoonProfilesRequest))]
[JsonSerializable(typeof(List<RoonProfile>))]
[JsonSerializable(typeof(List<MusicLibrary>))]
[JsonSerializable(typeof(List<FoundJellyfinServer>))]
[JsonSerializable(typeof(JellyfinPasswordLogin))]
[JsonSerializable(typeof(JellyfinQuickConnect))]
[JsonSerializable(typeof(JellyfinLogin))]
[JsonSerializable(typeof(PlexPin))]
[JsonSerializable(typeof(PlexLogin))]
[JsonSerializable(typeof(List<PlexServer>))]
[JsonSerializable(typeof(PlexServerChoice))]
[JsonSerializable(typeof(PlayerListLive))]
[JsonSerializable(typeof(PlayerLive))]
[JsonSerializable(typeof(PlayerSnapshot))]
[JsonSerializable(typeof(QueuePage))]
[JsonSerializable(typeof(PlayerCommand))]
[JsonSerializable(typeof(PlaylistEdit))]
[JsonSerializable(typeof(NewPlaylist))]
[JsonSerializable(typeof(Playlist))]
[JsonSerializable(typeof(Page<Artist>), TypeInfoPropertyName = "PageArtist")]
[JsonSerializable(typeof(Page<Album>), TypeInfoPropertyName = "PageAlbum")]
[JsonSerializable(typeof(Page<Track>), TypeInfoPropertyName = "PageTrack")]
[JsonSerializable(typeof(Page<Genre>), TypeInfoPropertyName = "PageGenre")]
[JsonSerializable(typeof(Page<Playlist>), TypeInfoPropertyName = "PagePlaylist")]
[JsonSerializable(typeof(Page<CatalogItem>), TypeInfoPropertyName = "PageCatalogItem")]
[JsonSerializable(typeof(Page<Service>), TypeInfoPropertyName = "PageService")]
[JsonSerializable(typeof(List<IndexLetter>))]
[JsonSerializable(typeof(List<AlbumFormat>))]
[JsonSerializable(typeof(CatalogDetail))]
[JsonSerializable(typeof(CatalogFolder))]
[JsonSerializable(typeof(ArtistDetail))]
[JsonSerializable(typeof(AlbumDetail))]
[JsonSerializable(typeof(AlbumInfo))]
[JsonSerializable(typeof(GenreDetail))]
[JsonSerializable(typeof(PlaylistDetail))]
[JsonSerializable(typeof(ItemPlay))]
[JsonSerializable(typeof(ItemPlayResult))]
public sealed partial class ApiJsonContext : JsonSerializerContext
{
    #region Properties

    /// <summary>
    /// The context with the relaxed encoder: text outside ASCII is written as it is
    /// </summary>
    public static ApiJsonContext Relaxed =>
        field ??= new ApiJsonContext(new JsonSerializerOptions(Default.Options) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

    /// <summary>
    /// The context of a client, which stays able to read a LuxDSP of another version: a member it does not know is
    /// skipped, and one that is missing or null takes the default of its type
    /// </summary>
    public static ApiJsonContext Tolerant =>
        field ??= new ApiJsonContext(new JsonSerializerOptions(Default.Options)
        {
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip,
            RespectNullableAnnotations = false,
            RespectRequiredConstructorParameters = false,
            AllowDuplicateProperties = true,
        });

    #endregion
}
