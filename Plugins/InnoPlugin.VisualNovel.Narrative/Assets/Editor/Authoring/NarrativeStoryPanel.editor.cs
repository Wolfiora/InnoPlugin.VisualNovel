using System;
using InnoEditor.Authoring;
using InnoPlugin.VisualNovel.Narrative;

namespace InnoPlugin.VisualNovel.Narrative.Editor;

/// <summary>
/// Declares the story workspace: script cards, narrative map, variables, localization review and debugger.
/// </summary>
public sealed class NarrativeStoryPanel : IAuthoringPanel
{
    /// <inheritdoc/>
    public AuthoringPanel panel { get; } = new(
        NarrativeIds.STORY_PANEL,
        "Visual Novel Story",
        false,
        ["Select a Story asset to edit its script, map, variables and translations."],
        assetEditorTypeID: new Guid(NarrativeStoryAsset.TYPE_ID)
    );
}
