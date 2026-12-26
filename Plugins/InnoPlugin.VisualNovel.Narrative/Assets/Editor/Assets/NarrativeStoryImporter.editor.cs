using InnoEditor.Assets;
using InnoPlugin.VisualNovel.Narrative;

namespace InnoPlugin.VisualNovel.Narrative.Editor;

/// <summary>
/// Imports story assets stored in the engine native format.
/// </summary>
[AssetImporter(NarrativeIds.STORY_IMPORTER)]
internal sealed class NarrativeStoryImporter() : NativeAssetImporter<NarrativeStoryAsset>(NarrativeIds.STORY_EXTENSION);
