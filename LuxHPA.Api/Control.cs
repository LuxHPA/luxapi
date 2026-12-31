// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Json;
using System.Text.Json.Serialization;

namespace LuxHPA.Api;

/// <summary>
/// The state of the control of the music server
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<ControlState>))]
public enum ControlState
{
    /// <summary>
    /// No control: the source plays without one
    /// </summary>
    None,

    /// <summary>
    /// The music server has yet to answer for the first time
    /// </summary>
    Connecting,

    /// <summary>
    /// Connected to the music server
    /// </summary>
    Connected,

    /// <summary>
    /// The music server refused the credentials
    /// </summary>
    CredentialsRejected,

    /// <summary>
    /// The music server cannot be reached, or the connection broke
    /// </summary>
    Unreachable,
}

/// <summary>
/// A LuxDSP player as the music server lists it: an LMS player or a Roon zone
/// </summary>
/// <param name="Id">The id of the player on the music server</param>
/// <param name="Name">The name of the player</param>
/// <param name="Playing">Whether the player plays</param>
/// <param name="LuxDspPlayerId">The id of the LuxDSP player this player of the music server is, the
/// <see cref="PlayerStatus.Id"/> of the player</param>
public sealed record PlayerEntry(
    string Id,
    string Name,
    bool Playing,
    [property: JsonPropertyName("luxdsp_player_id")] string LuxDspPlayerId);

/// <summary>
/// The players of the music server with their revision, as the live channel sends them
/// </summary>
/// <param name="Players">The players</param>
/// <param name="Revision">
/// Grows at every publication of the server, from 1 when the server starts: a client ignores a list or a player whose
/// revision is not above the highest one it has seen
/// </param>
public sealed record PlayerListLive(List<PlayerEntry> Players, ulong Revision);

/// <summary>
/// The followed player with its revision, as the live channel returns it on request
/// </summary>
/// <param name="Snapshot">
/// The player; <see langword="null"/> before the music server told its state, or without a control
/// </param>
/// <param name="Revision">The revision, on the same counter as <see cref="PlayerListLive.Revision"/></param>
public sealed record PlayerLive(PlayerSnapshot? Snapshot, ulong Revision);

/// <summary>
/// What the followed player shows: its state, the current track and the summary of its queue
/// </summary>
/// <param name="Player">The state of the player</param>
/// <param name="NowPlaying">The current track, when there is one</param>
/// <param name="Queue">The summary of the queue</param>
/// <param name="Waveform">
/// The envelope of the current track, when the player is a LuxDSP player whose track LuxDSP measures
/// </param>
/// <param name="Failed">The last track that could not play, for a player whose queue LuxDSP keeps</param>
public sealed record PlayerSnapshot(
    ControlPlayer Player,
    NowPlaying? NowPlaying,
    QueueSummary Queue,
    Waveform? Waveform = null,
    FailedTrack? Failed = null);

/// <summary>
/// The last track a player could not play
/// </summary>
/// <param name="Id">Grows at each failure: a new value is a new failure, also of the same track</param>
/// <param name="Title">The title of the track</param>
public sealed record FailedTrack(ulong Id, string Title);

/// <summary>
/// The envelope of the current track as LuxDSP measured it while the track played: the RMS of each channel against
/// digital full scale every <paramref name="Step"/> seconds from the start of the track, each a byte where 0 is not
/// known, 1 is −40 dBFS or less and 255 is −3 dBFS or more, linear in dB in between. The interfaces draw bars only behind the cursor of the progress, and
/// the thread ahead of it and where a byte is 0
/// </summary>
/// <param name="Track">Grows when the track changes or plays again from its start: a new value starts a new envelope</param>
/// <param name="Step">The seconds of the track each byte covers</param>
/// <param name="Duration">The duration of the track in seconds</param>
/// <param name="Position">The position in the track in seconds when the message was built</param>
/// <param name="Left">The levels of the left channel, base64</param>
/// <param name="Right">The levels of the right channel, base64</param>
public sealed record Waveform(ulong Track, double Step, double Duration, double Position, string Left, string Right);

