namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Describes one run of displayed text that shares the same inline tags.
/// </summary>
public struct NarrativeTextRun
{
    /// <summary>
    /// Gets or sets the displayed characters.
    /// </summary>
    public string text { get; set; }

    /// <summary>
    /// Gets or sets the active tags, outermost first, as <c>name</c> or <c>name=value</c>.
    /// </summary>
    public string[] tags { get; set; }

    /// <summary>
    /// Finds the value of an active tag.
    /// </summary>
    /// <param name="name">The tag name, such as <c>color</c>.</param>
    /// <returns>The innermost value, empty text for a tag without value, or null when the tag is not active.</returns>
    public readonly string? Find(string name)
    {
        for (int i = (tags?.Length ?? 0) - 1; i >= 0; i--)
        {
            string tag = tags![i];
            if (tag == name)
            {
                return string.Empty;
            }
            if (tag.Length > name.Length && tag[name.Length] == '=' && tag.StartsWith(name, System.StringComparison.Ordinal))
            {
                return tag[(name.Length + 1)..];
            }
        }
        return null;
    }
}
