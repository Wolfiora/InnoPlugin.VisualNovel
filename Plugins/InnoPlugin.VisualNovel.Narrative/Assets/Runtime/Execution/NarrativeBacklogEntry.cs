namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Stores one line of the reading history.
/// </summary>
public struct NarrativeBacklogEntry
{
    /// <summary>
    /// Gets or sets the entry kind.
    /// </summary>
    public NarrativeBacklogKind kind { get; set; }

    /// <summary>
    /// Gets or sets the stable line identity.
    /// </summary>
    public string lineID { get; set; }

    /// <summary>
    /// Gets or sets the speaker identity, or empty text.
    /// </summary>
    public string speaker { get; set; }

    /// <summary>
    /// Gets or sets the text as it was displayed, with inline tags.
    /// </summary>
    public string text { get; set; }

    /// <summary>
    /// Gets or sets the voice clip that was bound to the line, or empty text.
    /// </summary>
    public string voice { get; set; }
}
