namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Identifies the kind of one script statement, which is also one card in the block view.
/// </summary>
public enum NarrativeStatementKind
{
    /// <summary>
    /// Starts a named fragment that call and jump can target.
    /// </summary>
    Label,

    /// <summary>
    /// Shows dialogue or narration and waits for the player.
    /// </summary>
    Say,

    /// <summary>
    /// Replaces the background and clears the stage.
    /// </summary>
    Scene,

    /// <summary>
    /// Shows or updates a character or image.
    /// </summary>
    Show,

    /// <summary>
    /// Removes a character or image.
    /// </summary>
    Hide,

    /// <summary>
    /// Starts audio on a channel.
    /// </summary>
    Play,

    /// <summary>
    /// Stops audio on a channel.
    /// </summary>
    Stop,

    /// <summary>
    /// Presents choices and waits for a selection.
    /// </summary>
    Menu,

    /// <summary>
    /// Declares one menu choice and its body.
    /// </summary>
    Choice,

    /// <summary>
    /// Assigns or updates a variable.
    /// </summary>
    Assign,

    /// <summary>
    /// Starts a conditional block.
    /// </summary>
    If,

    /// <summary>
    /// Continues a conditional block with another condition.
    /// </summary>
    Elif,

    /// <summary>
    /// Ends a conditional block with the fallback branch.
    /// </summary>
    Else,

    /// <summary>
    /// Runs another fragment and returns afterwards.
    /// </summary>
    Call,

    /// <summary>
    /// Moves execution to another fragment.
    /// </summary>
    Jump,

    /// <summary>
    /// Returns to the caller or ends the story.
    /// </summary>
    Return,

    /// <summary>
    /// Pauses for a duration or until the player advances.
    /// </summary>
    Wait,

    /// <summary>
    /// Invokes a registered extension command.
    /// </summary>
    Extension,

    /// <summary>
    /// Declares a variable with its default value.
    /// </summary>
    Define,

    /// <summary>
    /// Declares a speaking character.
    /// </summary>
    Character
}
