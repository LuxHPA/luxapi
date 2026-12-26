// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxHPA.Api.Presentation;

/// <summary>
/// An action of the menu of an item of the music server: the ones that play it, as <see cref="ItemAction"/>, and the
/// ones of the interface
/// </summary>
public enum MusicAction
{
    /// <summary>
    /// Plays the item now
    /// </summary>
    PlayNow,

    /// <summary>
    /// Plays the item now, shuffled
    /// </summary>
    PlayShuffled,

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
    /// Adds the item to a playlist
    /// </summary>
    AddToPlaylist,

    /// <summary>
    /// Opens the album of the item
    /// </summary>
    GoToAlbum,

    /// <summary>
    /// Opens the artist of the item
    /// </summary>
    GoToArtist,

    /// <summary>
    /// Shows the information of the album
    /// </summary>
    Info,

    /// <summary>
    /// Renames the playlist
    /// </summary>
    Rename,

    /// <summary>
    /// Deletes the playlist
    /// </summary>
    Delete,
}

/// <summary>
/// The actions the menu of each item of the music server offers, in their order. Shuffle is offered where the music
/// server plays an item of its library shuffled, a radio where the item starts one, and the edits of the playlists once
/// the control of the music server is read
/// </summary>
public static class MusicActions
{
    #region Public methods

    /// <summary>
    /// Whether an action takes more than one item at a time
    /// </summary>
    /// <param name="action">The action</param>
    /// <returns>True for those that put the items in the queue or in a playlist, one after the other</returns>
    public static bool TakesMany(MusicAction action) => action is MusicAction.PlayNow or MusicAction.PlayNext or MusicAction.AddToQueue or MusicAction.AddToPlaylist;

    /// <summary>
    /// The key of the text of an action in a menu
    /// </summary>
    /// <param name="action">The action</param>
    /// <returns>The key of the text</returns>
    public static string TextKey(MusicAction action) => action switch
    {
        MusicAction.PlayNow => "player.actions.play_now",
        MusicAction.PlayShuffled => "player.actions.play_shuffled",
        MusicAction.PlayNext => "player.actions.play_next",
        MusicAction.AddToQueue => "player.actions.add_to_queue",
        MusicAction.StartRadio => "player.actions.start_radio",
        MusicAction.AddToPlaylist => "player.addToPlaylist",
        MusicAction.GoToAlbum => "music.goToAlbum",
        MusicAction.GoToArtist => "music.goToArtist",
        MusicAction.Info => "music.info",
        MusicAction.Rename => "player.renamePlaylist",
        MusicAction.Delete => "player.deletePlaylist",
        _ => throw new ArgumentOutOfRangeException(nameof(action), action, null),
    };

    /// <summary>
    /// How an action plays an item
    /// </summary>
    /// <param name="action">The action</param>
    /// <returns>The way of playing; null for an action of the interface</returns>
    public static ItemAction? Plays(MusicAction action) => action switch
    {
        MusicAction.PlayNow => ItemAction.PlayNow,
        MusicAction.PlayShuffled => ItemAction.PlayShuffled,
        MusicAction.PlayNext => ItemAction.PlayNext,
        MusicAction.AddToQueue => ItemAction.AddToQueue,
        MusicAction.StartRadio => ItemAction.StartRadio,
        _ => null,
    };

    /// <summary>
    /// The key of the text that confirms items the page does not show playing
    /// </summary>
    /// <param name="action">The way they were played</param>
    /// <returns>The key of the text; null for what the page shows by itself</returns>
    public static string? PlayedKey(ItemAction action) => action is ItemAction.PlayNext or ItemAction.AddToQueue ? "music.played." + action : null;

    /// <summary>
    /// The key of the text of items that could not be played
    /// </summary>
    /// <param name="action">The way they were to be played</param>
    /// <returns>The key of the text</returns>
    public static string PlayFailedKey(ItemAction action) => "music.playFailed." + action;

    /// <summary>
    /// The actions of an artist
    /// </summary>
    /// <param name="artist">The artist</param>
    /// <param name="info">The control of the music server; null while none is connected</param>
    /// <returns>The actions</returns>
    public static List<MusicAction> Of(Artist artist, ControlInfo? info) =>
        Playing(artist.StartsRadio, !artist.FromService, !artist.FromService, info);

