using System;
using InnoEngine.Rendering;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Draws the highest-priority stage camera into a host output session, such as Game View or an exported player.
/// </summary>
[RenderModelExtension(StageIDs.RENDER_MODEL)]
public sealed class StageRenderModel : IRenderModel
{
    private readonly StageRenderer m_renderer = new();

    /// <inheritdoc/>
    public bool CanRender(RenderOutputSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return StageRenderer.FindCamera(session.content) is not null;
    }

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">
    /// The session content contains no enabled stage camera.
    /// </exception>
    public RenderModelOutput Build(RenderOutputSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        StageCamera camera = StageRenderer.FindCamera(session.content)
                             ?? throw new InvalidOperationException("The output contains no enabled Stage Camera.");
        RenderViewport viewport = session.viewport;
        StageFrame frame = m_renderer.BuildFrame(
            session.content,
            StageRenderer.GetCameraPose(camera, viewport.width, viewport.height),
            viewport,
            camera.clearColor,
            clearTarget: true,
            session.id,
            session.viewContent,
            session.input,
            session.frameIndex,
            session.deltaTime
        );
        return new RenderModelOutput("Stage/" + camera.gameObject.name, m_renderer.pipeline, StageRenderer.CreateData(frame));
    }

    /// <inheritdoc/>
    public void Dispose() {}
}