/// <summary>
/// The state of a player
/// </summary>
/// <param name="Id">The id of the player on the music server</param>
/// <param name="Name">The name of the player</param>
/// <param name="State">Playing, paused, loading or stopped</param>
/// <param name="Commands">The transport commands the player takes now</param>
/// <param name="Shuffle">Whether the queue plays shuffled</param>
/// <param name="Repeat">The repeat mode</param>
/// <param name="Radio">The radio that continues when the queue ends</param>
/// <param name="Volume">The volume</param>
public sealed record ControlPlayer(
    string Id,
    string Name,
    PlayState State,
    List<TransportCommand> Commands,
    bool Shuffle,
    RepeatMode Repeat,
    RadioState Radio,
    PlayerVolume Volume);

/// <summary>
/// What a player does
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<PlayState>))]
public enum PlayState
{
    /// <summary>
    /// Playing
    /// </summary>
    Playing,

    /// <summary>
    /// Paused
    /// </summary>
    Paused,

    /// <summary>
    /// Asked to play, waiting for the audio to start
    /// </summary>
    Loading,

    /// <summary>
    /// Stopped
    /// </summary>
    Stopped,
}

/// <summary>
/// A transport command a player takes
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<TransportCommand>))]
public enum TransportCommand
{
    /// <summary>
    /// Starts playing
    /// </summary>
    Play,

    /// <summary>
    /// Pauses
    /// </summary>
    Pause,

    /// <summary>
    /// Stops
    /// </summary>
    Stop,

    /// <summary>
    /// Goes to the next track
    /// </summary>
    Next,

    /// <summary>
    /// Goes to the start of the track or to the previous one
    /// </summary>
    Previous,

    /// <summary>
    /// Moves within the current track
    /// </summary>
    Seek,
}

/// <summary>
/// The repeat mode of a player
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<RepeatMode>))]
public enum RepeatMode
{
    /// <summary>
    /// No repeat
    /// </summary>
    Off,

    /// <summary>
    /// The current track repeats
    /// </summary>
    One,

    /// <summary>
    /// The whole queue repeats
    /// </summary>
    All,
}

/// <summary>
/// The radio that continues playing similar music when the queue ends
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<RadioState>))]
public enum RadioState
{
    /// <summary>
    /// On
    /// </summary>
    On,

    /// <summary>
    /// Off
    /// </summary>
    Off,

    /// <summary>
    /// The music server has no source for it
    /// </summary>
    Unavailable,
}

/// <summary>
/// The volume of a player, in dB
/// </summary>
/// <param name="Kind">Absolute on a scale, by steps only, or fixed</param>
/// <param name="Value">
/// The level in dB, one of <paramref name="Scale"/>, with <see cref="VolumeKind.Absolute"/>; <see langword="null"/> is
/// silence
/// </param>
/// <param name="Scale">
/// The levels in dB the volume takes, from the lowest position of the control of the music server to the highest, with
/// <see cref="VolumeKind.Absolute"/>; <see langword="null"/> is silence. Each level appears once, so a slider moves
/// over their positions.
/// </param>
/// <param name="Muted">Whether the player is muted</param>
public sealed record PlayerVolume(VolumeKind Kind, double? Value, List<double?>? Scale, bool Muted);

/// <summary>
/// How the volume of a player changes
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<VolumeKind>))]
public enum VolumeKind
{
    /// <summary>
    /// To a value of its scale
    /// </summary>
    Absolute,

    /// <summary>
    /// Only up or down by steps, without a value
    /// </summary>
    Incremental,

    /// <summary>
    /// Not at all
    /// </summary>
    Fixed,
}

/// <summary>
/// The current track of a player
/// </summary>
/// <param name="Line1">The first line, the title</param>
/// <param name="Line2">The second line, the artist</param>
/// <param name="Line3">The third line, the album</param>
/// <param name="Duration">The duration in seconds, when the track has one</param>
/// <param name="Position">The position in seconds when the snapshot was taken</param>
/// <param name="ImageKey">The key of the cover, for <c>/api/images/{key}</c></param>
/// <param name="ArtistImageKey">The key of an image of the artist</param>
/// <param name="Favorite">Whether the track is among the favorites; <see langword="null"/> when it cannot be one</param>
/// <param name="Ref">
/// The reference of the track, for <c>/api/player/{id}/play</c>, where the music server tells it
/// </param>
/// <param name="AlbumRef">The reference of the album, where the music server tells it</param>
/// <param name="ArtistRef">The reference of the artist, where the music server tells it</param>
/// <param name="StartsRadio">The track takes <see cref="ItemAction.StartRadio"/> with <paramref name="Ref"/></param>
public sealed record NowPlaying(
    string Line1,
    string? Line2,
    string? Line3,
    double? Duration,
    double? Position,
    string? ImageKey,
    string? ArtistImageKey,
    bool? Favorite,
    string? Ref,
    string? AlbumRef,
    string? ArtistRef,
    bool StartsRadio);

