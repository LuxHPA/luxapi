// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;

namespace LuxHPA.Api.Tests;

/// <summary>
/// The address of LuxDSP as a host and a port
/// </summary>
public sealed class LuxDspAddressTests
{
    #region Public methods

    /// <summary>
    /// An address is written as LuxPlayer reads it, and read back the same
    /// </summary>
    /// <param name="host">The host typed</param>
    /// <param name="port">The port typed</param>
    /// <param name="expected">The value of the option</param>
    [Theory]
    [InlineData(" luxdsp ", "8790", "luxdsp:8790")]
    [InlineData("lux-studio.local", " 9000 ", "lux-studio.local:9000")]
    [InlineData("192.168.20.5", "65535", "192.168.20.5:65535")]
    [InlineData("2001:DB8:0::5", "8790", "[2001:db8::5]:8790")]
    [InlineData("[2001:db8::5]", "1", "[2001:db8::5]:1")]
    public void AddressIsWrittenForThePlayer(string host, string port, string expected)
    {
        LuxDspAddress address = LuxDspAddress.Create(host, port)!;

        Assert.Equal(expected, address.ToString());
        Assert.Equal(new Uri($"http://{expected}/"), address.Root);
        Assert.Equal(address, LuxDspAddress.Parse(expected));
    }

    /// <summary>
    /// What the player would read otherwise, or could break the environment file, is refused
    /// </summary>
    /// <param name="host">The host typed</param>
    /// <param name="port">The port typed</param>
    [Theory]
    [InlineData("", "8790")]
    [InlineData("192.168.20", "8790")]
    [InlineData("192.168.20.300", "8790")]
    [InlineData("192.168.020.5", "8790")]
    [InlineData("20", "8790")]
    [InlineData("fe80::1%3", "8790")]
    [InlineData("[2001:db8::5]:9000", "8790")]
    [InlineData("2001:db8::5/64", "8790")]
    [InlineData("luxdsp:9000", "8790")]
    [InlineData("ws://luxdsp", "8790")]
    [InlineData("luxdsp -f /etc/passwd", "8790")]
    [InlineData("luxdsp\nLD_PRELOAD=x", "8790")]
    [InlineData("-l", "8790")]
    [InlineData("\"luxdsp", "8790")]
    [InlineData("luxdsp\\", "8790")]
    [InlineData("luxdsp", "")]
    [InlineData("luxdsp", "0")]
    [InlineData("luxdsp", "65536")]
    [InlineData("luxdsp", "+80")]
    [InlineData("luxdsp", "80 -l")]
    public void OtherTextIsRefused(string host, string port)
    {
        Assert.Null(LuxDspAddress.Create(host, port));
    }

    #endregion
}
