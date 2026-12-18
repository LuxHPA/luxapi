// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Text.Json.Serialization;

namespace LuxHPA.Api;

/// <summary>
/// The body of every API error
/// </summary>
/// <param name="Error">The failure</param>
public sealed record ErrorEnvelope(ErrorBody Error);

/// <summary>
/// An API failure: a code and the values the client builds its own text from; the failure carries no text
/// </summary>
/// <param name="Code">The stable code of the failure</param>
/// <param name="Params">The values of the failure by name, written in the invariant culture; absent when the code says it all</param>
/// <param name="Issues">The conversion issues, when a player's conversion caused the failure</param>
public sealed record ErrorBody(
    string Code,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyDictionary<string, string>? Params = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<ConversionIssue>? Issues = null);