/// <summary>
/// The summary of the queue of a player; its items come a page at a time
/// </summary>
/// <param name="Count">The number of items</param>
/// <param name="CurrentIndex">The index of the current item</param>
/// <param name="RemainingSeconds">The playing time left in the queue, from the position of the current item</param>
/// <param name="Version">Changes whenever the items change</param>
public sealed record QueueSummary(int Count, int? CurrentIndex, double? RemainingSeconds, string Version);

/// <summary>
/// A page of the queue of a player
/// </summary>
/// <param name="Offset">The index of the first item</param>
/// <param name="Count">The number of items of the queue</param>
/// <param name="Version">The version of the queue the items belong to</param>
/// <param name="Items">The items</param>
public sealed record QueuePage(int Offset, int Count, string Version, List<QueueItem> Items);

/// <summary>
/// An item of a queue
/// </summary>
/// <param name="Id">The id that plays the queue from the item</param>
/// <param name="Line1">The first line, the title</param>
/// <param name="Line2">The second line, the artist</param>
/// <param name="Line3">The third line, the album</param>
/// <param name="Duration">The duration in seconds</param>
/// <param name="ImageKey">The key of the cover</param>
/// <param name="Ref">
/// The reference of the track, for <c>/api/player/{id}/play</c>, where the music server tells it
/// </param>
/// <param name="AlbumRef">The reference of the album, where the music server tells it</param>
/// <param name="ArtistRef">The reference of the artist, where the music server tells it</param>
/// <param name="StartsRadio">The track takes <see cref="ItemAction.StartRadio"/> with <paramref name="Ref"/></param>
public sealed record QueueItem(
    string Id,
    string Line1,
    string? Line2,
    string? Line3,
    double? Duration,
    string? ImageKey,
    string? Ref,
    string? AlbumRef,
    string? ArtistRef,
    bool StartsRadio);

/// <summary>
/// The control of the music server: what it offers beyond the common player, from which the interface decides what
/// to show
/// </summary>
/// <param name="MusicServerName">The name of the music server, as the interfaces show it</param>
/// <param name="State">The state of the connection to the music server</param>
/// <param name="ZoneName">The music server gives the player a name of its own, which the player settings show</param>
/// <param name="EditableQueue">The queue can be reordered, its items removed and every item but the current one cleared</param>
/// <param name="ArtistImage">The current track has an image of the artist</param>
/// <param name="Sorts">
/// The orders each list of the library takes; <see langword="null"/> from a music server that tells none
/// </param>
/// <param name="Indexes">
/// The lists of the library that tell where each initial letter starts; <see langword="null"/> from a music server
/// that tells none
/// </param>
/// <param name="Filters">
/// The lists of the library that take a <c>filter</c>; <see langword="null"/> from a music server that tells none
/// </param>
/// <param name="ShufflePlay">
/// An artist, an album, a genre or a saved playlist of the library takes <see cref="ItemAction.PlayShuffled"/>
/// </param>
/// <param name="AlbumFormats">
/// The pages of albums carry the format only of the albums whose format the music server already read; the others take
/// it from <c>/api/library/albums/formats</c>
/// </param>
/// <param name="Waveforms">
/// The LuxDSP players measure the envelope of their tracks and send it as <see cref="PlayerSnapshot.Waveform"/> and
/// <see cref="PlaybackPresence.Waveform"/>
/// </param>
/// <param name="Services">
/// The music server has online services, which <c>/api/player/{id}/services</c> lists; LuxDSP 0.4.0 has them and does not
/// send the field
/// </param>
/// <param name="Radio">
/// The music server has a radio, which <c>/api/player/{id}/radio</c> opens; LuxDSP 0.4.0 has it and does not send the field
/// </param>
public sealed record ControlInfo(
    [property: JsonPropertyName("server_name")] string MusicServerName,
    ControlState State,
    bool ZoneName,
    bool EditableQueue,
    bool ArtistImage,
    LibrarySorts? Sorts = null,
    LibraryIndexes? Indexes = null,
    LibraryFilters? Filters = null,
    bool ShufflePlay = false,
    bool AlbumFormats = false,
    bool Waveforms = false,
    bool Services = true,
    bool Radio = true);

