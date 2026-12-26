namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Marks a styled range of script text for syntax highlighting.
/// </summary>
public struct NarrativeSpan
{
    /// <summary>
    /// Gets or sets the zero-based character offset in the source.
    /// </summary>
    public int offset { get; set; }

    /// <summary>
    /// Gets or sets the number of characters.
    /// </summary>
    public int length { get; set; }

    /// <summary>
    /// Gets or sets the style: <c>keyword</c>, <c>comment</c>, <c>string</c>, <c>number</c>, <c>type</c>, <c>method</c>,
    /// <c>local</c>, <c>parameter</c> or <c>delimiter</c>.
    /// </summary>
    public string style { get; set; }
}
