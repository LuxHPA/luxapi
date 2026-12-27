// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;
using LuxHPA.Api.Json;
using System.Net;
using System.Text;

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
    /// The page of a proxy leaves the status alone, in place of the error body and of a model
    /// </summary>
    [Theory]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.OK)]
    public async Task ReadsTheAnswersOfAProxy(HttpStatusCode status)
    {
        Client client = new Client(_ => new HttpResponseMessage(status) { Content = new StringContent("<html>", Encoding.UTF8, "text/html") }, renews: false);

        ApiException error = await Assert.ThrowsAsync<ApiException>(() => client.GetAsync("api/setup", ApiJsonContext.Default.SetupState, CancellationToken.None));

        Assert.Equal(status, error.Status);
        Assert.Null(error.Code);
    }

    /// <summary>
    /// An error status with the JSON of another program leaves the status alone, whichever way the client reads the API
    /// </summary>
    /// <param name="body">The body of the answer</param>
    [Theory]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("""{"type":"about:blank","title":"Bad Gateway","status":502}""")]
    public async Task ReadsTheJsonOfAnotherProgram(string body)
    {
        foreach (ApiJsonContext json in new[] { ApiJsonContext.Default, ApiJsonContext.Tolerant })
        {
            using HttpResponseMessage answer = new HttpResponseMessage(HttpStatusCode.BadGateway) { Content = new StringContent(body, Encoding.UTF8, "application/problem+json") };

            ApiException error = await Assert.ThrowsAsync<ApiException>(() => ApiException.EnsureSuccessAsync(answer, json.Options, CancellationToken.None));

            Assert.Equal((HttpStatusCode.BadGateway, null, "LuxDSP answered 502"), (error.Status, error.Code, error.Message));
        }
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

    #endregion
}