/// <summary>
/// An order of a list of the library
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<LibrarySort>))]
public enum LibrarySort
{
    /// <summary>
    /// By the name or the title of the item, A to Z
    /// </summary>
    Name,

    /// <summary>
    /// By the artist, A to Z, then by the title
    /// </summary>
    Artist,

    /// <summary>
    /// By the year of release, oldest first, then by the title
    /// </summary>
    Year,

    /// <summary>
    /// By the album, A to Z, then by the disc and the number of the track
    /// </summary>
    Album,

    /// <summary>
    /// By the date the item was added to the library, newest first
    /// </summary>
    Added,

    /// <summary>
    /// By the number of plays, most played first
    /// </summary>
    MostPlayed,
}

/// <summary>
/// The orders each list of the library takes, the first the one the list has without asking; an empty list takes no
/// choice and keeps the order of the music server
/// </summary>
/// <param name="Artists">The orders of the artists</param>
/// <param name="Albums">The orders of the albums</param>
/// <param name="Tracks">The orders of the tracks</param>
/// <param name="Genres">The orders of the genres</param>
/// <param name="Playlists">The orders of the saved playlists</param>
public sealed record LibrarySorts(
    List<LibrarySort> Artists,
    List<LibrarySort> Albums,
    List<LibrarySort> Tracks,
    List<LibrarySort> Genres,
    List<LibrarySort> Playlists);

/// <summary>
/// The lists of the library that tell where each initial letter starts, with
/// <c>/api/library/{list}/index</c>, in each order whose first key is a name or a title; in the other orders, as
/// <see cref="LibrarySort.Year"/>, the list has no letters. The letters are those of the whole list, without a
/// <c>filter</c>.
/// </summary>
/// <param name="Artists">The artists tell it</param>
/// <param name="Albums">The albums tell it</param>
/// <param name="Genres">The genres tell it</param>
public sealed record LibraryIndexes(bool Artists, bool Albums, bool Genres);

/// <summary>
/// The lists of the library that take a <c>filter</c>, the text the names or the titles of their items hold, as the
/// music server matches it; a filtered list may come in the order of relevance of the music server rather than in the
/// order asked
/// </summary>
/// <param name="Artists">The artists take it</param>
/// <param name="Albums">The albums take it</param>
/// <param name="Tracks">The tracks take it</param>
/// <param name="Genres">The genres take it</param>
/// <param name="Playlists">The saved playlists take it</param>
public sealed record LibraryFilters(bool Artists, bool Albums, bool Tracks, bool Genres, bool Playlists);

/// <summary>
/// Where an initial letter starts in a list of the library: the index of its first item in the order asked. The letters
/// are <c>#</c>, for the items before A, and A to Z; a letter without items is left out, and the items after Z belong
/// to Z.
/// </summary>
/// <param name="Letter">The letter</param>
/// <param name="Offset">The index of its first item</param>
public sealed record IndexLetter(string Letter, int Offset);

/// <summary>
/// A command to a player
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(Play), "play")]
[JsonDerivedType(typeof(Pause), "pause")]
[JsonDerivedType(typeof(Stop), "stop")]
[JsonDerivedType(typeof(Next), "next")]
[JsonDerivedType(typeof(Previous), "previous")]
[JsonDerivedType(typeof(Seek), "seek")]
[JsonDerivedType(typeof(SetShuffle), "set_shuffle")]
[JsonDerivedType(typeof(SetRepeat), "set_repeat")]
[JsonDerivedType(typeof(SetRadio), "set_radio")]
[JsonDerivedType(typeof(SetVolume), "set_volume")]
[JsonDerivedType(typeof(StepVolume), "step_volume")]
[JsonDerivedType(typeof(SetMute), "set_mute")]
[JsonDerivedType(typeof(PlayFromQueue), "play_from_queue")]
[JsonDerivedType(typeof(MoveInQueue), "move_in_queue")]
[JsonDerivedType(typeof(RemoveFromQueue), "remove_from_queue")]
[JsonDerivedType(typeof(ClearQueue), "clear_queue")]
[JsonDerivedType(typeof(SaveQueue), "save_queue")]
[JsonDerivedType(typeof(AddFavorite), "add_favorite")]
[JsonDerivedType(typeof(RemoveFavorite), "remove_favorite")]
public abstract record PlayerCommand
{
    /// <summary>
    /// Starts playing
    /// </summary>
    public sealed record Play : PlayerCommand;

