namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Describes one lexical token of a script line.
/// </summary>
public struct NarrativeToken
{
    /// <summary>
    /// Gets or sets the token text without quotes or parentheses.
    /// </summary>
    public string text { get; set; }

    /// <summary>
    /// Gets or sets the zero-based start offset inside the line.
    /// </summary>
    public int start { get; set; }

    /// <summary>
    /// Gets or sets the zero-based offset after the token.
    /// </summary>
    public int end { get; set; }

    /// <summary>
    /// Gets or sets whether the token was written as quoted text.
    /// </summary>
    public bool isQuoted { get; set; }

    /// <summary>
    /// Gets or sets whether the token was written as a parenthesized expression.
    /// </summary>
    public bool isExpression { get; set; }
}
