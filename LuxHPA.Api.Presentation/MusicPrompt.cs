// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Localization;

namespace LuxHPA.Api.Presentation;

/// <summary>
/// What an interface asks before it changes a playlist or the queue: the name of the playlist, or a confirmation
/// </summary>
/// <param name="Title">The title</param>
/// <param name="Confirm">The label that confirms</param>
/// <param name="Text">What is lost, for a confirmation; null when a name is asked</param>
public sealed record MusicPrompt(string Title, string Confirm, string? Text = null)
{
    #region Public methods

    /// <summary>
    /// The name of a new playlist
    /// </summary>
    /// <param name="texts">The texts of the application</param>
    /// <returns>The prompt</returns>
    public static MusicPrompt CreatePlaylist(IStringLocalizer texts) => new MusicPrompt(texts["player.newPlaylist"], texts["player.createPlaylist"]);

    /// <summary>
    /// The new name of a playlist
    /// </summary>
    /// <param name="texts">The texts of the application</param>
    /// <returns>The prompt</returns>
    public static MusicPrompt RenamePlaylist(IStringLocalizer texts) =>
        new MusicPrompt(texts["player.renamePlaylistTitle"], texts["player.renamePlaylist"]);

    /// <summary>
    /// The deletion of a playlist
    /// </summary>
    /// <param name="playlist">The playlist</param>
    /// <param name="musicServer">The name of the music server it is deleted from</param>
    /// <param name="texts">The texts of the application</param>
    /// <returns>The prompt</returns>
    public static MusicPrompt DeletePlaylist(Playlist playlist, string musicServer, IStringLocalizer texts) =>
        new MusicPrompt(texts["player.deletePlaylistTitle", playlist.Name], texts["player.deletePlaylist"], texts["player.deletePlaylistText", musicServer]);

    /// <summary>
    /// The name of the playlist the queue is saved as
    /// </summary>
    /// <param name="texts">The texts of the application</param>
    /// <returns>The prompt</returns>
    public static MusicPrompt SaveQueue(IStringLocalizer texts) => new MusicPrompt(texts["player.saveQueueTitle"], texts["common.save"]);

    /// <summary>
    /// The clearing of the queue of a player
    /// </summary>
    /// <param name="player">The player with its queue</param>
    /// <param name="texts">The texts of the application</param>
    /// <returns>The prompt</returns>
    public static MusicPrompt ClearQueue(PlayerSnapshot player, IStringLocalizer texts) =>
        new MusicPrompt(texts["player.clearQueueTitle"], texts["player.clear"], player.Queue.ClearText(player.Player.Name, texts));

    #endregion
}
