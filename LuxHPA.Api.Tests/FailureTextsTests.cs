// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;
using LuxHPA.Api.Presentation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.Globalization;
using System.Net;

namespace LuxHPA.Api.Tests;

/// <summary>
/// The failures of the requests in the words of the user
/// </summary>
public sealed class FailureTextsTests
{
    #region Public methods

    /// <summary>
    /// A failure carries its cause when the user can act on it, also from what answers in place of LuxDSP
    /// </summary>
    /// <param name="status">The status of the answer; 0 for no answer</param>
    /// <param name="expected">The text</param>
    /// <param name="code">The code of the answer, if any</param>
    [Theory]
    [InlineData(0, "Coda non letta: LuxDSP non risponde")]
    [InlineData(200, "Coda non letta: LuxDSP non risponde")]
    [InlineData(403, "Coda non letta: LuxDSP ha negato l'accesso")]
    [InlineData(404, "Coda non letta: Non più sul server")]
    [InlineData(409, "Coda non letta: Esiste già una playlist con questo nome", "playlist_exists")]
    [InlineData(501, "Coda non letta: Non supportato dal server")]
    [InlineData(500, "Coda non letta")]
    public void TellsTheCauseTheUserCanActOn(int status, string expected, string? code = null)
    {
        using ServiceProvider services = new ServiceCollection().AddLogging().AddLocalization().BuildServiceProvider();
        IStringLocalizer texts = services.GetRequiredService<IStringLocalizer<PresentationTexts>>();
        Exception error = status == 0
            ? new HttpRequestException()
            : new ApiException((HttpStatusCode)status, "refused", code is null ? null : new ErrorBody(code));
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("it");

        Assert.Equal(expected, texts.Failure("Coda non letta", error));
    }

    #endregion
}
