// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LuxHPA.Api.Live;

/// <summary>
/// The state of the control of a control plane, read alone from a message of the hub with the revision of the settings
/// that name the music server
/// </summary>
/// <param name="Settings">The revision of the settings</param>
/// <param name="Control">The state of the control</param>
public sealed record ControlHeader(SettingsHeader Settings, ControlState Control);

/// <summary>
/// The revision of the runtime settings, read alone
/// </summary>
/// <param name="Revision">The revision</param>
public sealed record SettingsHeader(long Revision);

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
