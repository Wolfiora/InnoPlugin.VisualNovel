using System;
using System.Collections.Generic;
using InnoEngine.Mathematics;
using InnoEngine.Rendering;
using InnoEngine.Scene;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Extracts the visible stage visuals of a set of scenes into one sorted, immutable frame.
/// </summary>
internal static class StageFrameBuilder
{
    internal static StageFrame Build(
        IReadOnlyList<GameScene> scenes,
        StageViewPose pose,
        RenderViewport viewport,
        Color clearColor,
        bool clearTarget,
        string viewID
    ) {
        var quads = new List<StageQuad>();
        foreach (GameScene scene in scenes)
        {
            if (scene.isDestroyed)
            {
                continue;
            }
            foreach (StageVisual visual in scene.GetComponents<StageVisual>())
            {
                if (visual.isActiveAndEnabled && visual.hasPresentation)
                {
                    Collect(visual, pose, quads);
                }
            }
        }
        quads.Sort(static (
            left,
            right
        ) => left.layerOrder != right.layerOrder ? left.layerOrder.CompareTo(right.layerOrder)
             : left.sortingOrder != right.sortingOrder ? left.sortingOrder.CompareTo(right.sortingOrder)
             : left.sequence.CompareTo(right.sequence));

        Matrix viewMatrix = Matrix.CreateRotationZ(-pose.roll)
                            * Matrix.CreateTranslation(-pose.center.x, -pose.center.y, 0f);
        var projection = new Matrix(
            1f / MathF.Max(0.0001f, pose.halfExtents.x), 0f, 0f, 0f,
            0f, 1f / MathF.Max(0.0001f, pose.halfExtents.y), 0f, 0f,
            0f, 0f, 1f, 0f,
            0f, 0f, 0f, 1f
        );
        return new StageFrame
        {
            view = new RenderView(viewID, viewport, viewMatrix, projection),
            clearColor = clearColor,
            clearTarget = clearTarget,
            viewCenter = pose.center,
            viewHalfExtents = pose.halfExtents,
            viewRoll = pose.roll,
            quads = quads
        };
    }

    private static void Collect(
        StageVisual visual,
        StageViewPose pose,
        List<StageQuad> quads
    ) {
        StageImage image = visual.ResolveImage();
        StageLayer? layer = StageLayer.Find(visual.transform);
        if (layer is { visible: false })
        {
            return;
        }
        Color color = visual.tint;
        float brightness = visual.presentationBrightness;
        color = new Color(color.r * brightness, color.g * brightness, color.b * brightness, color.a * visual.opacity);
        if (layer is not null)
        {
            color = new Color(
                color.r * layer.tint.r,
                color.g * layer.tint.g,
                color.b * layer.tint.b,
                color.a * layer.tint.a * layer.opacity
            );
        }

        StageQuad? current = image.isDrawable ? Create(visual, image, layer, color, quads.Count + 1) : null;
        StageQuad? previous = null;
        if (visual.isChangingContent && visual.previousImage.isDrawable)
        {
            StageTransition change = visual.changeTransition;
            float progress = visual.changeProgress;
            if (current is not null
                && change.kind == StageTransitionKind.CrossFade
                && image.SharesGeometryWith(visual.previousImage)
            ) {
                current = Create(visual, visual.previousImage, layer, color, quads.Count + 1);
                current.secondaryImage = image;
                current.crossFade = progress;
            }
            else
            {
                previous = Create(visual, visual.previousImage, layer, color, quads.Count);
                ApplyChange(previous, current, change, progress);
            }
        }

        StageTransition presence = visual.presenceTransition;
        float shown = visual.presence;
        foreach (StageQuad? quad in new[] { previous, current })
        {
            if (quad is null)
            {
                continue;
            }
            if (shown < 1f)
            {
                ApplyCoverage(quad, presence, shown, entering: true);
            }
            Place(quad, visual, layer, pose);
            if (quad.color.a > 0f)
            {
                quads.Add(quad);
            }
        }
    }

    private static StageQuad Create(
        StageVisual visual,
        StageImage image,
        StageLayer? layer,
        Color color,
        int sequence
    ) => new()
    {
        owner = visual.gameObject,
        image = image,
        color = color,
        flipX = visual.flipX,
        flipY = visual.flipY,
        layerOrder = layer?.order ?? 0,
        sortingOrder = visual.sortingOrder,
        sequence = sequence
    };

