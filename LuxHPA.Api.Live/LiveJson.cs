// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LuxHPA.Api.Live;

/// <summary>
/// The state of the control of a control plane, read alone from a message of the hub with the settings that name the
/// music server
/// </summary>
/// <param name="Settings">The settings that name the music server</param>
/// <param name="Control">The state of the control</param>
public sealed record ControlHeader(SettingsHeader Settings, ControlState Control)
{
    #region Public methods

    /// <summary>
    /// The header of a control plane read whole
    /// </summary>
    /// <param name="snapshot">The control plane</param>
    /// <returns>The header</returns>
    public static ControlHeader Of(ControlSnapshot snapshot) =>
        new ControlHeader(new SettingsHeader(snapshot.Settings.Revision, snapshot.Settings.Source), snapshot.Control);

    #endregion
}

/// <summary>
/// The revision of the runtime settings with the music server, read alone
/// </summary>
/// <param name="Revision">The revision</param>
/// <param name="Source">The music server; <see langword="null"/> until one is configured</param>
public sealed record SettingsHeader(long Revision, SourceSettings? Source);

/// <summary>
/// The JSON of the messages of the hub: the models of LuxHPA.Api and <see cref="ControlHeader"/>
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[JsonSerializable(typeof(ControlHeader))]
public sealed partial class LiveJsonContext : JsonSerializerContext
{
    #region Properties

    /// <summary>
    /// The options of <see cref="ApiJsonContext.Tolerant"/> with <see cref="ControlHeader"/>
    /// </summary>
    public static JsonSerializerOptions Messages =>
        field ??= new JsonSerializerOptions(ApiJsonContext.Tolerant.Options) { TypeInfoResolverChain = { Default } };

    #endregion
}
