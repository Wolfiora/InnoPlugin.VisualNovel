namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Describes one completion proposal for script text.
/// </summary>
public struct NarrativeCompletion
{
    /// <summary>
    /// Gets or sets the zero-based offset of the replaced range.
    /// </summary>
    public int offset { get; set; }

    /// <summary>
    /// Gets or sets the length of the replaced range.
    /// </summary>
    public int length { get; set; }

    /// <summary>
    /// Gets or sets the displayed label.
    /// </summary>
    public string label { get; set; }

    /// <summary>
    /// Gets or sets the category: <c>command</c>, <c>character</c>, <c>label</c>, <c>variable</c> or <c>extension</c>.
    /// </summary>
    public string description { get; set; }

    /// <summary>
    /// Gets or sets the inserted text.
    /// </summary>
    public string replacement { get; set; }
}
