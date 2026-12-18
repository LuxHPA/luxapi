// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LuxHPA.Api.Json;

/// <summary>
/// An enumeration as the exact <c>snake_case</c> name of a member, or the name a
/// <see cref="JsonStringEnumMemberNameAttribute"/> gives it: other spellings, numbers and lists of members are
/// rejected
/// </summary>
/// <typeparam name="T">The enumeration</typeparam>
public sealed class SnakeCaseEnumConverter<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields)] T> : JsonConverter<T>
    where T : struct, Enum
{
    #region Static fields

    /// <summary>
    /// The JSON name of each member
    /// </summary>
    private static readonly Dictionary<T, string> s_names;

    /// <summary>
    /// The member of each JSON name, in the order of the members
    /// </summary>
    private static readonly Dictionary<string, T> s_values;

    /// <summary>
    /// The JSON names, quoted and in the order of the members, as the messages of a refused value list them
    /// </summary>
    private static readonly string s_expected;

    #endregion

    #region Constructor

    /// <summary>
    /// Reads the JSON name of every member of <typeparamref name="T"/>
    /// </summary>
    static SnakeCaseEnumConverter()
    {
        List<string> quoted = new List<string>();

        s_names = new Dictionary<T, string>();
        s_values = new Dictionary<string, T>(StringComparer.Ordinal);
        foreach (T value in Enum.GetValues<T>())
        {
            string member = value.ToString();
            string name = typeof(T).GetField(member)?.GetCustomAttribute<JsonStringEnumMemberNameAttribute>()?.Name
                ?? JsonNamingPolicy.SnakeCaseLower.ConvertName(member);
            s_names.Add(value, name);
            s_values.Add(name, value);
            quoted.Add("`" + name + "`");
        }
        s_expected = string.Join(", ", quoted);
    }

    #endregion

    #region Public methods

    /// <summary>
    /// The JSON name of <paramref name="value"/>
    /// </summary>
    /// <param name="value">The member</param>
    /// <returns>Its name in JSON</returns>
    public static string Name(T value) => s_names[value];

    /// <summary>
    /// The member whose JSON name is <paramref name="name"/>, as a query string gives it
    /// </summary>
    /// <param name="name">The name in JSON</param>
    /// <param name="value">The member, when the name is known</param>
    /// <returns>Whether the name is known</returns>
    public static bool TryParse(string name, out T value) => s_values.TryGetValue(name, out value);

    /// <inheritdoc/>
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        string name;

        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException("expected one of " + s_expected);
        name = reader.GetString()!;
        if (!s_values.TryGetValue(name, out T value))
            throw new JsonException("unknown variant `" + name + "`, expected one of " + s_expected);
        return value;
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
        writer.WriteStringValue(s_names[value]);

    #endregion
}
