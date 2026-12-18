// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Buffers.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LuxHPA.Api;

/// <summary>
/// A 64-bit unsigned counter that travels in JSON as a canonical decimal string, so that JavaScript keeps its
/// precision
/// </summary>
/// <param name="Value">The counter</param>
[JsonConverter(typeof(WireU64Converter))]
public readonly record struct WireU64(ulong Value)
{
    /// <summary>
    /// Wraps a counter
    /// </summary>
    /// <param name="value">The counter</param>
    public static implicit operator WireU64(ulong value) => new WireU64(value);
}

/// <summary>
/// Writes a <see cref="WireU64"/> as a decimal string and reads only canonical decimal strings: digits without a
/// leading zero unless the value is 0
/// </summary>
public sealed class WireU64Converter : JsonConverter<WireU64>
{
    #region Constants

    /// <summary>
    /// The bytes of the longest escaped string that can hold a u64: 20 digits of 6 bytes each
    /// </summary>
    private const int MAX_ESCAPED_BYTES = 120;

    /// <summary>
    /// The digits of the largest u64
    /// </summary>
    private const int MAX_DIGITS = 20;

    #endregion

    #region Public methods

    /// <inheritdoc/>
    public override WireU64 Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException("expected a canonical decimal u64 string");
        if ((reader.HasValueSequence ? reader.ValueSequence.Length : reader.ValueSpan.Length) > MAX_ESCAPED_BYTES)
            throw new JsonException("decimal u64 out of range");

        Span<byte> digits = stackalloc byte[MAX_ESCAPED_BYTES];
        int length = reader.CopyString(digits);
        ReadOnlySpan<byte> text = digits.Slice(0, length);
        if (text.IsEmpty || (text.Length > 1 && text[0] == (byte)'0') || text.ContainsAnyExceptInRange((byte)'0', (byte)'9'))
            throw new JsonException("non-canonical decimal u64");
        if (!Utf8Parser.TryParse(text, out ulong value, out int consumed) || consumed != text.Length)
            throw new JsonException("decimal u64 out of range");
        return new WireU64(value);
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, WireU64 value, JsonSerializerOptions options)
    {
        Span<byte> digits = stackalloc byte[MAX_DIGITS];
        value.Value.TryFormat(digits, out int length, provider: null);
        writer.WriteStringValue(digits.Slice(0, length));
    }

    #endregion
}
