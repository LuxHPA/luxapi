// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;
using LuxHPA.Api.Json;
using Microsoft.Extensions.Logging.Abstractions;
using System.Net;

namespace LuxHPA.Api.Tests;

/// <summary>
/// The session a client opens by itself, against a LuxDSP that counts the requests
/// </summary>
public sealed class SessionClientTests
{
    #region Fields

    /// <summary>
    /// The requests LuxDSP received, in order
    /// </summary>
    private readonly List<string> _requests = [];

    /// <summary>
    /// LuxDSP asks for a sign-in, as it does through the proxy
    /// </summary>
    private bool _loginRequired;

    /// <summary>
    /// The CSRF token of the only session LuxDSP takes
    /// </summary>
    private string _taken = "none";

    #endregion

    #region Public methods

    /// <summary>
    /// The requests refused together open one session, and are answered on it
    /// </summary>
    [Fact]
    public async Task OpensOneSessionForTheRequestsRefusedTogether()
    {
        Client client = new Client(this.Answer);
        Assert.Equal(SessionOutcome.Open, await client.OpenSessionAsync(CancellationToken.None));
        this._taken = "none";
        this._requests.Clear();
        // The requests wait for each other inside the opening
        client.Opening = Task.Delay(100);

        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => client.SendAsync(HttpMethod.Post, "api/player", null, CancellationToken.None)));

        Assert.Single(this._requests, request => request == "/api/auth/login");
        Assert.Equal(10, this._requests.Count(request => request == "/api/player"));
    }

    /// <summary>
    /// On the home network a session LuxDSP still knows is kept, and otherwise one opens without a password
    /// </summary>
    [Fact]
    public async Task PrefersTheKnownSession()
    {
        Client client = new Client(this.Answer);
        Assert.Equal(SessionOutcome.Open, await client.OpenSessionAsync(CancellationToken.None));
        Assert.Equal(["/api/setup", "/api/auth/login"], this._requests);

        this._requests.Clear();
        client.Known = new AuthSession(true, "known");
        Assert.Equal(SessionOutcome.Open, await client.OpenSessionAsync(CancellationToken.None));
        Assert.Equal(["/api/setup"], this._requests);
        Assert.Equal("known", client.Token);
    }

    /// <summary>
    /// Through the proxy LuxDSP receives no login without a password, which it would count among the wrong ones: the
    /// client opens the session its own way, or the user signs in
    /// </summary>
    [Fact]
    public async Task SendsNoLoginThroughTheProxy()
    {
        Client client = new Client(this.Answer);
        this._loginRequired = true;
        Assert.Equal(SessionOutcome.LoginNeeded, await client.OpenSessionAsync(CancellationToken.None));

        client.Remote = new AuthSession(true, "remote");
        Assert.Equal(SessionOutcome.Open, await client.OpenSessionAsync(CancellationToken.None));

        Assert.Equal("remote", client.Token);
        Assert.Equal(["/api/setup", "/api/setup"], this._requests);
    }

    /// <summary>
    /// A LuxDSP out of reach, or the page of something else at its address, does not answer; a stopped opening is
    /// neither
    /// </summary>
    [Fact]
    public async Task TellsALuxDspThatDoesNotAnswer()
    {
        Client absent = new Client(_ => throw new HttpRequestException("refused"));
        Client other = new Client(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("<html>") });

        Assert.Equal(SessionOutcome.Unreachable, await absent.OpenSessionAsync(CancellationToken.None));
        Assert.Equal(SessionOutcome.Unreachable, await other.OpenSessionAsync(CancellationToken.None));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => absent.OpenSessionAsync(new CancellationToken(true)));
    }

    /// <summary>
    /// A password goes only to the address the user gave it for: with another one taken while the opening waits, nothing
    /// is sent and the opening ends as cancelled
    /// </summary>
    [Fact]
    public async Task SendsNoPasswordToAnotherAddress()
    {
        Client client = new Client(this.Answer);
        TaskCompletionSource before = new TaskCompletionSource();
        client.Opening = before.Task;
        Task<SessionOutcome> opening = client.OpenSessionAsync(CancellationToken.None);
        Task<AuthSession> login = client.LoginAsync("secret");

        client.TakeAnotherAddress(this.Answer);
        before.SetResult();

        await Assert.ThrowsAsync<TaskCanceledException>(() => login);
        Assert.Equal(SessionOutcome.Unreachable, await opening);
        Assert.Equal(["/api/setup"], this._requests);
        Assert.Null(client.Token);

        await client.LoginAsync("secret");
        Assert.Equal(["/api/setup", "/api/auth/login"], this._requests);
    }

    /// <summary>
    /// The session of an address left while LuxDSP answered is not the one of the new address
    /// </summary>
    [Fact]
    public async Task LeavesTheSessionOfTheAddressBefore()
    {
        Client client = null!;
        client = new Client(request =>
        {
            client.TakeAnotherAddress(this.Answer);
            return this.Answer(request);
        });

        await Assert.ThrowsAsync<TaskCanceledException>(() => client.LoginAsync("secret"));
        Assert.Null(client.Token);
    }

    #endregion

    #region Private methods

    /// <summary>
    /// The answer of LuxDSP
    /// </summary>
    /// <param name="request">The request</param>
    /// <returns>The answer</returns>
    private HttpResponseMessage Answer(HttpRequestMessage request)
    {
        string path = request.RequestUri!.AbsolutePath;

        lock (this._requests)
        {
            this._requests.Add(path);
            switch (path)
            {
                case "/api/setup":
                    return Json($"{{\"login_required\":{(this._loginRequired ? "true" : "false")},\"wizard_required\":false}}");
                case "/api/auth/login":
                    this._taken = $"local {this._requests.Count}";
                    return Json($"{{\"authenticated\":true,\"csrf_token\":\"{this._taken}\"}}");
                default:
                    return new HttpResponseMessage(request.Headers.GetValues("X-CSRF-Token").Single() == this._taken ? HttpStatusCode.NoContent : HttpStatusCode.Unauthorized);
            }
        }
    }

    /// <summary>
    /// A successful answer
    /// </summary>
    /// <param name="json">Its body</param>
    /// <returns>The answer</returns>
    private static HttpResponseMessage Json(string json) => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) };

    #endregion

    #region Nested classes

    /// <summary>
    /// A client with the ways in a test gives it
    /// </summary>
    /// <param name="answer">The answer to each request</param>
    private sealed class Client(Func<HttpRequestMessage, HttpResponseMessage> answer)
        : SessionClient(new HttpClient(new Answers(answer)) { BaseAddress = new Uri("http://luxdsp/") }, ApiJsonContext.Tolerant.Options, NullLogger.Instance)
    {
        /// <summary>
        /// Holds the opening of a session
        /// </summary>
        public Task Opening { get; set; } = Task.CompletedTask;

        /// <summary>
        /// The session LuxDSP still knows
        /// </summary>
        public AuthSession? Known { get; set; }

        /// <summary>
        /// The session through the proxy
        /// </summary>
        public AuthSession? Remote { get; set; }

        /// <summary>
        /// The token of the open session
        /// </summary>
        public string? Token => this.CsrfToken;

        /// <summary>
        /// Signs in with a password
        /// </summary>
        /// <param name="password">The password</param>
        /// <returns>The session</returns>
        public Task<AuthSession> LoginAsync(string password) => this.OpenAloneAsync(
            async () => this.Session = await this.RequestSessionAsync("api/auth/login", new LoginRequest(password), CancellationToken.None), CancellationToken.None);

        /// <summary>
        /// Takes the address of another LuxDSP
        /// </summary>
        /// <param name="answers">Its answer to each request</param>
        public void TakeAnotherAddress(Func<HttpRequestMessage, HttpResponseMessage> answers) =>
            this.Http = new HttpClient(new Answers(answers)) { BaseAddress = new Uri("http://other/") };

        /// <inheritdoc />
        protected override async Task<AuthSession?> KnownSessionAsync(CancellationToken cancellationToken)
        {
            await this.Opening;
            return this.Known;
        }

        /// <inheritdoc />
        protected override Task<AuthSession?> OpenRemoteAsync(Uri address, CancellationToken cancellationToken) => Task.FromResult(this.Remote);
    }

    #endregion
}