    /// <summary>
    /// Pauses
    /// </summary>
    public sealed record Pause : PlayerCommand;

    /// <summary>
    /// Stops
    /// </summary>
    public sealed record Stop : PlayerCommand;

    /// <summary>
    /// Goes to the next track
    /// </summary>
    public sealed record Next : PlayerCommand;

    /// <summary>
    /// Goes to the start of the track or to the previous one
    /// </summary>
    public sealed record Previous : PlayerCommand;

    /// <summary>
    /// Moves within the current track
    /// </summary>
    /// <param name="Seconds">The position from the start of the track</param>
    public sealed record Seek(double Seconds) : PlayerCommand;

    /// <summary>
    /// Turns shuffle on or off
    /// </summary>
    /// <param name="On">Whether the queue plays shuffled</param>
    public sealed record SetShuffle(bool On) : PlayerCommand;

    /// <summary>
    /// Sets the repeat mode
    /// </summary>
    /// <param name="Mode">The mode</param>
    public sealed record SetRepeat(RepeatMode Mode) : PlayerCommand;

    /// <summary>
    /// Turns the radio at the end of the queue on or off
    /// </summary>
    /// <param name="On">Whether the radio continues the queue</param>
    public sealed record SetRadio(bool On) : PlayerCommand;

    /// <summary>
    /// Sets the volume, for <see cref="VolumeKind.Absolute"/>
    /// </summary>
    /// <param name="Value">The level in dB, one of <see cref="PlayerVolume.Scale"/>; <see langword="null"/> is silence</param>
    public sealed record SetVolume(double? Value) : PlayerCommand;

    /// <summary>
    /// Changes the volume by steps
    /// </summary>
    /// <param name="Steps">The steps, positive up and negative down</param>
    public sealed record StepVolume(int Steps) : PlayerCommand;

    /// <summary>
    /// Mutes or unmutes
    /// </summary>
    /// <param name="Muted">Whether the player is muted</param>
    public sealed record SetMute(bool Muted) : PlayerCommand;

    /// <summary>
    /// Plays the queue from an item
    /// </summary>
    /// <param name="ItemId">The <see cref="QueueItem.Id"/></param>
    public sealed record PlayFromQueue(string ItemId) : PlayerCommand;

    /// <summary>
    /// Moves an item of the queue, with <see cref="ControlInfo.EditableQueue"/>
    /// </summary>
    /// <param name="From">The index of the item</param>
    /// <param name="To">The index it moves to</param>
    public sealed record MoveInQueue(int From, int To) : PlayerCommand;

    /// <summary>
    /// Removes an item of the queue, with <see cref="ControlInfo.EditableQueue"/>
    /// </summary>
    /// <param name="Index">The index of the item</param>
    public sealed record RemoveFromQueue(int Index) : PlayerCommand;

    /// <summary>
    /// Removes every item of the queue but the current one, all of them when the queue has no current item, with
    /// <see cref="ControlInfo.EditableQueue"/>; the current item and the playback stay
    /// </summary>
    public sealed record ClearQueue : PlayerCommand;

    /// <summary>
    /// Saves the queue as a playlist
    /// </summary>
    /// <param name="Name">The name of the playlist</param>
    public sealed record SaveQueue(string Name) : PlayerCommand;

    /// <summary>
    /// Adds the current track to the favorites
    /// </summary>
    public sealed record AddFavorite : PlayerCommand;

    /// <summary>
    /// Removes the current track from the favorites
    /// </summary>
    public sealed record RemoveFavorite : PlayerCommand;
}

/// <summary>
/// A change of a saved playlist
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(Rename), "rename")]
[JsonDerivedType(typeof(Delete), "delete")]
[JsonDerivedType(typeof(MoveTrack), "move_track")]
[JsonDerivedType(typeof(RemoveTrack), "remove_track")]
[JsonDerivedType(typeof(AddTracks), "add_tracks")]
public abstract record PlaylistEdit
{
    /// <summary>
    /// Renames the playlist
    /// </summary>
    /// <param name="Name">The new name</param>
    public sealed record Rename(string Name) : PlaylistEdit;

