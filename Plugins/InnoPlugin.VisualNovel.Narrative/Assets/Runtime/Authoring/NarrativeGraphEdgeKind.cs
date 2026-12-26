namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Identifies how the story moves between two labels.
/// </summary>
public enum NarrativeGraphEdgeKind
{
    /// <summary>
    /// A <c>jump</c> statement.
    /// </summary>
    Jump,

    /// <summary>
    /// A <c>call</c> statement that returns.
    /// </summary>
    Call,

    /// <summary>
    /// A <c>jump</c> or <c>call</c> inside a menu choice.
    /// </summary>
    Choice
}
