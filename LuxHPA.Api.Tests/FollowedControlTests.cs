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
        FollowedControl control = this.Control(false);

        Assert.True(control.Take(ControlState.Connected, 1, CancellationToken.None));
        await this.RunNextAsync();
        Assert.Equal("Server 1", control.Info?.MusicServerName);
        Assert.False(control.Take(ControlState.Connected, 1, CancellationToken.None));

        Assert.True(control.Take(ControlState.Connected, 2, CancellationToken.None));
        Assert.Equal("Server 1", control.Info?.MusicServerName);
        await this.RunNextAsync();
        Assert.Equal("Server 2", control.Info?.MusicServerName);

        control.ReadAgain();
        Assert.True(control.Take(ControlState.Connected, 2, CancellationToken.None));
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
        FollowedControl control = this.Control(false);

        control.Take(ControlState.Connected, 1, CancellationToken.None);
        Action answer = await this.NextAsync();
        Assert.True(control.Take(ControlState.Unreachable, 1, CancellationToken.None));
        answer();

        Assert.Equal(ControlState.Unreachable, control.State);
        Assert.Null(control.Info);
    }

    /// <summary>
    /// A reading that fails is repeated until LuxDSP answers; what was read before goes at the failure or stays until
    /// the answer, as the owner asks
    /// </summary>
    /// <param name="forgets">Whether it goes at the failure</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReadsAgainAfterAFailure(bool forgets)
    {
        FollowedControl control = this.Control(forgets);
        control.Take(ControlState.Connected, 1, CancellationToken.None);
        await this.RunNextAsync();

        this._failures = 1;
        control.Take(ControlState.Connected, 2, CancellationToken.None);
        if (forgets)
        {
            await this.RunNextAsync();
            Assert.Null(control.Info);
        }
        else
        {
            Assert.Equal("Server 1", control.Info?.MusicServerName);
        }
        await this.RunNextAsync();

        Assert.Equal("Server 3", control.Info?.MusicServerName);
    }

    #endregion

    #region Private methods

    /// <summary>
    /// A control on a LuxDSP that counts its answers
    /// </summary>
    /// <param name="forgets">Whether a reading that fails forgets what was read</param>
    /// <returns>The control</returns>
    private FollowedControl Control(bool forgets)
    {
        Client client = new Client(_ =>
        {
            int request = ++this._requests;
            if (this._failures-- > 0)
                return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
            ControlInfo info = new ControlInfo($"Server {request}", ControlState.Connected, false, false, false);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(info, ApiJsonContext.Tolerant.ControlInfo) };
        });

        return new FollowedControl(client, action => this._posted.Writer.TryWrite(action), NullLogger.Instance) { ForgetsOnFailure = forgets };
    }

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