    /// <summary>
    /// Deletes the playlist
    /// </summary>
    public sealed record Delete : PlaylistEdit;

    /// <summary>
    /// Moves a track of the playlist
    /// </summary>
    /// <param name="From">The index of the track</param>
    /// <param name="To">The index it moves to</param>
    public sealed record MoveTrack(int From, int To) : PlaylistEdit;

    /// <summary>
    /// Removes a track of the playlist
    /// </summary>
    /// <param name="Index">The index of the track</param>
    public sealed record RemoveTrack(int Index) : PlaylistEdit;

    /// <summary>
    /// Adds at the end of the playlist the tracks of an item of the library: a track, an album, an artist or a playlist
    /// </summary>
    /// <param name="Ref">The reference of the item</param>
    public sealed record AddTracks(string Ref) : PlaylistEdit;
}

/// <summary>
/// A new empty saved playlist
/// </summary>
/// <param name="Name">The name, which no other playlist has</param>
public sealed record NewPlaylist(string Name);

/// <summary>
/// A page of a list of the music server
/// </summary>
/// <typeparam name="T">The kind of the items</typeparam>
/// <param name="Offset">The index of the first item</param>
/// <param name="Total">The number of items of the whole list</param>
/// <param name="Items">The items</param>
public sealed record Page<T>(int Offset, int Total, List<T> Items);

/// <summary>
/// An artist of the library or of an online service
/// </summary>
/// <param name="Ref">The reference of the artist, which only the music server reads</param>
/// <param name="Name">The name</param>
/// <param name="ImageKey">The key of an image of the artist</param>
/// <param name="StartsRadio">The artist takes <see cref="ItemAction.StartRadio"/></param>
/// <param name="FromService">The artist comes from an online service and opens as a folder of its catalog</param>
public sealed record Artist(string Ref, string Name, string? ImageKey, bool StartsRadio, bool FromService);

/// <summary>
/// An album of the library or of an online service
/// </summary>
/// <param name="Ref">The reference of the album, which only the music server reads</param>
/// <param name="Title">The title</param>
/// <param name="Artist">The artist</param>
/// <param name="Year">The year of release</param>
/// <param name="ImageKey">The key of the cover</param>
/// <param name="StartsRadio">The album takes <see cref="ItemAction.StartRadio"/></param>
/// <param name="FromService">The album comes from an online service and opens as a folder of its catalog</param>
/// <param name="ArtistRef">The reference of the artist, where the music server tells it</param>
/// <param name="Codec">The codec of the tracks, such as <c>FLAC</c>, where the music server tells it</param>
/// <param name="SampleRate">The sample rate in Hz, where the music server tells it</param>
/// <param name="BitDepth">The bits per sample, where the music server tells it</param>
/// <param name="MixedFormats">
/// The tracks have different formats, and the album has none of its own; false where the music server does not tell
/// </param>
public sealed record Album(
    string Ref,
    string Title,
    string? Artist,
    int? Year,
    string? ImageKey,
    bool StartsRadio,
    bool FromService,
    string? ArtistRef,
    string? Codec = null,
    int? SampleRate = null,
    int? BitDepth = null,
    bool MixedFormats = false);

/// <summary>
/// The format of an album of the library, as <c>/api/library/albums/formats</c> answers it; a value the music server
/// does not have is <see langword="null"/>
/// </summary>
/// <param name="Ref">The reference of the album</param>
/// <param name="Codec">The codec of the tracks, such as <c>FLAC</c></param>
/// <param name="SampleRate">The sample rate in Hz</param>
/// <param name="BitDepth">The bits per sample</param>
/// <param name="MixedFormats">The tracks have different formats, and the album has none of its own</param>
public sealed record AlbumFormat(string Ref, string? Codec, int? SampleRate, int? BitDepth, bool MixedFormats);

