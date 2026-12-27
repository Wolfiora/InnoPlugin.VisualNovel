using System;
using System.Linq;
using InnoEngine.Mathematics;
using InnoEngine.References;
using InnoEngine.Rendering;
using InnoEngine.Scene;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// Presents scenes that contain a <see cref="UICanvas"/> in the Game View and in exported players.
/// </summary>
[RenderModelExtension(MODEL_ID)]
public sealed class UIRenderModel : IRenderModel
{
    /// <summary>
    /// The stable identifier of this render model.
    /// </summary>
    public const string MODEL_ID = "innoplugin.visualnovel.ui.model";

    private static readonly RenderPipelineAsset PIPELINE = new() { pipelineTypeId = UIRenderPipeline.PIPELINE_ID };

    /// <summary>
    /// Gets the pipeline selection shared by every output of the kit.
    /// </summary>
    public static RenderPipelineAsset sharedPipeline => PIPELINE;

    /// <inheritdoc/>
    public bool CanRender(RenderOutputSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return FindCanvas(session.content) is { drawBackground: true };
    }

    /// <inheritdoc/>
    public RenderModelOutput Build(RenderOutputSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return new RenderModelOutput("Visual Novel UI", PIPELINE, CreateFrameData(FindCanvas(session.content)?.background));
    }

    /// <inheritdoc/>
    public void Dispose() {}

    /// <summary>
    /// Creates the frame data consumed by <see cref="UIRenderPipeline"/>.
    /// </summary>
    /// <param name="clear">
    /// The color behind the UI, or null for black.
    /// </param>
    /// <returns>
    /// The frame data for one output.
    /// </returns>
    public static RenderFrameData CreateFrameData(Color? clear)
    {
        var data = new RenderFrameData();
        data.Set(UIRenderPipeline.clearChannel, new UIClearColor(clear ?? new Color(0f, 0f, 0f, 1f)));
        return data;
    }

    /// <summary>
    /// Finds the first enabled canvas in the visible content.
    /// </summary>
    /// <param name="content">
    /// The content visible to one output.
    /// </param>
    /// <returns>
    /// The canvas, or null when no scene has one.
    /// </returns>
    public static UICanvas? FindCanvas(ContentReadScope content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return content.GetValues<GameScene>()
            .Where(scene => !scene.isDestroyed)
            .SelectMany(scene => scene.GetComponents<UICanvas>())
            .FirstOrDefault(canvas => canvas.isActiveAndEnabled);
    }
}
