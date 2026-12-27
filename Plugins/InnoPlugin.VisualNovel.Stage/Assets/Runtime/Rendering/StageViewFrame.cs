using System.Collections.Generic;
using InnoEngine.Mathematics;
using InnoEngine.Rendering;
using InnoEngine.Scene;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Describes the on-screen quad of one stage visual in world space, used for picking and selection.
/// </summary>
/// <param name="owner">
/// The GameObject that owns the visual.
/// </param>
/// <param name="topLeft">
/// The top-left corner.
/// </param>
/// <param name="topRight">
/// The top-right corner.
/// </param>
/// <param name="bottomLeft">
/// The bottom-left corner.
/// </param>
public readonly record struct StagePickQuad(
    GameObject owner,
    Vector2 topLeft,
    Vector2 topRight,
    Vector2 bottomLeft
);

/// <summary>
/// Holds one built stage frame for a host viewport: the pipeline input plus the view mapping and picking data.
/// </summary>
public sealed class StageViewFrame
{
    private readonly StageFrame m_frame;

    internal StageViewFrame(
        StageFrame frame,
        RenderPipelineAsset pipeline
    ) {
        m_frame = frame;
        this.pipeline = pipeline;
        data = StageRenderer.CreateData(frame);
        var quads = new List<StagePickQuad>(frame.quads.Count);
        foreach (StageQuad quad in frame.quads)
        {
            if (quad.pickable && !quad.owner.isDestroyed)
            {
                quads.Add(
                    new StagePickQuad(
                        quad.owner,
                        new Vector2(quad.topLeft.x, quad.topLeft.y),
                        new Vector2(quad.topRight.x, quad.topRight.y),
                        new Vector2(quad.bottomLeft.x, quad.bottomLeft.y)
                    )
                );
            }
        }
        pickQuads = quads;
    }

    /// <summary>
    /// Gets the frame data consumed by the stage pipeline.
    /// </summary>
    public RenderFrameData data { get; }

    /// <summary>
    /// Gets the pipeline asset that encodes <see cref="data"/>.
    /// </summary>
    public RenderPipelineAsset pipeline { get; }

    /// <summary>
    /// Gets the view matrix of the frame.
    /// </summary>
    public Matrix viewMatrix => m_frame.view.viewMatrix;

    /// <summary>
    /// Gets the projection matrix of the frame.
    /// </summary>
    public Matrix projectionMatrix => m_frame.view.projectionMatrix;

    /// <summary>
    /// Gets the pickable quads in back-to-front order.
    /// </summary>
    public IReadOnlyList<StagePickQuad> pickQuads { get; }

    /// <summary>
    /// Converts a normalized viewport point, with the origin at the top-left corner, to a stage position.
    /// </summary>
    /// <param name="x">
    /// The normalized distance from the left edge.
    /// </param>
    /// <param name="y">
    /// The normalized distance from the top edge.
    /// </param>
    /// <returns>
    /// The stage position under the point.
    /// </returns>
    public Vector2 ViewportToWorld(
        float x,
        float y
    ) => m_frame.ViewportToWorld(x, y);

    /// <summary>
    /// Finds the front-most stage object under a normalized viewport point.
    /// </summary>
    /// <param name="x">
    /// The normalized distance from the left edge.
    /// </param>
    /// <param name="y">
    /// The normalized distance from the top edge.
    /// </param>
    /// <returns>
    /// The picked GameObject, or <see langword="null"/> when the point is empty.
    /// </returns>
    public GameObject? Pick(
        float x,
        float y
    ) => m_frame.Pick(x, y);
}