/// <summary>
/// A track of the library or of an online service
/// </summary>
/// <param name="Ref">The reference of the track, which only the music server reads</param>
/// <param name="Title">The title</param>
/// <param name="Artist">The artist</param>
/// <param name="Album">The album</param>
/// <param name="Duration">The duration in seconds</param>
/// <param name="Number">The number of the track on its album, on its disc on an album of more discs</param>
/// <param name="Disc">The number of the disc of the track on an album of more discs</param>
/// <param name="ImageKey">The key of the cover</param>
/// <param name="StartsRadio">The track takes <see cref="ItemAction.StartRadio"/></param>
/// <param name="AlbumRef">The reference of the album, where the music server tells it</param>
/// <param name="ArtistRef">The reference of the artist, where the music server tells it</param>
/// <param name="FromService">
/// The track comes from an online service and only plays; false from a music server that does not tell
/// </param>
public sealed record Track(
    string Ref,
    string Title,
    string? Artist,
    string? Album,
    double? Duration,
    int? Number,
    int? Disc,
    string? ImageKey,
    bool StartsRadio,
    string? AlbumRef,
    string? ArtistRef,
    bool FromService = false);

/// <summary>
/// A genre of the library
/// </summary>
/// <param name="Ref">The reference of the genre, which only the music server reads</param>
/// <param name="Name">The name</param>
/// <param name="StartsRadio">The genre takes <see cref="ItemAction.StartRadio"/></param>
public sealed record Genre(string Ref, string Name, bool StartsRadio);

/// <summary>
/// A saved playlist, or a playlist of an online service
/// </summary>
/// <param name="Ref">The reference of the playlist, which only the music server reads</param>
/// <param name="Name">The name</param>
/// <param name="TrackCount">The number of its tracks</param>
/// <param name="ImageKey">The key of its image</param>
/// <param name="Editable">The playlist takes <see cref="PlaylistEdit"/></param>
/// <param name="StartsRadio">The playlist takes <see cref="ItemAction.StartRadio"/></param>
/// <param name="FromService">The playlist comes from an online service and opens as a folder of its catalog</param>
public sealed record Playlist(string Ref, string Name, int? TrackCount, string? ImageKey, bool Editable, bool StartsRadio, bool FromService);

/// <summary>
/// An item of a catalog without a type of music, such as the favorites, an online service or the internet radio: a
/// folder, which opens, a content or a station, which play, or the title of the section of the items after it
/// </summary>
/// <param name="Ref">The reference of the item, which only the music server reads</param>
/// <param name="Kind">Folder, content, station or section</param>
/// <param name="Title">The title</param>
/// <param name="Subtitle">The line under the title</param>
/// <param name="ImageKey">The key of its image</param>
/// <param name="Playable">The item takes <see cref="ItemAction.PlayNow"/>; a content and a station always do</param>
/// <param name="Queues">
/// The item, playable, also takes <see cref="ItemAction.PlayNext"/> and <see cref="ItemAction.AddToQueue"/>
/// </param>
/// <param name="Album">The album of the library the item stands for, which opens in place of the item</param>
public sealed record CatalogItem(
    string Ref, CatalogKind Kind, string Title, string? Subtitle, string? ImageKey, bool Playable, bool Queues, Album? Album);

/// <summary>
/// What an item of a catalog is
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<CatalogKind>))]
public enum CatalogKind
{
    /// <summary>
    /// Opens a level of the catalog
    /// </summary>
    Folder,

    /// <summary>
    /// Plays
    /// </summary>
    Content,

    /// <summary>
    /// A station of the internet radio, which plays
    /// </summary>
    Station,

    /// <summary>
    /// The title of the section of the items after it, which neither opens nor plays
    /// </summary>
    Section,
}

/// <summary>
/// An online service or app of the music server
/// </summary>
/// <param name="Ref">The reference of the service, which only the music server reads</param>
/// <param name="Name">The name</param>
public sealed record Service(string Ref, string Name);

/// <summary>
/// The top of a catalog, an online service or the internet radio, with a page of its items
/// </summary>
/// <param name="Items">The page of its items</param>
public sealed record CatalogDetail(Page<CatalogItem> Items);

/// <summary>
/// A folder of a catalog with a page of its items
/// </summary>
/// <param name="Playable">
/// The folder takes <see cref="ItemAction.PlayNow"/>; <see langword="null"/> when the page does not tell, and the item
/// of the folder does
/// </param>
/// <param name="Queues">
/// The folder, playable, also takes <see cref="ItemAction.PlayNext"/> and <see cref="ItemAction.AddToQueue"/>;
/// <see langword="null"/> when the page does not tell
/// </param>
/// <param name="Items">The page of its items</param>
public sealed record CatalogFolder(bool? Playable, bool? Queues, Page<CatalogItem> Items);

