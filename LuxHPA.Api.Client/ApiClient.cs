// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace LuxHPA.Api.Client;

/// <summary>
/// The requests to the HTTP API of a LuxDSP and their session: the cookies are those of the <see cref="HttpClient"/>,
/// and the requests that change state carry the CSRF token. A client says how it opens its session again. A failed
/// request throws <see cref="ApiException"/>, or <see cref="HttpRequestException"/> when LuxDSP is out of reach
/// </summary>
public abstract class ApiClient
{
    #region Fields

    /// <summary>
    /// The JSON of the API as the client reads it
    /// </summary>
    private readonly JsonSerializerOptions _json;

    #endregion

    #region Constructor

    /// <summary>
    /// Creates the client
    /// </summary>
    /// <param name="http">The client of the address of LuxDSP, with its cookies</param>
    /// <param name="json">The options of the JSON context of the API</param>
    protected ApiClient(HttpClient http, JsonSerializerOptions json)
    {
        this.Http = http;
        this._json = json;
    }

    #endregion

    #region Public methods

    /// <summary>
    /// Reads a model
    /// </summary>
    /// <typeparam name="T">The model of the answer</typeparam>
    /// <param name="uri">The address, relative to the one of LuxDSP</param>
    /// <param name="type">The JSON of the model</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The model</returns>
    public async Task<T> GetAsync<T>(string uri, JsonTypeInfo<T> type, CancellationToken cancellationToken)
    {
        return await this.ReadAsync(await this.SendCoreAsync(HttpMethod.Get, uri, null, cancellationToken), type, cancellationToken);
    }

    /// <summary>
    /// Sends a request and reads the model of its answer
    /// </summary>
    /// <typeparam name="T">The model of the answer</typeparam>
    /// <param name="method">The method</param>
    /// <param name="uri">The address, relative to the one of LuxDSP</param>
    /// <param name="content">The body, or <see langword="null"/></param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The model of the answer</returns>
    public async Task<T> SendAsync<T>(HttpMethod method, string uri, HttpContent? content, CancellationToken cancellationToken)
    {
        return await this.ReadAsync(await this.SendCoreAsync(method, uri, content, cancellationToken), this.Info<T>(), cancellationToken);
    }

    /// <summary>
    /// Sends a request whose answer has no body to read
    /// </summary>
    /// <param name="method">The method</param>
    /// <param name="uri">The address, relative to the one of LuxDSP</param>
    /// <param name="content">The body, or <see langword="null"/></param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>A task that completes when LuxDSP carried the request out</returns>
    public async Task SendAsync(HttpMethod method, string uri, HttpContent? content, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await this.SendCoreAsync(method, uri, content, cancellationToken);
        await ApiException.EnsureSuccessAsync(response, this._json, cancellationToken);
    }

    /// <summary>
    /// The JSON body of a model
    /// </summary>
    /// <typeparam name="T">The type of the model</typeparam>
    /// <param name="value">The model</param>
    /// <returns>The body</returns>
    public JsonContent Json<T>(T value) => JsonContent.Create(value, this.Info<T>());

    #endregion

    #region Protected methods

    /// <summary>
    /// Asks LuxDSP for a session, with a login or a refresh
    /// </summary>
    /// <typeparam name="T">The type of the request</typeparam>
    /// <param name="uri">The address of the login or of the refresh</param>
    /// <param name="request">The request</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The session, which the client uses once it is in <see cref="Session"/></returns>
    protected async Task<AuthSession> RequestSessionAsync<T>(string uri, T request, CancellationToken cancellationToken)
    {
        AuthSession opened = await this.ReadAsync(await this.OpeningHttp().PostAsync(uri, this.Json(request), cancellationToken), this.Info<AuthSession>(), cancellationToken);

        // The address can change while LuxDSP answers: the session of the one before is left out
        this.OpeningHttp();
        return opened;
    }

