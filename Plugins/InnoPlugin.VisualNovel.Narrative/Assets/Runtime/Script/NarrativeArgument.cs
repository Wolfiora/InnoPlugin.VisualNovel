namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Stores one named statement parameter as a literal or as an expression evaluated when the statement runs.
/// </summary>
public struct NarrativeArgument
{
    /// <summary>
    /// Gets or sets the parameter name.
    /// </summary>
    public string name { get; set; }

    /// <summary>
    /// Gets or sets the literal value used when <see cref="expression"/> is empty.
    /// </summary>
    public NarrativeValue value { get; set; }

    /// <summary>
    /// Gets or sets the expression text, or empty text for a literal.
    /// </summary>
    public string expression { get; set; }
}
