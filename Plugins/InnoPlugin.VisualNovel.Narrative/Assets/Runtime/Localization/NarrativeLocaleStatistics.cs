namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Reports how complete one locale is.
/// </summary>
public struct NarrativeLocaleStatistics
{
    /// <summary>
    /// Gets or sets the locale code.
    /// </summary>
    public string locale { get; set; }

    /// <summary>
    /// Gets or sets the number of translatable lines in the story.
    /// </summary>
    public int total { get; set; }

    /// <summary>
    /// Gets or sets the number of lines with a non-empty translation.
    /// </summary>
    public int translated { get; set; }

    /// <summary>
    /// Gets or sets the number of table entries whose line no longer exists.
    /// </summary>
    public int stale { get; set; }

    /// <summary>
    /// Gets the completion from zero to one hundred.
    /// </summary>
    public readonly double percent => total == 0 ? 100 : translated * 100.0 / total;
}
