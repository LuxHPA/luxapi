// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;
using LuxHPA.Api.Json;
using System.Net;

namespace LuxHPA.Api.Tests;

/// <summary>
/// The settings read and saved over the session of a client
/// </summary>
public sealed class SettingsClientTests
{
    #region Public methods

    /// <summary>
    /// A save sends the update on the session of the client and gives back the settings saved
    /// </summary>
    [Fact]
    public async Task SavesOnTheSessionOfTheClient()
    {
        const string saved = """{"revision":8,"source":{"kind":"roon","host":"127.0.0.1","transport":{"kind":"slimproto","port":3483},"control":null},"max_pipelines":2,"engine":{"multi_threaded":false,"backend":{"kind":"cpu"}}}""";
        List<string> requests = [];
        SettingsClient settings = new SettingsClient(new Client(request =>
        {
            string token = request.Headers.TryGetValues("X-CSRF-Token", out IEnumerable<string>? values) ? values.Single() : "none";
            requests.Add($"{request.Method} {request.RequestUri!.AbsolutePath} {token}");
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(saved) };
        }));

        RuntimeSettings read = await settings.GetSettingsAsync(CancellationToken.None);
        SourceUpdate source = new SourceUpdate.Roon("127.0.0.1", new TransportSettings.SlimProto(3483), null);
        RuntimeSettings answered = await settings.UpdateSettingsAsync(new SettingsUpdate(read.Revision, source, read.MaxPipelines, read.Engine), CancellationToken.None);

        Assert.Equal(8, answered.Revision);
        Assert.Equal(["GET /api/settings none", "PUT /api/settings open"], requests);
    }

    #endregion

    #region Nested classes

    /// <summary>
    /// A client over the answers of a test, with a session open
    /// </summary>
    private sealed class Client : ApiClient
    {
        /// <summary>
        /// Creates the client
        /// </summary>
        /// <param name="answer">The answer to each request</param>
        public Client(Func<HttpRequestMessage, HttpResponseMessage> answer)
            : base(new HttpClient(new Answers(answer)) { BaseAddress = new Uri("http://luxdsp/") }, ApiJsonContext.Default.Options)
        {
            this.Session = new AuthSession(true, "open");
        }
    }

    #endregion
}
