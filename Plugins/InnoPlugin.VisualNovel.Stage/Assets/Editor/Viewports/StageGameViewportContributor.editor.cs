using InnoPlugin.VisualNovel.Stage;
using System;
using InnoEditor.Rendering;
using InnoEngine.Rendering;

namespace InnoPlugin.VisualNovel.Stage.Editor;

/// <summary>
/// Previews the active stage camera in the Game viewport exactly as an exported player draws it.
/// </summary>
[EditorViewportContributorExtension(
    "InnoPlugin.VisualNovel.Stage." + nameof(StageGameViewportContributor),
    "inno.editor.viewport.game",
    order: 1000,
    controllerPriority: 100)]
public sealed class StageGameViewportContributor : EditorViewportContributor
{
    private readonly StageRenderModel m_model = new();

    /// <inheritdoc/>
    public override bool CanContribute(EditorViewportContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return m_model.CanRender(Session(context));
    }

    /// <inheritdoc/>
    public override EditorViewportContribution Build(EditorViewportContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        RenderModelOutput output = m_model.Build(Session(context));
        return new EditorViewportContribution(output.data, output.pipeline, output.targetFormat);
    }

    private static RenderOutputSession Session(EditorViewportContext context)
        => new(
            context.viewportID,
            context.content,
            new RenderViewport(0, 0, context.pixelWidth, context.pixelHeight),
            context.frameIndex,
            0f,
            context.viewContent,
            context.input
        );
}
