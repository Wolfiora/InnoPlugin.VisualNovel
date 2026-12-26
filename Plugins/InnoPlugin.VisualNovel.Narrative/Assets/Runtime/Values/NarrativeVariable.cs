namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Declares one typed narrative variable with its scope and default value.
/// </summary>
public struct NarrativeVariable
{
    /// <summary>
    /// Gets or sets the variable name used by scripts.
    /// </summary>
    public string name { get; set; }

    /// <summary>
    /// Gets or sets the storage scope.
    /// </summary>
    public NarrativeVariableScope scope { get; set; }

    /// <summary>
    /// Gets or sets the default value, which also fixes the variable type.
    /// </summary>
    public NarrativeValue defaultValue { get; set; }

    /// <summary>
    /// Gets or sets the index of the chapter that declares the variable.
    /// </summary>
    public int chapter { get; set; }

    /// <summary>
    /// Gets or sets the one-based declaration line.
    /// </summary>
    public int line { get; set; }

    /// <summary>
    /// Gets or sets whether the declaration was inferred from the first assignment.
    /// </summary>
    public bool isImplicit { get; set; }
}
