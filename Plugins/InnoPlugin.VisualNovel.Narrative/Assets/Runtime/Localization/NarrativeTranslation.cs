namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Stores the translation of one line.
/// </summary>
public struct NarrativeTranslation
{
    /// <summary>
    /// Gets or sets the stable line identity.
    /// </summary>
    public string lineID { get; set; }

    /// <summary>
    /// Gets or sets the translated text.
    /// </summary>
    public string text { get; set; }
}
