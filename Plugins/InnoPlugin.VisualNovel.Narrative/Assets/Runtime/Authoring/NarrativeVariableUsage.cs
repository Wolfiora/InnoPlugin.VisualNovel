namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Reports where a variable is declared and how often it is used.
/// </summary>
public struct NarrativeVariableUsage
{
    /// <summary>
    /// Gets or sets the variable declaration.
    /// </summary>
    public NarrativeVariable variable { get; set; }

    /// <summary>
    /// Gets or sets the number of assignments.
    /// </summary>
    public int writes { get; set; }

    /// <summary>
    /// Gets or sets the number of reads in expressions and interpolated text.
    /// </summary>
    public int reads { get; set; }

    /// <summary>
    /// Gets or sets the referencing source lines as <c>chapter:line</c>.
    /// </summary>
    public string[] references { get; set; }
}
