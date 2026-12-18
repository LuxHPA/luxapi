// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LuxHPA.Api.Json;

/// <summary>
/// A socket address as the string <c>IP:port</c>, or <c>[IPv6]:port</c>: the port is required and an IPv4
/// address has its four decimal parts
/// </summary>
public sealed class SocketAddressConverter : JsonConverter<IPEndPoint>
{
    #region Public methods

    /// <summary>
    /// The address in <paramref name="text"/>, or <see langword="null"/> when it is not one
    /// </summary>
    /// <param name="text">The text of the address</param>
    /// <returns>The address, or <see langword="null"/></returns>
    public static IPEndPoint? Parse(string text)
    {
        int separator;
        string host;
        bool bracketed;
        bool dotted;
        string[] parts;

        separator = text.LastIndexOf(':');
        if (separator <= 0)
            return null;

        host = text.Substring(0, separator);
        bracketed = host.StartsWith('[') && host.EndsWith(']');
        parts = host.Split('.');
        dotted = parts.Length == 4;
        foreach (string part in parts)
        {
            if (part.Length == 0 || part.Length > 3 || part.AsSpan().ContainsAnyExceptInRange('0', '9'))
                dotted = false;
        }
        if (!bracketed && !dotted)
            return null;

        return IPEndPoint.TryParse(text, out IPEndPoint? endpoint) ? endpoint : null;
    }

    /// <inheritdoc />
    public override IPEndPoint Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        IPEndPoint? endpoint = Parse(reader.GetString() ?? "");
        if (endpoint is null)
            throw new JsonException("invalid socket address");
        return endpoint;
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, IPEndPoint value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());

    #endregion
}
