// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;
using LuxHPA.Api.Json;
using System.Net;
using System.Text;
using System.Text.Json;

namespace LuxHPA.Api.Tests;

/// <summary>
/// The session of the requests and the failures of their answers
/// </summary>
public sealed class ApiClientTests
{
    #region Public methods

    /// <summary>
    /// A request refused by its session is sent again, once, whole and with the token of the new session
    /// </summary>
    [Fact]
    public async Task SendsAgainOnTheNewSession()
    {
        List<string> requests = [];
        Client client = new Client(request =>
        {
            string token = request.Headers.GetValues("X-CSRF-Token").Single();
            requests.Add(token + " " + request.Content!.ReadAsStringAsync().Result);
            return new HttpResponseMessage(token == "old" ? HttpStatusCode.Unauthorized : HttpStatusCode.NoContent);
        }, renews: true);

        await client.SendAsync(HttpMethod.Post, "api/playlists", client.Json(new NewPlaylist("Jazz")), CancellationToken.None);

        Assert.Equal(["old {\"name\":\"Jazz\"}", "new {\"name\":\"Jazz\"}"], requests);
    }

    /// <summary>
    /// Without another session the refusal reaches the caller, with one request
    /// </summary>
    [Fact]
    public async Task ReportsTheRefusalWithoutAnotherSession()
    {
        int requests = 0;
        Client client = new Client(_ =>
        {
            requests++;
            return new HttpResponseMessage(HttpStatusCode.Unauthorized) { Content = new StringContent("{\"error\":{\"code\":\"unauthorized\"}}") };
        }, renews: false);

        ApiException error = await Assert.ThrowsAsync<ApiException>(() => client.GetAsync("api/setup", ApiJsonContext.Default.SetupState, CancellationToken.None));

        Assert.Equal((HttpStatusCode.Unauthorized, "unauthorized", 1), (error.Status, error.Code, requests));
    }

    /// <summary>
    /// The page of a proxy in place of the error body leaves the status alone, and in place of a model is no model
    /// </summary>
    [Fact]
    public async Task ReadsTheAnswersOfAProxy()
    {
        HttpStatusCode status = HttpStatusCode.BadGateway;
        Client client = new Client(_ => new HttpResponseMessage(status) { Content = new StringContent("<html>", Encoding.UTF8, "text/html") }, renews: false);

        ApiException error = await Assert.ThrowsAsync<ApiException>(() => client.GetAsync("api/setup", ApiJsonContext.Default.SetupState, CancellationToken.None));
        status = HttpStatusCode.OK;
        await Assert.ThrowsAsync<JsonException>(() => client.GetAsync("api/setup", ApiJsonContext.Default.SetupState, CancellationToken.None));

        Assert.Equal(HttpStatusCode.BadGateway, error.Status);
        Assert.Null(error.Code);
    }

    #endregion

    #region Nested classes

    /// <summary>
    /// A client over the answers of a test, with a session open
    /// </summary>
    private sealed class Client : ApiClient
    {
        /// <summary>
        /// Another session opens in place of a refused one
        /// </summary>
        private readonly bool _renews;

        /// <summary>
        /// Creates the client
        /// </summary>
        /// <param name="answer">The answer to each request</param>
        /// <param name="renews">Another session opens in place of a refused one</param>
        public Client(Func<HttpRequestMessage, HttpResponseMessage> answer, bool renews)
            : base(new HttpClient(new Answers(answer)) { BaseAddress = new Uri("http://luxdsp/") }, ApiJsonContext.Default.Options)
        {
            this._renews = renews;
            this.Session = new AuthSession(true, "old");
        }

        /// <inheritdoc />
        protected override Task<bool> RenewAsync(AuthSession? refused, CancellationToken cancellationToken)
        {
            if (this._renews)
                this.Session = new AuthSession(true, "new");
            return Task.FromResult(this._renews);
        }
    }

    /// <summary>
    /// The answers of a test
    /// </summary>
    /// <param name="answer">The answer to each request</param>
    private sealed class Answers(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        /// <inheritdoc />
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(answer(request));
    }

    #endregion
}
