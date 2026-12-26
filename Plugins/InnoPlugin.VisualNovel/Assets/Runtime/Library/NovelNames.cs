using System;

namespace InnoPlugin.VisualNovel;

/// <summary>
/// Compares the resource names written in scripts with the names authored on a director.
/// </summary>
/// <remarks>
/// Scripts may write a bare name, a relative path or a file name. All of them identify the same resource:
/// directories and the extension are ignored, as are case, spaces, dashes and underscores.
/// </remarks>
public static class NovelNames
{
    /// <summary>
    /// Reduces a script-facing name to its comparison key.
    /// </summary>
    /// <param name="name">
    /// The name, path or file name to reduce.
    /// </param>
    /// <returns>
    /// The comparison key; empty when the name has no significant characters.
    /// </returns>
    public static string Normalize(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        ReadOnlySpan<char> value = name.AsSpan().Trim();
        int separator = value.LastIndexOfAny('/', '\\');
        if (separator >= 0)
        {
            value = value[(separator + 1)..];
        }

        int extension = value.LastIndexOf('.');
        if (extension > 0)
        {
            value = value[..extension];
        }

        Span<char> buffer = value.Length <= 128 ? stackalloc char[value.Length] : new char[value.Length];
        int length = 0;
        foreach (char character in value)
        {
            if (character is ' ' or '_' or '-')
            {
                continue;
            }
            buffer[length++] = char.ToLowerInvariant(character);
        }
        return new string(buffer[..length]);
    }

    /// <summary>
    /// Determines whether two script-facing names identify the same resource.
    /// </summary>
    /// <param name="left">
    /// The first name.
    /// </param>
    /// <param name="right">
    /// The second name.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when both names reduce to the same non-empty key.
    /// </returns>
    public static bool Matches(
        string? left,
        string? right
    ) {
        string key = Normalize(left);
        return key.Length > 0 && string.Equals(key, Normalize(right), StringComparison.Ordinal);
    }
}
