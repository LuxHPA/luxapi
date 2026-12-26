// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Presentation;

namespace LuxHPA.Api.Tests;

/// <summary>
/// The sections the interfaces show by what the control of the music server offers
/// </summary>
public sealed class LibraryLayoutTests
{
    #region Public methods

    /// <summary>
    /// The library has the five lists with the control of the music server, without tracks and playlists otherwise
    /// </summary>
    [Fact]
    public void TheLibraryHasItsListsByTheControl()
    {
        ControlInfo info = new ControlInfo("LMS", ControlState.Connected, false, true, false);

        Assert.Equal([LibrarySection.Artists, LibrarySection.Albums, LibrarySection.Tracks, LibrarySection.Genres, LibrarySection.Playlists], LibraryLayout.Lists(info));
        Assert.Equal([LibrarySection.Artists, LibrarySection.Albums, LibrarySection.Genres], LibraryLayout.Lists(null));
    }

    #endregion
}
