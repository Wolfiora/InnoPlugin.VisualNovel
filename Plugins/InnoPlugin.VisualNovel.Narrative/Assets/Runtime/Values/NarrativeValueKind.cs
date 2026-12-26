namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Identifies the type carried by a narrative value or variable.
/// </summary>
public enum NarrativeValueKind
{
    /// <summary>
    /// The value carries nothing.
    /// </summary>
    None,

    /// <summary>
    /// The value is a truth value.
    /// </summary>
    Boolean,

    /// <summary>
    /// The value is a double precision number.
    /// </summary>
    Number,

    /// <summary>
    /// The value is text.
    /// </summary>
    Text
}
