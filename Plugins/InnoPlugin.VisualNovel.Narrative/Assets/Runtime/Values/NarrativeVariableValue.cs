namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Stores one named variable value inside a snapshot.
/// </summary>
public struct NarrativeVariableValue
{
    /// <summary>
    /// Gets or sets the variable name.
    /// </summary>
    public string name { get; set; }

    /// <summary>
    /// Gets or sets the stored value.
    /// </summary>
    public NarrativeValue value { get; set; }
}
