namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Stores all translations of one locale.
/// </summary>
public struct NarrativeLocaleTable
{
    /// <summary>
    /// Gets or sets the locale code, such as <c>ja</c> or <c>zh-Hant</c>.
    /// </summary>
    public string locale { get; set; }

    /// <summary>
    /// Gets or sets the translated lines.
    /// </summary>
    public NarrativeTranslation[] entries { get; set; }
}
