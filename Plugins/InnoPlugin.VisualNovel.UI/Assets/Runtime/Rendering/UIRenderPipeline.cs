using System;
using InnoEngine.Mathematics;
using InnoEngine.Rendering;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// Clears the output behind the UI document so a project needs no other renderer to present the kit.
/// </summary>
[RenderPipelineExtension(PIPELINE_ID)]
public sealed class UIRenderPipeline : RenderPipeline
{
    /// <summary>
    /// The stable identifier of this pipeline.
    /// </summary>
    public const string PIPELINE_ID = "innoplugin.visualnovel.ui.pipeline";

    /// <summary>
    /// Gets the frame data channel that carries the clear color.
    /// </summary>
    public static RenderDataChannelID clearChannel => new("innoplugin.visualnovel.ui.clear");

    /// <inheritdoc/>
    public override void Build(RenderPipelineContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        Color color = context.request.data.TryGet(clearChannel, out UIClearColor? clear) && clear is not null
            ? clear.color
            : new Color(0f, 0f, 0f, 1f);
        var clearColor = new RenderClearColor(color.r, color.g, color.b, 1f);
        RasterPassBuilder pass = context.graph.AddRasterPass(
            "Visual Novel UI Backdrop",
            new RenderPhaseID(PIPELINE_ID),
            0,
            static (_, _) => {}
        );
        if (context.outputTexture.isValid)
        {
            pass.UseColorAttachment(context.outputTexture, 0, RenderLoadAction.Clear, RenderStoreAction.Store, clearColor);
        }
        else
        {
            pass.ClearPresentationTarget(clearColor).HasSideEffect();
        }
    }
}

/// <summary>
/// The immutable clear color carried to <see cref="UIRenderPipeline"/>.
/// </summary>
/// <param name="color">
/// The color drawn behind the UI.
/// </param>
public sealed record UIClearColor(Color color);