/// <summary>
/// An artist with a page of its albums
/// </summary>
/// <param name="Artist">The artist</param>
/// <param name="Albums">The page of its albums</param>
public sealed record ArtistDetail(Artist Artist, Page<Album> Albums);

/// <summary>
/// An album with a page of its tracks, in their order on the album
/// </summary>
/// <param name="Album">The album</param>
/// <param name="Tracks">The page of its tracks</param>
public sealed record AlbumDetail(Album Album, Page<Track> Tracks);

/// <summary>
/// What the music server knows of an album of the library, for its sheet of information; a value the music server
/// does not have is <see langword="null"/>
/// </summary>
/// <param name="Year">The year of release, of the original release where the music server tells it</param>
/// <param name="Duration">The total duration in seconds</param>
/// <param name="Tracks">The number of tracks</param>
/// <param name="Discs">The number of discs</param>
/// <param name="Codec">The codec of the tracks, such as <c>FLAC</c>, when all of them share their format</param>
/// <param name="SampleRate">The sample rate in Hz, when all the tracks share their format</param>
/// <param name="BitDepth">The bits per sample, when all the tracks share their format</param>
/// <param name="MixedFormats">The tracks have different formats, and the album has none of its own</param>
/// <param name="Added">When the album was added to the library</param>
/// <param name="Path">The folder of the files of the album, the one that holds all of them</param>
/// <param name="DynamicRange">The dynamic range in LU, the EBU R128 loudness range of an analysed album</param>
public sealed record AlbumInfo(
    int? Year,
    double? Duration,
    int? Tracks,
    int? Discs,
    string? Codec,
    int? SampleRate,
    int? BitDepth,
    bool MixedFormats,
    DateTimeOffset? Added,
    string? Path,
    double? DynamicRange);

/// <summary>
/// A genre with a page of its albums
/// </summary>
/// <param name="Genre">The genre</param>
/// <param name="Albums">The page of its albums</param>
public sealed record GenreDetail(Genre Genre, Page<Album> Albums);

/// <summary>
/// A saved playlist with a page of its tracks, in their order in the playlist
/// </summary>
/// <param name="Playlist">The playlist</param>
/// <param name="Tracks">The page of its tracks</param>
public sealed record PlaylistDetail(Playlist Playlist, Page<Track> Tracks);

/// <summary>
/// What plays an item on a player
/// </summary>
/// <param name="Ref">The reference of the item: an artist, an album, a track, a genre, a playlist or an item of a catalog</param>
/// <param name="Action">The action</param>
/// <param name="From">
/// With <see cref="ItemAction.PlayNow"/> on an album, a playlist or a folder of a catalog, the index of the item the
/// playing starts from
/// </param>
public sealed record ItemPlay(string Ref, ItemAction Action, int? From = null);

/// <summary>
/// An action on an item that plays
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<ItemAction>))]
public enum ItemAction
{
    /// <summary>
    /// Plays the item now
    /// </summary>
    PlayNow,

    /// <summary>
    /// Plays the item after the current track
    /// </summary>
    PlayNext,

    /// <summary>
    /// Adds the item at the end of the queue
    /// </summary>
    AddToQueue,

    /// <summary>
    /// Starts a radio from the item
    /// </summary>
    StartRadio,

    /// <summary>
    /// Plays the tracks of an artist, an album, a genre or a saved playlist of the library now, shuffled, with
    /// <see cref="ControlInfo.ShufflePlay"/>; the shuffle of the player may stay on
    /// </summary>
    PlayShuffled,
}

/// <summary>
/// What the interface does once an action on an item is carried out
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<ActionOutcome>))]
public enum ActionOutcome
{
    /// <summary>
    /// Nothing
    /// </summary>
    None,

    /// <summary>
    /// Goes to the current track: the item plays
    /// </summary>
    NowPlaying,
}

/// <summary>
/// What an action on an item leads to, as the music server answers it
/// </summary>
/// <param name="Outcome">What the interface does next</param>
public sealed record ItemPlayResult(ActionOutcome Outcome);
