// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Globalization;
using System.Net;

namespace LuxHPA.Api.Client;

/// <summary>
/// The address of a LuxDSP server: a DNS name, an IPv4 or an IPv6 address, and a port. The <c>-w</c> option of LuxPlayer
/// takes it as <see cref="ToString"/> writes it, and also a host alone or a URL
/// </summary>
public sealed record LuxDspAddress
{
    #region Constants

    /// <summary>
    /// The port LuxDSP listens on unless its owner changed it
    /// </summary>
    public const int DefaultPort = 8790;

    #endregion

    #region Constructor

    /// <summary>
    /// Creates an address from a host and a port already read
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="port">The port</param>
    private LuxDspAddress(string host, int port)
    {
        this.Host = host;
        this.Port = port;
    }

    #endregion

    #region Public methods

    /// <summary>
    /// The address of a host and a port as typed
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="port">The port</param>
    /// <returns>The address, or <see langword="null"/> when the host or the port is not valid</returns>
    public static LuxDspAddress? Create(string? host, string? port) =>
        ReadHost(host) is string name && ReadPort(port) is int number ? new LuxDspAddress(name, number) : null;

    /// <summary>
    /// Reads an address as <see cref="ToString"/> writes it
    /// </summary>
    /// <param name="text">The text</param>
    /// <returns>The address, or <see langword="null"/> when the text is not one</returns>
    public static LuxDspAddress? Parse(string text)
    {
        int colon = text.LastIndexOf(':');
        return colon < 0 ? null : Create(text[..colon], text[(colon + 1)..]);
    }

    /// <summary>
    /// Reads a host: a DNS name in ASCII, an IPv4 address of four decimal numbers without leading zeros, which would make
    /// them octal, or an IPv6 address without a zone, whose number can change at every boot. A name that ends with a number
    /// is an IPv4 address badly written
    /// </summary>
    /// <param name="text">The host as typed</param>
    /// <returns>The host, an IPv6 address in its canonical form, or <see langword="null"/> when it is not valid</returns>
    public static string? ReadHost(string? text)
    {
        string host = text?.Trim() ?? string.Empty;
        return Uri.CheckHostName(host) switch
        {
            UriHostNameType.IPv4 when IPAddress.Parse(host).ToString() == host => host,
            UriHostNameType.IPv6 when !host.Contains('%') && IPAddress.TryParse(host, out IPAddress? address) => address.ToString(),
            UriHostNameType.Dns when host.All(char.IsAscii) && !host.TrimEnd('.').Split('.')[^1].All(char.IsAsciiDigit) => host,
            _ => null,
        };
    }

    /// <summary>
    /// Reads a port
    /// </summary>
    /// <param name="text">The port as typed</param>
    /// <returns>The port, or <see langword="null"/> when it is not one from 1 to 65535</returns>
    public static int? ReadPort(string? text) =>
        ushort.TryParse(text?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out ushort port) && port > 0 ? port : null;

    /// <summary>
    /// The address as the value of <c>-w</c>, an IPv6 address in brackets
    /// </summary>
    /// <returns>The text</returns>
    public override string ToString() => this.Host.Contains(':') ? $"[{this.Host}]:{this.Port}" : $"{this.Host}:{this.Port}";

    #endregion

    #region Properties

    /// <summary>
    /// The DNS name or the IP address
    /// </summary>
    public string Host { get; }

    /// <summary>
    /// The port
    /// </summary>
    public int Port { get; }

    /// <summary>
    /// The root of the HTTP API at the address
    /// </summary>
    public Uri Root => new Uri($"http://{this}/");

    #endregion
}
