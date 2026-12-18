// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxHPA.Api.Tests;

/// <summary>
/// Pins the text of the records that hold a password, a token or a secret
/// </summary>
public sealed class RecordPrintingTests
{
    #region Public methods

    /// <summary>
    /// A login lists none of its members
    /// </summary>
    [Fact]
    public void LoginRequestHidesPassword()
    {
        Assert.Equal("LoginRequest { }", new LoginRequest("secret", "123456").ToString());
    }

    /// <summary>
    /// The login of an app lists the name of its device only
    /// </summary>
    [Fact]
    public void LoginRequestListsTheDeviceOnly()
    {
        Assert.Equal("LoginRequest { DeviceName = Pixel 8 }", new LoginRequest("secret", "123456", "Pixel 8").ToString());
    }

    /// <summary>
    /// A refresh lists none of its members
    /// </summary>
    [Fact]
    public void RefreshRequestHidesToken()
    {
        Assert.Equal("RefreshRequest { }", new RefreshRequest("token").ToString());
    }

    /// <summary>
    /// A session lists whether it is open only
    /// </summary>
    [Fact]
    public void AuthSessionHidesTokens()
    {
        Assert.Equal("AuthSession { Authenticated = True }", new AuthSession(true, "csrf", "refresh").ToString());
    }

    /// <summary>
    /// The setup and the activation of the second factor list none of their members
    /// </summary>
    [Fact]
    public void TotpRecordsHideSecret()
    {
        Assert.Equal("TotpSetup { }", new TotpSetup("SECRET", "otpauth://totp/x?secret=SECRET", "<svg/>").ToString());
        Assert.Equal("TotpActivation { }", new TotpActivation("SECRET", "123456").ToString());
    }

    /// <summary>
    /// The new password of the remote access lists none of its members
    /// </summary>
    [Fact]
    public void PasswordUpdateHidesPassword()
    {
        Assert.Equal("PasswordUpdate { }", new PasswordUpdate("secret").ToString());
    }

    /// <summary>
    /// The credentials list the user name only
    /// </summary>
    [Fact]
    public void CredentialsUpdateHidesPassword()
    {
        Assert.Equal("CredentialsUpdate { Username = user }", new CredentialsUpdate("user", "secret").ToString());
    }

    #endregion
}
