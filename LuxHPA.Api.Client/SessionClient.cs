// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace LuxHPA.Api.Client;

/// <summary>
/// The music of a LuxDSP over a session the client opens by itself: on the home network LuxDSP gives one without a
/// password, and a client that reaches it through the proxy adds its own way in. One opening at a time replaces the
/// session, so the requests refused together open one
/// </summary>
public abstract class SessionClient : MusicClient
{
    #region Fields

    /// <summary>
    /// The log
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// Lets one opening of the session at a time
    /// </summary>
    private readonly SemaphoreSlim _opening = new SemaphoreSlim(1, 1);

    /// <summary>
    /// The client of the address the opening under way is for
    /// </summary>
    private HttpClient _asked;

    #endregion

    #region Constructor

    /// <summary>
    /// Creates the client, without a session
    /// </summary>
    /// <param name="http">The client of the address of LuxDSP, with its cookies</param>
    /// <param name="json">The options of the JSON context of the API</param>
    /// <param name="logger">The log</param>
    protected SessionClient(HttpClient http, JsonSerializerOptions json, ILogger logger)
        : base(http, json)
    {
        this._logger = logger;
        this._asked = http;
    }

    #endregion

    #region Public methods

    /// <summary>
    /// Whether a request failed because LuxDSP is out of reach, or answers as something else does
    /// </summary>
    /// <param name="error">The failure</param>
    /// <returns>True for a LuxDSP that does not answer; a request the caller stopped looks the same</returns>
    public static bool IsUnanswered(Exception error) => error is HttpRequestException or ApiException or TaskCanceledException;

    /// <summary>
    /// Opens the session, also in place of an open one
    /// </summary>
    /// <param name="cancellationToken">Stops the opening</param>
    /// <returns>How it went</returns>
    public Task<SessionOutcome> OpenSessionAsync(CancellationToken cancellationToken) =>
        this.OpenAloneAsync(() => this.OpenCoreAsync(cancellationToken), cancellationToken);

    /// <summary>
    /// Opens the session in place of the one LuxDSP refused; the first of the requests refused together opens it, and
    /// the others find it open
    /// </summary>
    /// <param name="refused">The session refused; <see langword="null"/> when none was open</param>
    /// <param name="cancellationToken">Stops the opening</param>
    /// <returns>How it went</returns>
    public Task<SessionOutcome> ReplaceSessionAsync(AuthSession? refused, CancellationToken cancellationToken) =>
        this.OpenAloneAsync(
            () => this.Session is not null && !ReferenceEquals(this.Session, refused) ? Task.FromResult(SessionOutcome.Open) : this.OpenCoreAsync(cancellationToken),
            cancellationToken);

    #endregion

    #region Protected methods

    /// <inheritdoc/>
    protected override async Task<bool> RenewAsync(AuthSession? refused, CancellationToken cancellationToken) =>
        await this.ReplaceSessionAsync(refused, cancellationToken) == SessionOutcome.Open;

    /// <inheritdoc/>
    /// <exception cref="TaskCanceledException">The client took another address after the opening was asked</exception>
    protected override HttpClient OpeningHttp() => ReferenceEquals(this.Http, this._asked)
        ? this._asked
        : throw new TaskCanceledException("the address of LuxDSP changed during the opening of the session");

    /// <summary>
    /// Runs an opening of the session while no other one runs. The opening is for the address the client has when it is
    /// asked: once the client takes another one, <see cref="ApiClient.RequestSessionAsync"/> sends nothing and ends as
    /// cancelled
    /// </summary>
    /// <typeparam name="T">How the opening went</typeparam>
    /// <param name="open">The opening</param>
    /// <param name="cancellationToken">Stops the wait for the opening before</param>
    /// <returns>How it went</returns>
    protected async Task<T> OpenAloneAsync<T>(Func<Task<T>> open, CancellationToken cancellationToken)
    {
        HttpClient asked = this.Http;

        await this._opening.WaitAsync(cancellationToken);
        try
        {
            this._asked = asked;
            return await open();
        }
        finally
        {
            this._opening.Release();
        }
    }

    /// <summary>
    /// The session LuxDSP still knows from before the client, as the one of cookies kept on the disk
    /// </summary>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The session, or <see langword="null"/> to open a new one</returns>
    protected virtual Task<AuthSession?> KnownSessionAsync(CancellationToken cancellationToken) => Task.FromResult<AuthSession?>(null);

    /// <summary>
    /// Opens a session through the proxy, where LuxDSP asks for a sign-in, without asking the user
    /// </summary>
    /// <param name="address">The address of LuxDSP</param>
    /// <param name="cancellationToken">Stops the opening</param>
    /// <returns>The session, or <see langword="null"/> when only the sign-in of the user opens one</returns>
    protected virtual Task<AuthSession?> OpenRemoteAsync(Uri address, CancellationToken cancellationToken) => Task.FromResult<AuthSession?>(null);

    #endregion

    #region Private methods

    /// <summary>
    /// Opens the session while no other opening runs: the one LuxDSP still knows, otherwise a local one on the home
    /// network, or the one of <see cref="OpenRemoteAsync"/> through the proxy
    /// </summary>
    /// <param name="cancellationToken">Stops the opening</param>
    /// <returns>How it went</returns>
    private async Task<SessionOutcome> OpenCoreAsync(CancellationToken cancellationToken)
    {
        // What this opening sends is chosen from here on, for the address of now
        this._asked = this.Http;
        if (this._asked.BaseAddress is not Uri address)
            return SessionOutcome.Unreachable;
        try
        {
            SetupState setup = await this.ReadAsync(await this._asked.GetAsync("api/setup", cancellationToken), this.Info<SetupState>(), cancellationToken);
            AuthSession? opened = await this.KnownSessionAsync(cancellationToken);
            // Through the proxy a login without a password counts among the wrong ones, which close the remote access
            if (opened is null)
            {
                opened = setup.LoginRequired
                    ? await this.OpenRemoteAsync(address, cancellationToken)
                    : await this.RequestSessionAsync("api/auth/login", new LoginRequest(string.Empty), cancellationToken);
            }
            if (opened is null)
                return SessionOutcome.LoginNeeded;
            this.Session = opened;
            return SessionOutcome.Open;
        }
        catch (Exception error)
        {
            if (!IsUnanswered(error) || cancellationToken.IsCancellationRequested)
                throw;
            this._logger.LogDebug("LuxDSP session not opened: {Error}", error.Message);
            return SessionOutcome.Unreachable;
        }
    }

    #endregion
}
