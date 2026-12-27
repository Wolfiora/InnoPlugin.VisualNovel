using System;
using InnoEditor.Rendering;

namespace InnoPlugin.VisualNovel.UI.Editor;

/// <summary>
/// Previews UI canvases in the Game View. The Game View never edits; editing happens in the Scene View.
/// </summary>
[EditorViewportContributorExtension(
    "innoplugin.visualnovel.ui.viewport.game",
    "inno.editor.viewport.game",
    order: 2000,
    controllerPriority: 10
)]
public sealed class UIGameViewportContributor : EditorViewportContributor
{
    /// <inheritdoc/>
    public override bool CanContribute(EditorViewportContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return UIRenderModel.FindCanvas(context.content) is { drawBackground: true };
    }

    /// <inheritdoc/>
    public override EditorViewportContribution Build(EditorViewportContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return new EditorViewportContribution(
            UIRenderModel.CreateFrameData(UIRenderModel.FindCanvas(context.content)?.background),
            UIRenderModel.sharedPipeline
        );
    }
}
