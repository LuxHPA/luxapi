// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LuxHPA.Api.Json;

/// <summary>
/// A number in the shortest form that reads back as the same double, always with a decimal point or an exponent:
/// <c>0.0</c>, <c>12.5</c>, <c>0.0001</c>, <c>1e-7</c>, <c>1.5e16</c>. A value that is not finite is written as
/// <c>null</c>.
/// </summary>
public sealed class ShortestDoubleConverter : JsonConverter<double>
{
    #region Constants

    /// <summary>
    /// The highest position of the decimal point written without an exponent
    /// </summary>
    private const int MAX_PLAIN_POSITION = 16;

    /// <summary>
    /// The lowest position of the decimal point written without an exponent
    /// </summary>
    private const int MIN_PLAIN_POSITION = -4;

    #endregion

    #region Public methods

    /// <inheritdoc/>
    public override double Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.Number || !reader.TryGetDouble(out double value))
            throw new JsonException("expected a number");
        return value;
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, double value, JsonSerializerOptions options)
    {
        string text;
        int mark;
        string mantissa;
        int exponent;
        int point;
        string digits;
        string trimmed;
        int position;
        string formatted;

        if (!double.IsFinite(value))
        {
            writer.WriteNullValue();
            return;
        }

        // The shortest round-trip digits and their decimal exponent: value = digits × 10^exponent
        text = Math.Abs(value).ToString("R", CultureInfo.InvariantCulture);
        mark = text.IndexOf('E');
        if (mark < 0)
        {
            mantissa = text;
            exponent = 0;
        }
        else
        {
            mantissa = text.Substring(0, mark);
            exponent = int.Parse(text.Substring(mark + 1), CultureInfo.InvariantCulture);
        }
        point = mantissa.IndexOf('.');
        if (point >= 0)
        {
            exponent -= mantissa.Length - point - 1;
            mantissa = mantissa.Remove(point, 1);
        }
        digits = mantissa.TrimStart('0');
        trimmed = digits.TrimEnd('0');
        exponent += digits.Length - trimmed.Length;
        digits = trimmed.Length == 0 ? "0" : trimmed;

        // Position of the decimal point from the start of the digits
        position = digits.Length + exponent;
        if (exponent >= 0 && position <= MAX_PLAIN_POSITION)
        {
            formatted = digits + new string('0', exponent) + ".0";
        }
        else if (position > 0 && position <= MAX_PLAIN_POSITION)
        {
            formatted = digits.Substring(0, position) + "." + digits.Substring(position);
        }
        else if (position >= MIN_PLAIN_POSITION && position <= 0)
        {
            formatted = "0." + new string('0', -position) + digits;
        }
        else if (digits.Length == 1)
        {
            formatted = digits + "e" + (position - 1).ToString(CultureInfo.InvariantCulture);
        }
        else
        {
            formatted = digits.Substring(0, 1) + "." + digits.Substring(1) + "e" + (position - 1).ToString(CultureInfo.InvariantCulture);
        }

        if (double.IsNegative(value))
            formatted = "-" + formatted;
        writer.WriteRawValue(formatted, skipInputValidation: true);
    }

    #endregion
}
