using InnoEditor.Assets;
using InnoEngine.Assets;
using InnoPlugin.VisualNovel.Narrative;

namespace InnoPlugin.VisualNovel.Narrative.Editor;

/// <summary>
/// Creates a story asset that already contains a short playable script.
/// </summary>
[AssetCreationMenu(
    NarrativeIds.STORY_CREATION,
    "Visual Novel/Story",
    NarrativeIds.STORY_EXTENSION,
    "New Story",
    groupOrder: 320,
    itemOrder: 100,
    separatorBeforeGroup: true
)]
public sealed class NarrativeStoryCreationTemplate : AssetCreationTemplate<NarrativeStoryAsset>
{
    /// <inheritdoc/>
    public override byte[] Encode(
        AssetCreationContext context,
        AssetObject asset
    ) {
        NarrativeStoryAsset story = (NarrativeStoryAsset)asset;
        story.title = "New Story";
        story.chapters = [new NarrativeChapterSource { id = "chapter_1", name = "Chapter 1", source = NarrativeSampleStory.SOURCE }];
        return context.EncodeNative(story);
    }
}
