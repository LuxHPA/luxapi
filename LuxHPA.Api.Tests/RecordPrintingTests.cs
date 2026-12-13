namespace LuxHPA.Api.Tests;

/// <summary>
/// Pins the text of the records that hold a password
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
        Assert.Equal("LoginRequest { }", new LoginRequest("secret").ToString());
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