    /// <summary>
    /// The client that carries the request of a session, whose password or refresh token is for its address alone
    /// </summary>
    /// <returns>The client</returns>
    protected virtual HttpClient OpeningHttp() => this.Http;

    /// <summary>
    /// Sends a request, and again, once, when <see cref="RenewAsync"/> opened another session in place of the one LuxDSP
    /// refused
    /// </summary>
    /// <param name="request">Makes the request, at each attempt</param>
    /// <param name="completion">When the answer is there: with its body read, or with its headers alone</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The answer, which the caller disposes</returns>
    protected async Task<HttpResponseMessage> SendRenewingAsync(Func<HttpRequestMessage> request, HttpCompletionOption completion, CancellationToken cancellationToken)
    {
        for (int attempt = 0; ; attempt++)
        {
            AuthSession? session = this.Session;
            HttpResponseMessage response = await this.Http.SendAsync(request(), completion, cancellationToken);
            if (response.StatusCode != HttpStatusCode.Unauthorized || attempt > 0 || !await this.RenewAsync(session, cancellationToken))
                return response;
            response.Dispose();
        }
    }

    /// <summary>
    /// Reads the model of an answer, which it disposes
    /// </summary>
    /// <typeparam name="T">The model</typeparam>
    /// <param name="response">The answer</param>
    /// <param name="type">The JSON of the model</param>
    /// <param name="cancellationToken">Stops the reading</param>
    /// <returns>The model</returns>
    protected async Task<T> ReadAsync<T>(HttpResponseMessage response, JsonTypeInfo<T> type, CancellationToken cancellationToken)
    {
        using (response)
        {
            return await ApiException.ReadAsync(response, type, cancellationToken);
        }
    }

    /// <summary>
    /// LuxDSP refused the session of a request, which is sent again, once, on a session opened since
    /// </summary>
    /// <param name="refused">The session of the request; <see langword="null"/> when none was open</param>
    /// <param name="cancellationToken">Stops the opening of a session</param>
    /// <returns>Whether another session is open; the refusal reaches the caller of the request otherwise</returns>
    protected virtual Task<bool> RenewAsync(AuthSession? refused, CancellationToken cancellationToken) => Task.FromResult(false);

    /// <summary>
    /// The metadata of a model in the JSON of the client
    /// </summary>
    /// <typeparam name="T">The model</typeparam>
    /// <returns>Its metadata</returns>
    protected JsonTypeInfo<T> Info<T>() => (JsonTypeInfo<T>)this._json.GetTypeInfo(typeof(T));

    #endregion

    #region Private methods

    /// <summary>
    /// Sends a request, with the CSRF token when it changes state
    /// </summary>
    /// <param name="method">The method</param>
    /// <param name="uri">The address, relative to the one of LuxDSP</param>
    /// <param name="content">The body, or <see langword="null"/></param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The answer, which the caller disposes</returns>
    private Task<HttpResponseMessage> SendCoreAsync(HttpMethod method, string uri, HttpContent? content, CancellationToken cancellationToken)
    {
        return this.SendRenewingAsync(() =>
        {
            // The request stays undisposed: disposing it disposes the content, which the second attempt sends again
            HttpRequestMessage request = new HttpRequestMessage(method, uri) { Content = content };
            string? csrfToken = this.CsrfToken;
            if (method != HttpMethod.Get && csrfToken is not null)
                request.Headers.Add("X-CSRF-Token", csrfToken);
            return request;
        }, HttpCompletionOption.ResponseContentRead, cancellationToken);
    }

    #endregion

    #region Properties

    /// <summary>
    /// The client of the address of LuxDSP, with its cookies
    /// </summary>
    protected HttpClient Http { get; set; }

    /// <summary>
    /// The session the client opened; <see langword="null"/> before the first
    /// </summary>
    protected AuthSession? Session { get; set; }

    /// <summary>
    /// The CSRF token of the session, which the requests that change state carry
    /// </summary>
    protected virtual string? CsrfToken => this.Session?.CsrfToken;

    #endregion
}
