namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Identifies the operation of one compiled instruction.
/// </summary>
public enum NarrativeOpcode
{
    /// <summary>
    /// Shows dialogue or narration and waits.
    /// </summary>
    Say,

    /// <summary>
    /// Requests a scene change.
    /// </summary>
    Scene,

    /// <summary>
    /// Requests that a target is shown.
    /// </summary>
    Show,

    /// <summary>
    /// Requests that a target is hidden.
    /// </summary>
    Hide,

    /// <summary>
    /// Requests audio playback.
    /// </summary>
    Play,

    /// <summary>
    /// Requests that audio stops.
    /// </summary>
    Stop,

    /// <summary>
    /// Presents choices and waits.
    /// </summary>
    Menu,

    /// <summary>
    /// Updates a variable.
    /// </summary>
    Assign,

    /// <summary>
    /// Jumps to another instruction when the condition is false.
    /// </summary>
    Branch,

    /// <summary>
    /// Jumps to another instruction inside the fragment.
    /// </summary>
    Goto,

    /// <summary>
    /// Jumps to a label.
    /// </summary>
    Jump,

    /// <summary>
    /// Calls a label.
    /// </summary>
    Call,

    /// <summary>
    /// Returns to the caller or ends the story.
    /// </summary>
    Return,

    /// <summary>
    /// Waits for time or input.
    /// </summary>
    Wait,

    /// <summary>
    /// Requests a registered extension command.
    /// </summary>
    Extension
}
