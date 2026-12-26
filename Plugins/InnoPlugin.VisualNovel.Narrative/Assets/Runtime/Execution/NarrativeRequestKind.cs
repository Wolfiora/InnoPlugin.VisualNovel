namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Identifies what a presentation request asks the host to do.
/// </summary>
public enum NarrativeRequestKind
{
    /// <summary>
    /// Show dialogue or narration; the executor waits for an advance.
    /// </summary>
    Dialogue,

    /// <summary>
    /// Show choices; the executor waits for a selection.
    /// </summary>
    Menu,

    /// <summary>
    /// Replace the background and clear the stage.
    /// </summary>
    Scene,

    /// <summary>
    /// Show or update a stage target.
    /// </summary>
    Show,

    /// <summary>
    /// Remove a stage target.
    /// </summary>
    Hide,

    /// <summary>
    /// Start audio on a channel.
    /// </summary>
    PlayAudio,

    /// <summary>
    /// Stop audio on a channel.
    /// </summary>
    StopAudio,

    /// <summary>
    /// Pause for a duration or until an advance; the executor waits.
    /// </summary>
    Wait,

    /// <summary>
    /// Run a registered extension command.
    /// </summary>
    Extension,

    /// <summary>
    /// Rebuild the presentation from the executor stage after a load or rollback.
    /// </summary>
    Restore,

    /// <summary>
    /// The story finished.
    /// </summary>
    End
}