    /// <summary>
    /// The actions of an album, which also go to its artist and, for an album of the library, show its information
    /// </summary>
    /// <param name="album">The album</param>
    /// <param name="info">The control of the music server; null while none is connected</param>
    /// <returns>The actions</returns>
    public static List<MusicAction> Of(Album album, ControlInfo? info)
    {
        List<MusicAction> actions = Playing(album.StartsRadio, !album.FromService, !album.FromService, info);

        actions.Add(MusicAction.GoToArtist);
        if (!album.FromService)
            actions.Add(MusicAction.Info);
        return actions;
    }

    /// <summary>
    /// The actions of a track, which also go to its album and to its artist
    /// </summary>
    /// <param name="track">The track</param>
    /// <param name="info">The control of the music server; null while none is connected</param>
    /// <returns>The actions</returns>
    public static List<MusicAction> Of(Track track, ControlInfo? info) =>
        [.. Playing(track.StartsRadio, false, !track.FromService, info), MusicAction.GoToAlbum, MusicAction.GoToArtist];

    /// <summary>
    /// The actions of a genre
    /// </summary>
    /// <param name="genre">The genre</param>
    /// <param name="info">The control of the music server; null while none is connected</param>
    /// <returns>The actions</returns>
    public static List<MusicAction> Of(Genre genre, ControlInfo? info) => Playing(genre.StartsRadio, true, false, info);

    /// <summary>
    /// The actions of a playlist; one the music server edits is also renamed and deleted
    /// </summary>
    /// <param name="playlist">The playlist</param>
    /// <param name="info">The control of the music server; null while none is connected</param>
    /// <returns>The actions</returns>
    public static List<MusicAction> Of(Playlist playlist, ControlInfo? info)
    {
        List<MusicAction> actions = Playing(playlist.StartsRadio, !playlist.FromService, !playlist.FromService, info);

        if (playlist.Editable && info is not null)
        {
            actions.Add(MusicAction.Rename);
            actions.Add(MusicAction.Delete);
        }
        return actions;
    }

    /// <summary>
    /// The actions of an item of a catalog, as far as the music server plays it and queues it
    /// </summary>
    /// <param name="item">The item</param>
    /// <returns>The actions</returns>
    public static List<MusicAction> Of(CatalogItem item)
    {
        List<MusicAction> actions = new List<MusicAction>();

        if (item.Playable)
            actions.Add(MusicAction.PlayNow);
        if (item.Queues)
        {
            actions.Add(MusicAction.PlayNext);
            actions.Add(MusicAction.AddToQueue);
        }
        return actions;
    }

    /// <summary>
    /// The actions of the current track of a player
    /// </summary>
    /// <param name="track">The track</param>
    /// <returns>The actions</returns>
    public static List<MusicAction> Of(NowPlaying track) => InQueue(track.StartsRadio && track.Ref is not null);

    /// <summary>
    /// The actions of an item of the queue of a player, besides those of the queue
    /// </summary>
    /// <param name="item">The item</param>
    /// <returns>The actions</returns>
    public static List<MusicAction> Of(QueueItem item) => InQueue(item.StartsRadio && item.Ref is not null);

    #endregion

    #region Private methods

    /// <summary>
    /// The actions of a track that is in a queue already
    /// </summary>
    /// <param name="startsRadio">The track starts a radio</param>
    /// <returns>The actions</returns>
    private static List<MusicAction> InQueue(bool startsRadio) =>
        startsRadio ? [MusicAction.GoToAlbum, MusicAction.GoToArtist, MusicAction.StartRadio] : [MusicAction.GoToAlbum, MusicAction.GoToArtist];

    /// <summary>
    /// The actions that play an item, then the one that adds it to a playlist
    /// </summary>
    /// <param name="startsRadio">The item starts a radio</param>
    /// <param name="shuffles">The item is an artist, an album, a genre or a playlist of the library</param>
    /// <param name="addsToPlaylist">The item is a track, an album, an artist or a playlist of the library</param>
    /// <param name="info">The control of the music server; null while none is connected</param>
    /// <returns>The actions</returns>
    private static List<MusicAction> Playing(bool startsRadio, bool shuffles, bool addsToPlaylist, ControlInfo? info)
    {
        List<MusicAction> actions = [MusicAction.PlayNow];

        if (shuffles && info?.ShufflePlay == true)
            actions.Add(MusicAction.PlayShuffled);
        actions.Add(MusicAction.PlayNext);
        actions.Add(MusicAction.AddToQueue);
        if (startsRadio)
            actions.Add(MusicAction.StartRadio);
        if (addsToPlaylist && info is not null)
            actions.Add(MusicAction.AddToPlaylist);
        return actions;
    }

    #endregion
}
