// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace LuxHPA.Api.Client;

/// <summary>
/// A request answered with an error status, or with a body that is not the expected model
/// </summary>
public sealed class ApiException : Exception
{
    #region Constructor

    /// <summary>
    /// Creates the exception of an answer
    /// </summary>
    /// <param name="status">The status of the answer</param>
    /// <param name="message">The failure, for the log: each client shows it in its own words</param>
    /// <param name="error">The error body of the answer, when it has one</param>
    public ApiException(HttpStatusCode status, string message, ErrorBody? error = null)
        : base(message)
    {
        this.Status = status;
        this.Code = error?.Code;
        this.Parameters = error?.Params;
        this.Issues = error?.Issues ?? [];
    }

    #endregion

    #region Public methods

    /// <summary>
    /// Reads the model of a successful answer
    /// </summary>
    /// <typeparam name="T">The model</typeparam>
    /// <param name="response">An answer of the API</param>
    /// <param name="type">The JSON of the model; the error body is read with the same options</param>
    /// <param name="cancellationToken">Stops the reading</param>
    /// <returns>The model</returns>
    /// <exception cref="ApiException">The answer has an error status, or its body is not the model</exception>
    public static async Task<T> ReadAsync<T>(HttpResponseMessage response, JsonTypeInfo<T> type, CancellationToken cancellationToken)
    {
        await EnsureSuccessAsync(response, type.Options, cancellationToken);
        try
        {
            return await response.Content.ReadFromJsonAsync(type, cancellationToken)
                ?? throw new ApiException(response.StatusCode, $"LuxDSP answered null for {typeof(T).Name}");
        }
        catch (JsonException error)
        {
            throw new ApiException(response.StatusCode, $"the answer is not {typeof(T).Name}: {error.Message}");
        }
    }

    /// <summary>
    /// Fails for an error status, with the error body when LuxDSP wrote one
    /// </summary>
    /// <param name="response">An answer of the API</param>
    /// <param name="json">The JSON of the API</param>
    /// <param name="cancellationToken">Stops the reading</param>
    /// <returns>A task that completes when the status is a success</returns>
    /// <exception cref="ApiException">The answer has an error status</exception>
    public static async Task EnsureSuccessAsync(HttpResponseMessage response, JsonSerializerOptions json, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
            return;

        ErrorBody? body;
        try
        {
            // The JSON of another program can read as an envelope without its error
            body = (await response.Content.ReadFromJsonAsync((JsonTypeInfo<ErrorEnvelope>)json.GetTypeInfo(typeof(ErrorEnvelope)), cancellationToken))?.Error;
        }
        catch (JsonException)
        {
            // A proxy or the host can answer without the error body of the API
            body = null;
        }
        throw new ApiException(response.StatusCode, body?.Code ?? $"LuxDSP answered {(int)response.StatusCode}", body);
    }

    #endregion

    #region Properties

    /// <summary>
    /// The status of the answer
    /// </summary>
    public HttpStatusCode Status { get; }

    /// <summary>
    /// The stable code of the error, when the answer has an error body
    /// </summary>
    public string? Code { get; }

    /// <summary>
    /// The values of the error body the text of the failure is built from, when the answer has them
    /// </summary>
    public IReadOnlyDictionary<string, string>? Parameters { get; }

    /// <summary>
    /// The conversion issues the error body lists
    /// </summary>
    public IReadOnlyList<ConversionIssue> Issues { get; }

    #endregion
}
