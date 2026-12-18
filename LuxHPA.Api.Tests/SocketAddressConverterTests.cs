// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Json;
using System.Net;
using System.Text.Json;

namespace LuxHPA.Api.Tests;

/// <summary>
/// Pins the addresses <see cref="SocketAddressConverter.Parse"/> accepts
/// </summary>
public sealed class SocketAddressConverterTests
{
    #region Public methods

    /// <summary>
    /// An IPv4 address with its four parts, or a bracketed IPv6 address, with a port
    /// </summary>
    /// <param name="text">The text parsed</param>
    /// <param name="expected">The address expected</param>
    [Theory]
    [InlineData("1.2.3.4:80", "1.2.3.4:80")]
    [InlineData("[::1]:80", "[::1]:80")]
    [InlineData("01.2.3.4:5", "1.2.3.4:5")]
    public void ParsesAddress(string text, string expected)
    {
        IPEndPoint? endpoint = SocketAddressConverter.Parse(text);

        Assert.Equal(expected, endpoint!.ToString());
    }

    /// <summary>
    /// Any other text is no address
    /// </summary>
    /// <param name="text">The text parsed</param>
    [Theory]
    [InlineData("::1:80")]
    [InlineData("1.2.3:80")]
    [InlineData("1.2.3.4")]
    [InlineData("host:80")]
    [InlineData("1.2.3.4:70000")]
    [InlineData("1.2.3.4444:5")]
    [InlineData(":80")]
    [InlineData("[::1]")]
    public void RefusesOtherText(string text)
    {
        Assert.Null(SocketAddressConverter.Parse(text));
    }

    /// <summary>
    /// An address is written and read as its text
    /// </summary>
    [Fact]
    public void RoundTripsAddress()
    {
        IPEndPoint? endpoint = JsonSerializer.Deserialize("\"[::1]:9000\"", ApiJsonContext.Default.IPEndPoint);

        Assert.Equal("\"[::1]:9000\"", JsonSerializer.Serialize(endpoint!, ApiJsonContext.Default.IPEndPoint));
    }

    /// <summary>
    /// Text that is no address is refused
    /// </summary>
    [Fact]
    public void RefusesInvalidAddress()
    {
        JsonException exception = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize("\"host:80\"", ApiJsonContext.Default.IPEndPoint));

        Assert.Equal("invalid socket address", exception.Message);
    }

    #endregion
}
