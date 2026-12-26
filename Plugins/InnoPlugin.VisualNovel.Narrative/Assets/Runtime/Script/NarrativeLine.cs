namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Describes one translatable line of a story: dialogue, narration, a menu prompt or a choice.
/// </summary>
public struct NarrativeLine
{
    /// <summary>
    /// Gets or sets the stable line identity used by localization and voice tables.
    /// </summary>
    public string lineID { get; set; }

    /// <summary>
    /// Gets or sets the speaker, or empty text.
    /// </summary>
    public string speaker { get; set; }

    /// <summary>
    /// Gets or sets the source text.
    /// </summary>
    public string text { get; set; }

    /// <summary>
    /// Gets or sets the statement kind that owns the line.
    /// </summary>
    public NarrativeStatementKind kind { get; set; }

    /// <summary>
    /// Gets or sets the index of the owning chapter.
    /// </summary>
    public int chapter { get; set; }

    /// <summary>
    /// Gets or sets the one-based source line.
    /// </summary>
    public int line { get; set; }
}
