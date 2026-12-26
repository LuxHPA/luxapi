// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxHPA.Api.Client;

/// <summary>
/// How the opening of the session went
/// </summary>
public enum SessionOutcome
{
    /// <summary>
    /// The session is open
    /// </summary>
    Open,

    /// <summary>
    /// LuxDSP asks for the sign-in of the user: through the proxy, without another way in of the client
    /// </summary>
    LoginNeeded,

    /// <summary>
    /// LuxDSP did not answer
    /// </summary>
    Unreachable,
}
