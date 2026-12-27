using System;
using System.Globalization;
using InnoEngine.Mathematics;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// Converts colors to and from the #RRGGBBAA notation used by serialized UI properties.
/// </summary>
public static class UIColorCode
{
    /// <summary>
    /// Formats a color as #RRGGBBAA.
    /// </summary>
    /// <param name="color">
    /// The color to format.
    /// </param>
    /// <returns>
    /// The eight-digit hexadecimal notation.
    /// </returns>
    public static string Format(Color color)
        => "#" + Channel(color.r) + Channel(color.g) + Channel(color.b) + Channel(color.a);

    /// <summary>
    /// Parses #RRGGBB or #RRGGBBAA notation.
    /// </summary>
    /// <param name="text">
    /// The notation to parse; the leading # is optional.
    /// </param>
    /// <param name="color">
    /// The parsed color when the notation is valid.
    /// </param>
    /// <returns>
    /// True when the notation is valid.
    /// </returns>
    public static bool TryParse(
        string? text,
        out Color color
    ) {
        color = default;
        string digits = (text ?? string.Empty).Trim().TrimStart('#');
        if (digits.Length != 6 && digits.Length != 8
            || !uint.TryParse(digits, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint packed)
        ) {
            return false;
        }
        if (digits.Length == 6)
        {
            packed = (packed << 8) | 0xFF;
        }
        color = new Color(
            ((packed >> 24) & 0xFF) / 255f,
            ((packed >> 16) & 0xFF) / 255f,
            ((packed >> 8) & 0xFF) / 255f,
            (packed & 0xFF) / 255f
        );
        return true;
    }

    private static string Channel(float value)
        => ((int)MathF.Round(Math.Clamp(value, 0f, 1f) * 255f)).ToString("X2", CultureInfo.InvariantCulture);
}
