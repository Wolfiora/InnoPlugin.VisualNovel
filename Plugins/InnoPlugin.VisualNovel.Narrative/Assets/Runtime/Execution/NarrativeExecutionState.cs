namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Identifies what a narrative executor is doing.
/// </summary>
public enum NarrativeExecutionState
{
    /// <summary>
    /// The executor has not started.
    /// </summary>
    Idle,

    /// <summary>
    /// The executor is between blocking requests.
    /// </summary>
    Running,

    /// <summary>
    /// The executor waits for an advance after dialogue, a wait or a blocking command.
    /// </summary>
    WaitingForAdvance,

    /// <summary>
    /// The executor waits for a menu selection.
    /// </summary>
    WaitingForChoice,

    /// <summary>
    /// The story finished.
    /// </summary>
    Finished
}
