// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxHPA.Api.Client;

/// <summary>
/// The settings of a LuxDSP and what its installation fixed at start, over the session of a client
/// </summary>
/// <param name="api">The client, with its session</param>
public sealed class SettingsClient(ApiClient api)
{
    #region Constants

    /// <summary>
    /// The address of the settings
    /// </summary>
    private const string SETTINGS_URI = "api/settings";

    #endregion

    #region Public methods

    /// <summary>
    /// What the installation fixed at start
    /// </summary>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>Version, address, timeouts and engines</returns>
    public Task<SystemInfo> GetSystemAsync(CancellationToken cancellationToken) =>
        api.SendAsync<SystemInfo>(HttpMethod.Get, "api/system", null, cancellationToken);

    /// <summary>
    /// The runtime settings
    /// </summary>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The settings, with their revision</returns>
    public Task<RuntimeSettings> GetSettingsAsync(CancellationToken cancellationToken) =>
        api.SendAsync<RuntimeSettings>(HttpMethod.Get, SETTINGS_URI, null, cancellationToken);

    /// <summary>
    /// Saves the runtime settings
    /// </summary>
    /// <param name="settings">The settings, with the revision they were edited from</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The saved settings</returns>
    public Task<RuntimeSettings> UpdateSettingsAsync(SettingsUpdate settings, CancellationToken cancellationToken) =>
        api.SendAsync<RuntimeSettings>(HttpMethod.Put, SETTINGS_URI, api.Json(settings), cancellationToken);

    /// <summary>
    /// Proposes a music server to the user of LuxDSP, who enters it; the source in force stays
    /// </summary>
    /// <param name="source">The music server</param>
    /// <param name="cancellationToken">Stops the request</param>
    /// <returns>The saved settings, without the proposal when the source in force is that server</returns>
    public Task<RuntimeSettings> ProposeSourceAsync(ProposedSource source, CancellationToken cancellationToken) =>
        api.SendAsync<RuntimeSettings>(
            HttpMethod.Post, $"{SETTINGS_URI}/{source.Kind}-proposal", api.Json(source), cancellationToken);

    #endregion
}
