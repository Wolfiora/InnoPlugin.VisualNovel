namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Stores the script text of one chapter.
/// </summary>
public struct NarrativeChapterSource
{
    /// <summary>
    /// Gets or sets the stable chapter identity.
    /// </summary>
    public string id { get; set; }

    /// <summary>
    /// Gets or sets the author-facing chapter name.
    /// </summary>
    public string name { get; set; }

    /// <summary>
    /// Gets or sets the script text.
    /// </summary>
    public string source { get; set; }
}
