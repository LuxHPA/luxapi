// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxHPA.Api.Tests;

/// <summary>
/// The command line of a step as a POSIX shell reads it
/// </summary>
public sealed class CommandLineTests
{
    #region Public methods

    /// <summary>
    /// Safe arguments stay as they are; empty ones, spaces, shell characters and single quotes go in single quotes
    /// </summary>
    [Fact]
    public void ArgumentsAreQuotedOnlyWhenTheShellWouldChangeThem()
    {
        Assert.Equal(
            "/usr/bin/sox -V2 --buffer=8192 -t f32 - 'my file.flac' '' 'it'\\''s' '$HOME' 'a;b' rate -v 96k",
            CommandLine.Posix(["/usr/bin/sox", "-V2", "--buffer=8192", "-t", "f32", "-", "my file.flac", "", "it's", "$HOME", "a;b", "rate", "-v", "96k"]));
    }

    #endregion
}
