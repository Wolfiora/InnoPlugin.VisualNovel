namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Describes one declared speaking character.
/// </summary>
public struct NarrativeCharacter
{
    /// <summary>
    /// Gets or sets the identity used by scripts.
    /// </summary>
    public string id { get; set; }

    /// <summary>
    /// Gets or sets the displayed name.
    /// </summary>
    public string displayName { get; set; }

    /// <summary>
    /// Gets or sets the name color as <c>#rrggbb</c>, or empty text for the presenter default.
    /// </summary>
    public string color { get; set; }

    /// <summary>
    /// Gets or sets the index of the declaring chapter.
    /// </summary>
    public int chapter { get; set; }

    /// <summary>
    /// Gets or sets the one-based declaration line.
    /// </summary>
    public int line { get; set; }
}
