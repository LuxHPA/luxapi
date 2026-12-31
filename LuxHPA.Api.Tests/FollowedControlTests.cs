// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;
using LuxHPA.Api.Json;
using LuxHPA.Api.Live;
using Microsoft.Extensions.Logging.Abstractions;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Channels;

namespace LuxHPA.Api.Tests;

/// <summary>
/// What the music server offers, read as its control connects, changes and fails to answer
/// </summary>
public sealed class FollowedControlTests
{
    #region Constants

    /// <summary>
    /// The longest wait for a reading, over the first delays of the retries
    /// </summary>
    private const int PATIENCE_SECONDS = 20;

    #endregion

    #region Fields

    /// <summary>
    /// What the readings hand over to the owner, in order
    /// </summary>
    private readonly Channel<Action> _posted = Channel.CreateUnbounded<Action>();

    /// <summary>
    /// The readings that fail before LuxDSP answers
    /// </summary>
    private int _failures;

    /// <summary>
    /// The readings LuxDSP received; each answer names the music server with its count
    /// </summary>
    private int _requests;

    #endregion

    #region Public methods

    /// <summary>
    /// What a connected music server offers is read once, and again when the settings change or the owner reads its
    /// state again
    /// </summary>
    [Fact]
    public async Task ReadsOnceForEachMusicServer()
    {
        FollowedControl control = this.Control();

        Assert.True(control.Take(Header(ControlState.Connected, 1), CancellationToken.None));
        await this.RunNextAsync();
        Assert.Equal("Server 1", control.Info?.MusicServerName);
        Assert.False(control.Take(Header(ControlState.Connected, 1), CancellationToken.None));

        Assert.True(control.Take(Header(ControlState.Connected, 2), CancellationToken.None));
        Assert.Equal("Server 1", control.Info?.MusicServerName);
        await this.RunNextAsync();
        Assert.Equal("Server 2", control.Info?.MusicServerName);

        control.ReadAgain();
        Assert.True(control.Take(Header(ControlState.Connected, 2), CancellationToken.None));
        await this.RunNextAsync();
        Assert.Equal("Server 3", control.Info?.MusicServerName);
        Assert.Equal(3, this._requests);
    }

    /// <summary>
    /// A control that is not connected offers nothing, and the answer that comes meanwhile is dropped
    /// </summary>
    [Fact]
    public async Task DropsTheAnswerOfAControlThatWent()
    {
        FollowedControl control = this.Control();

        control.Take(Header(ControlState.Connected, 1), CancellationToken.None);
        Action answer = await this.NextAsync();
        Assert.True(control.Take(Header(ControlState.Unreachable, 1), CancellationToken.None));
        answer();

        Assert.Equal(ControlState.Unreachable, control.State);
        Assert.Null(control.Info);
    }

    /// <summary>
    /// A reading that fails is repeated until LuxDSP answers, and what was read before stays until the answer
    /// </summary>
    [Fact]
    public async Task ReadsAgainAfterAFailure()
    {
        FollowedControl control = this.Control();
        control.Take(Header(ControlState.Connected, 1), CancellationToken.None);
        await this.RunNextAsync();

        this._failures = 1;
        control.Take(Header(ControlState.Connected, 2), CancellationToken.None);
        Action answer = await this.NextAsync();
        Assert.Equal("Server 1", control.Info?.MusicServerName);
        answer();

        Assert.Equal("Server 3", control.Info?.MusicServerName);
    }

    /// <summary>
    /// What a music server offers goes as soon as the settings name another one, and stays for other settings of the
    /// same one
    /// </summary>
    /// <param name="kept">Whether it stays</param>
    /// <param name="host">The host of the new settings</param>
    /// <param name="port">The port of the control of the new settings</param>
    /// <param name="username">The user of the new settings</param>
    [Theory]
    [InlineData(true, "music", 9000, "me")]
    [InlineData(false, "other", 9000, null)]
    [InlineData(false, "music", 9001, null)]
    public async Task ForgetsAnotherMusicServer(bool kept, string host, int port, string? username)
    {
        FollowedControl control = this.Control();
        control.Take(Header(ControlState.Connected, 1, Lms("music", 9000)), CancellationToken.None);
        await this.RunNextAsync();

        control.Take(Header(ControlState.Connected, 2, Lms(host, (ushort)port, username)), CancellationToken.None);
        Assert.Equal(kept ? "Server 1" : null, control.Info?.MusicServerName);
        await this.RunNextAsync();

        Assert.Equal("Server 2", control.Info?.MusicServerName);
    }

    #endregion

    #region Private methods

    /// <summary>
    /// A control on a LuxDSP that counts its answers
    /// </summary>
    /// <returns>The control</returns>
    private FollowedControl Control()
    {
        Client client = new Client(_ =>
        {
            int request = ++this._requests;
            if (this._failures-- > 0)
                return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
            ControlInfo info = new ControlInfo($"Server {request}", ControlState.Connected, false, false, false);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(info, ApiJsonContext.Tolerant.ControlInfo) };
        });

        return new FollowedControl(client, action => this._posted.Writer.TryWrite(action), NullLogger.Instance);
    }

    /// <summary>
    /// A state of the control
    /// </summary>
    /// <param name="state">The state</param>
    /// <param name="settings">The revision of the settings</param>
    /// <param name="source">The music server they name</param>
    /// <returns>The header of its control plane</returns>
    private static ControlHeader Header(ControlState state, long settings, SourceSettings? source = null) =>
        new ControlHeader(new SettingsHeader(settings, source), state);

    /// <summary>
    /// An LMS
    /// </summary>
    /// <param name="host">Its host</param>
    /// <param name="port">The port of its web interface</param>
    /// <param name="username">The user of its password protection; <see langword="null"/> without it</param>
    /// <returns>The music server</returns>
    private static SourceSettings Lms(string host, ushort port, string? username = null) =>
        new SourceSettings.Lms(
            host, new TransportSettings.SlimProto(3483),
            new LmsControl(port, username is null ? null : new LmsUser(username)));

    /// <summary>
    /// What the next reading hands over
    /// </summary>
    /// <returns>The change</returns>
    private Task<Action> NextAsync() => this._posted.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(PATIENCE_SECONDS));

    /// <summary>
    /// Runs what the next reading hands over
    /// </summary>
    private async Task RunNextAsync() => (await this.NextAsync())();

    #endregion

    #region Nested classes

    /// <summary>
    /// The API of a LuxDSP
    /// </summary>
    /// <param name="answer">Its answer to each request</param>
    private sealed class Client(Func<HttpRequestMessage, HttpResponseMessage> answer)
        : MusicClient(new HttpClient(new Answers(answer)) { BaseAddress = new Uri("http://luxdsp/") }, ApiJsonContext.Tolerant.Options);

    #endregion
}
