// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Text;
using System.Text.Json.Serialization;

namespace LuxHPA.Api;

/// <summary>
/// The access through the proxy: whether a login is possible, and the devices that keep a refresh token
/// </summary>
/// <param name="PasswordSet">The password of the remote access is set</param>
/// <param name="TotpEnabled">The second factor is set</param>
/// <param name="Devices">The devices with a refresh token that is not revoked, the last used first</param>
/// <param name="Locked">
/// The login is closed by too many wrong passwords or codes of all clients, until it is reopened from the home network
/// </param>
public sealed record RemoteAccess(bool PasswordSet, bool TotpEnabled, IReadOnlyList<RemoteDevice> Devices, bool Locked = false);

/// <summary>
/// A device that logged in through the proxy, with the refresh token it keeps
/// </summary>
/// <param name="Id">The id of the device</param>
/// <param name="Name">The name the app sent, or the browser of the login</param>
/// <param name="CreatedAt">When the device logged in</param>
/// <param name="LastUsedAt">When the device last used its session or its refresh token</param>
/// <param name="LastIp">The address the device was last seen from; absent when unknown</param>
public sealed record RemoteDevice(
    string Id,
    string Name,
    DateTimeOffset CreatedAt,
    DateTimeOffset LastUsedAt,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? LastIp = null);

/// <summary>
/// A new secret of the second factor, not saved until a code confirms it
/// </summary>
/// <param name="Secret">The secret of 20 bytes, in Base32</param>
/// <param name="Uri">The <c>otpauth://</c> URI of the secret</param>
/// <param name="QrSvg">The QR code of <paramref name="Uri"/>, as an SVG document</param>
public sealed record TotpSetup(string Secret, string Uri, string QrSvg)
{
    /// <summary>
    /// Lists nothing: the secret never reaches a log
    /// </summary>
    private bool PrintMembers(StringBuilder builder) => false;
}

/// <summary>
/// The confirmation of a new secret of the second factor with a code of the authenticator
/// </summary>
/// <param name="Secret">The secret of <see cref="TotpSetup"/>, in Base32</param>
/// <param name="Code">The code the authenticator shows, six digits</param>
public sealed record TotpActivation(string Secret, string Code)
{
    /// <summary>
    /// Lists nothing: the secret and the code never reach a log
    /// </summary>
    private bool PrintMembers(StringBuilder builder) => false;
}

/// <summary>
/// The new password of the remote access
/// </summary>
/// <param name="Password">The password, not empty</param>
public sealed record PasswordUpdate(string Password)
{
    /// <summary>
    /// Lists nothing: the password never reaches a log
    /// </summary>
    private bool PrintMembers(StringBuilder builder) => false;
}
