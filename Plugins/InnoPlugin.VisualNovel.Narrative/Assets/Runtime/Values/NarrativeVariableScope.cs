namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Identifies where a narrative variable is stored.
/// </summary>
public enum NarrativeVariableScope
{
    /// <summary>
    /// The variable belongs to one playthrough and is stored in every save.
    /// </summary>
    Save,

    /// <summary>
    /// The variable is shared by all saves of the game, such as unlocked endings.
    /// </summary>
    Persistent
}
