using InnoEditor.Authoring;

namespace InnoPlugin.VisualNovel.Editor;

/// <summary>
/// Declares the Visual Novel panel that walks an author through building a playable scene.
/// </summary>
public sealed class NovelWorkflowPanel : IAuthoringPanel
{
    /// <summary>
    /// Creates the panel and registers the director's script commands so story diagnostics know them while editing.
    /// </summary>
    public NovelWorkflowPanel()
    {
        NovelCommands.Register();
    }

    /// <inheritdoc/>
    public AuthoringPanel panel { get; } = new(
        NovelIds.WORKFLOW_PANEL,
        "Visual Novel",
        false,
        [
            "1. Create a Story asset (right-click in the File panel > Visual Novel > Story) and write the script in the story "
            + "workspace.",
            "2. Add a GameObject with a Novel Director and set Story Path to the story asset.",
            "3. Add child GameObjects with Novel Background, Novel Actor, Novel Portrait and Novel Sound to name the "
            + "textures, characters and clips that the script refers to.",
            "4. Arrange the stage in the Scene View with the Stage gizmos; the Game View previews the result.",
            "5. Enter Play Mode to play the story with title, dialogue, choices, backlog, save and load screens.",
            "Command-line clients read the same steps and every type ID from the visual-novel/catalog query."
        ]
    );
}
