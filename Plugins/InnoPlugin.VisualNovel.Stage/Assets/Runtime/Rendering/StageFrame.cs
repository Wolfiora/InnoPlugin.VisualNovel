using System;
using System.Collections.Generic;
using InnoEngine.Mathematics;
using InnoEngine.Rendering;
using InnoEngine.Scene;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Selects how the fragment program derives transition coverage for one quad.
/// </summary>
internal enum StageCoverageMode
{
    None = 0,
    Mask = 1,
    Wipe = 2
}

/// <summary>
/// Describes one textured quad of a stage frame in world space.
/// </summary>
internal sealed class StageQuad
{
    internal required GameObject owner { get; init; }
    internal required StageImage image { get; init; }
    internal StageImage secondaryImage { get; set; }
    internal TextureAsset? mask { get; set; }
    internal Vector3 bottomLeft { get; set; }
    internal Vector3 bottomRight { get; set; }
    internal Vector3 topRight { get; set; }
    internal Vector3 topLeft { get; set; }
    internal bool flipX { get; init; }
    internal bool flipY { get; init; }
    internal Color color { get; set; }
    internal float coverageProgress { get; set; } = 1f;
    internal float softness { get; set; }
    internal float crossFade { get; set; }
    internal StageCoverageMode coverageMode { get; set; }
    internal Vector3 wipe { get; set; }
    internal int layerOrder { get; init; }
    internal int sortingOrder { get; init; }
    internal int sequence { get; init; }
    internal bool pickable { get; init; } = true;

    internal bool Contains(Vector2 world)
    {
        var origin = new Vector2(bottomLeft.x, bottomLeft.y);
        var horizontal = new Vector2(bottomRight.x - bottomLeft.x, bottomRight.y - bottomLeft.y);
        var vertical = new Vector2(topLeft.x - bottomLeft.x, topLeft.y - bottomLeft.y);
        float determinant = horizontal.x * vertical.y - horizontal.y * vertical.x;
        if (MathF.Abs(determinant) < 1E-12f)
        {
            return false;
        }
        Vector2 offset = world - origin;
        float u = (offset.x * vertical.y - offset.y * vertical.x) / determinant;
        float v = (horizontal.x * offset.y - horizontal.y * offset.x) / determinant;
        return u >= 0f && u <= 1f && v >= 0f && v <= 1f;
    }
}

/// <summary>
/// Holds one immutable view of the stage: the camera matrices, sorted quads and external view content.
/// </summary>
internal sealed class StageFrame
{
    internal required RenderView view { get; init; }
    internal required Color clearColor { get; init; }
    internal required bool clearTarget { get; init; }
    internal required Vector2 viewCenter { get; init; }
    internal required Vector2 viewHalfExtents { get; init; }
    internal required float viewRoll { get; init; }
    internal required IReadOnlyList<StageQuad> quads { get; init; }
    internal IReadOnlyList<ViewContentItem> viewContent { get; init; } = [];

    /// <summary>
    /// Converts a normalized viewport point, with the origin at the top-left corner, to a world position.
    /// </summary>
    internal Vector2 ViewportToWorld(
        float x,
        float y
    ) {
        float localX = (x * 2f - 1f) * viewHalfExtents.x;
        float localY = (1f - y * 2f) * viewHalfExtents.y;
        float cosine = MathF.Cos(viewRoll);
        float sine = MathF.Sin(viewRoll);
        return new Vector2(
            viewCenter.x + localX * cosine - localY * sine,
            viewCenter.y + localX * sine + localY * cosine
        );
    }

    /// <summary>
    /// Converts a world position to a normalized viewport point with the origin at the top-left corner.
    /// </summary>
    internal Vector2 WorldToViewport(Vector3 world)
    {
        float offsetX = world.x - viewCenter.x;
        float offsetY = world.y - viewCenter.y;
        float cosine = MathF.Cos(-viewRoll);
        float sine = MathF.Sin(-viewRoll);
        float localX = offsetX * cosine - offsetY * sine;
        float localY = offsetX * sine + offsetY * cosine;
        return new Vector2(0.5f + localX / (2f * viewHalfExtents.x), 0.5f - localY / (2f * viewHalfExtents.y));
    }

    /// <summary>
    /// Finds the front-most pickable object under a normalized viewport point.
    /// </summary>
    internal GameObject? Pick(
        float x,
        float y
    ) {
        Vector2 world = ViewportToWorld(x, y);
        for (int index = quads.Count - 1; index >= 0; index--)
        {
            StageQuad quad = quads[index];
            if (quad.pickable && !quad.owner.isDestroyed && quad.Contains(world))
            {
                return quad.owner;
            }
        }
        return null;
    }
}
