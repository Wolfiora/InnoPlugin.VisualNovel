using System;
using System.Globalization;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Stores one dynamically typed narrative value used by variables, expressions and command parameters.
/// </summary>
public struct NarrativeValue : IEquatable<NarrativeValue>
{
    /// <summary>
    /// Gets or sets the carried type.
    /// </summary>
    public NarrativeValueKind kind { get; set; }

    /// <summary>
    /// Gets or sets the numeric payload; a Boolean stores one for true and zero for false.
    /// </summary>
    public double number { get; set; }

    /// <summary>
    /// Gets or sets the text payload.
    /// </summary>
    public string text { get; set; }

    /// <summary>
    /// Gets whether the value counts as true in a condition.
    /// </summary>
    public readonly bool isTruthy => kind switch
    {
        NarrativeValueKind.Boolean or NarrativeValueKind.Number => number != 0,
        NarrativeValueKind.Text => !string.IsNullOrEmpty(text),
        _ => false
    };

    /// <summary>
    /// Creates a Boolean value.
    /// </summary>
    /// <param name="value">The truth value.</param>
    /// <returns>The narrative value.</returns>
    public static NarrativeValue From(bool value) => new() { kind = NarrativeValueKind.Boolean, number = value ? 1 : 0, text = string.Empty };

    /// <summary>
    /// Creates a numeric value.
    /// </summary>
    /// <param name="value">The number.</param>
    /// <returns>The narrative value.</returns>
    public static NarrativeValue From(double value) => new() { kind = NarrativeValueKind.Number, number = value, text = string.Empty };

    /// <summary>
    /// Creates a text value.
    /// </summary>
    /// <param name="value">The text.</param>
    /// <returns>The narrative value.</returns>
    public static NarrativeValue From(string value) => new() { kind = NarrativeValueKind.Text, text = value ?? string.Empty };

    /// <summary>
    /// Creates the default value of a type.
    /// </summary>
    /// <param name="kind">The requested type.</param>
    /// <returns>False, zero, empty text or nothing.</returns>
    public static NarrativeValue Default(NarrativeValueKind kind) => new() { kind = kind, text = string.Empty };

    /// <summary>
    /// Parses a script literal such as <c>true</c>, <c>12.5</c>, <c>70%</c> or quoted text.
    /// </summary>
    /// <param name="literal">The literal text.</param>
    /// <returns>The parsed value; unquoted non-numeric text stays text.</returns>
    public static NarrativeValue Parse(string literal)
    {
        string value = (literal ?? string.Empty).Trim();
        if (value.Length >= 2 && value[0] == '"' && value[^1] == '"')
        {
            return From(value[1..^1].Replace("\\\"", "\"", StringComparison.Ordinal));
        }
        if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase))
        {
            return From(true);
        }
        if (string.Equals(value, "false", StringComparison.OrdinalIgnoreCase))
        {
            return From(false);
        }
        if (value.EndsWith('%')
            && double.TryParse(value[..^1], NumberStyles.Float, CultureInfo.InvariantCulture, out double percent)
        ) {
            return From(percent / 100.0);
        }
        return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ? From(number) : From(value);
    }

    /// <summary>
    /// Converts the value to another type using the script conversion rules.
    /// </summary>
    /// <param name="target">The requested type.</param>
    /// <returns>The converted value.</returns>
    public readonly NarrativeValue ConvertTo(NarrativeValueKind target)
    {
        if (target == kind || target == NarrativeValueKind.None)
        {
            return this;
        }
        return target switch
        {
            NarrativeValueKind.Boolean => From(isTruthy),
            NarrativeValueKind.Number => From(AsNumber()),
            _ => From(ToString())
        };
    }

    /// <summary>
    /// Reads the value as a number.
    /// </summary>
    /// <returns>The number, or zero when text is not numeric.</returns>
    public readonly double AsNumber()
    {
        if (kind == NarrativeValueKind.Text)
        {
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) ? parsed : 0;
        }
        return kind == NarrativeValueKind.None ? 0 : number;
    }

    /// <inheritdoc/>
    public readonly bool Equals(NarrativeValue other)
    {
        if (kind == NarrativeValueKind.Text || other.kind == NarrativeValueKind.Text)
        {
            return string.Equals(ToString(), other.ToString(), StringComparison.Ordinal);
        }
        return AsNumber().Equals(other.AsNumber());
    }

    /// <inheritdoc/>
    public override readonly bool Equals(object? obj) => obj is NarrativeValue other && Equals(other);

    /// <inheritdoc/>
    public override readonly int GetHashCode() => ToString().GetHashCode(StringComparison.Ordinal);

    /// <inheritdoc/>
    public override readonly string ToString() => kind switch
    {
        NarrativeValueKind.Boolean => number != 0 ? "true" : "false",
        NarrativeValueKind.Number => number.ToString("0.############", CultureInfo.InvariantCulture),
        NarrativeValueKind.Text => text ?? string.Empty,
        _ => string.Empty
    };
}