    private static void ApplyChange(
        StageQuad previous,
        StageQuad? next,
        StageTransition transition,
        float progress
    ) {
        switch (transition.kind)
        {
            case StageTransitionKind.Fade:
                Fade(previous, 1f - MathF.Min(1f, progress * 2f));
                Fade(next, MathF.Max(0f, progress * 2f - 1f));
                break;
            case StageTransitionKind.Slide:
                ApplyCoverage(previous, transition, 1f - progress, entering: false);
                if (next is not null)
                {
                    ApplyCoverage(next, transition, progress, entering: true);
                }
                break;
            case StageTransitionKind.Dissolve:
            case StageTransitionKind.Wipe:
                if (next is not null)
                {
                    ApplyCoverage(next, transition, progress, entering: true);
                }
                else
                {
                    ApplyCoverage(previous, transition, 1f - progress, entering: false);
                }
                break;
            default:
                Fade(previous, next is null ? 1f - progress : 1f - progress * progress);
                Fade(next, progress);
                break;
        }
    }

    private static void ApplyCoverage(
        StageQuad quad,
        StageTransition transition,
        float shown,
        bool entering
    ) {
        switch (transition.kind)
        {
            case StageTransitionKind.Dissolve when transition.mask is { isMissing: false } mask:
                quad.mask = mask;
                quad.coverageMode = StageCoverageMode.Mask;
                quad.coverageProgress = shown;
                quad.softness = transition.clampedSoftness;
                break;
            case StageTransitionKind.Wipe:
                quad.coverageMode = StageCoverageMode.Wipe;
                quad.coverageProgress = shown;
                quad.softness = transition.clampedSoftness;
                quad.wipe = transition.direction switch
                {
                    StageDirection.Left => new Vector3(-1f, 0f, 1f),
                    StageDirection.Up => new Vector3(0f, -1f, 1f),
                    StageDirection.Down => new Vector3(0f, 1f, 0f),
                    _ => new Vector3(1f, 0f, 0f)
                };
                break;
            case StageTransitionKind.Slide:
                Vector2 direction = transition.direction switch
                {
                    StageDirection.Left => new Vector2(-1f, 0f),
                    StageDirection.Up => new Vector2(0f, 1f),
                    StageDirection.Down => new Vector2(0f, -1f),
                    _ => new Vector2(1f, 0f)
                };
                float distance = transition.distance > 0f
                                 ? transition.distance
                                 : 0.5f * (direction.x != 0f ? quad.image.size.x : quad.image.size.y);
                Vector2 offset = direction * (distance * (1f - shown) * (entering ? -1f : 1f));
                quad.bottomLeft = new Vector3(offset.x, offset.y, 0f);
                Fade(quad, shown);
                break;
            default:
                Fade(quad, shown);
                break;
        }
    }

    private static void Fade(
        StageQuad? quad,
        float factor
    ) {
        if (quad is not null)
        {
            Color color = quad.color;
            quad.color = new Color(color.r, color.g, color.b, color.a * Math.Clamp(factor, 0f, 1f));
        }
    }

    private static void Place(
        StageQuad quad,
        StageVisual visual,
        StageLayer? layer,
        StageViewPose pose
    ) {
        // Until placement, bottomLeft carries the slide offset in local units.
        Vector3 slide = quad.bottomLeft;
        Vector2 size = quad.image.size;
        Vector2 pivot = quad.image.pivot;
        Vector2 scale = visual.presentationScale;
        Vector2 offset = visual.presentationOffset + visual.offset;
        float left = -pivot.x * size.x * scale.x + offset.x + slide.x;
        float bottom = -pivot.y * size.y * scale.y + offset.y + slide.y;
        float right = left + size.x * scale.x;
        float top = bottom + size.y * scale.y;
        Transform transform = visual.transform;
        quad.bottomLeft = Parallax(transform.TransformPoint(new Vector3(left, bottom, 0f)), layer, pose);
        quad.bottomRight = Parallax(transform.TransformPoint(new Vector3(right, bottom, 0f)), layer, pose);
        quad.topRight = Parallax(transform.TransformPoint(new Vector3(right, top, 0f)), layer, pose);
        quad.topLeft = Parallax(transform.TransformPoint(new Vector3(left, top, 0f)), layer, pose);
    }

    private static Vector3 Parallax(
        Vector3 point,
        StageLayer? layer,
        StageViewPose pose
    ) {
        if (layer is null || pose.parallaxCenter is not Vector2 camera)
        {
            return point;
        }
        float factor = layer.parallaxFactor;
        if (factor == 0f)
        {
            return point;
        }
        // A distant layer follows the camera by its factor and receives only the remaining share of the zoom.
        float zoom = MathF.Max(0.0001f, pose.parallaxZoom);
        float scale = (1f + (zoom - 1f) * (1f - factor)) / zoom;
        float x = point.x + camera.x * factor;
        float y = point.y + camera.y * factor;
        return new Vector3(camera.x + (x - camera.x) * scale, camera.y + (y - camera.y) * scale, point.z);
    }
}
