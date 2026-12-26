using InnoPlugin.VisualNovel.Stage;
using System;
using InnoEditor.Annotations;
using InnoEditor.Rendering;
using InnoEngine.Mathematics;
using InnoEngine.Scene;

namespace InnoPlugin.VisualNovel.Stage.Editor;

/// <summary>
/// Draws the stage authoring guides in the Scene viewport: the camera reference frame with its safe area, the
/// character anchor guides and baseline, and the outline and pivot of the selected stage object.
/// </summary>
[EditorGizmoProviderExtension("innoplugin.visualnovel.stage.scene-gizmos")]
public sealed class StageGizmoProvider : EditorGizmoProvider
{
    private const float SAFE_AREA = 0.9f;
    private const float ANCHOR_TICK = 0.03f;
    private const float PIVOT_CROSS = 0.012f;
    private const float MOVE_ARROW = 0.11f;

    /// <inheritdoc/>
    public override void Collect(
        EditorGizmoContext context,
        IEditorGizmoSink sink
    ) {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(sink);
        StageProjectSettings settings = StageProjectSettings.current;
        Vector2 half = settings.referenceSize * 0.5f;
        foreach (GameScene scene in context.content.GetValues<GameScene>())
        {
            if (scene.isDestroyed)
            {
                continue;
            }
            foreach (StageCamera camera in scene.GetComponents<StageCamera>())
            {
                if (!camera.isActiveAndEnabled)
                {
                    continue;
                }
                GameObject owner = camera.gameObject;
                sink.Icon(owner.identity, owner.transform.worldPosition, IconIDs.CAMERA);
                DrawCameraFrame(camera, half, sink);
                DrawAnchors(settings, half, sink);
            }
            foreach (StageVisual visual in scene.GetComponents<StageVisual>())
            {
                if (visual.gameObject.identity.runtimeIdentity == context.selected)
                {
                    DrawOutline(visual, half.y, sink);
                }
            }
        }
    }

    private static void DrawCameraFrame(
        StageCamera camera,
        Vector2 half,
        IEditorGizmoSink sink
    ) {
        Transform transform = camera.transform;
        float zoom = MathF.Max(0.0001f, camera.zoom);
        Vector2 view = half / zoom;
        DrawRectangle(transform, -view.x, -view.y, view.x, view.y, sink);
        // The inner rectangle marks the title-safe area: keep faces and important props inside it.
        DrawRectangle(transform, -view.x * SAFE_AREA, -view.y * SAFE_AREA, view.x * SAFE_AREA, view.y * SAFE_AREA, sink);
        float tick = view.y * 0.04f;
        sink.Line(transform.TransformPoint(new Vector3(-tick, 0f, 0f)), transform.TransformPoint(new Vector3(tick, 0f, 0f)));
        sink.Line(transform.TransformPoint(new Vector3(0f, -tick, 0f)), transform.TransformPoint(new Vector3(0f, tick, 0f)));
    }

    private static void DrawAnchors(
        StageProjectSettings settings,
        Vector2 half,
        IEditorGizmoSink sink
    ) {
        float tick = half.y * 2f * ANCHOR_TICK;
        float baseline = settings.GetAnchorPosition(StageAnchor.Center).y;
        sink.Line(new Vector3(-half.x, baseline, 0f), new Vector3(half.x, baseline, 0f));
        foreach (StageAnchor anchor in new[] { StageAnchor.Left, StageAnchor.Center, StageAnchor.Right })
        {
            Vector2 position = settings.GetAnchorPosition(anchor);
            sink.Line(new Vector3(position.x, position.y - tick, 0f), new Vector3(position.x, position.y + tick * 3f, 0f));
            sink.Line(new Vector3(position.x - tick, position.y + tick, 0f), new Vector3(position.x, position.y, 0f));
            sink.Line(new Vector3(position.x + tick, position.y + tick, 0f), new Vector3(position.x, position.y, 0f));
        }
    }

    private static void DrawOutline(
        StageVisual visual,
        float halfHeight,
        IEditorGizmoSink sink
    ) {
        if (!visual.TryGetLocalBounds(out Vector2 minimum, out Vector2 maximum))
        {
            return;
        }
        Transform transform = visual.transform;
        DrawRectangle(transform, minimum.x, minimum.y, maximum.x, maximum.y, sink);
        Vector3 pivot = transform.TransformPoint(new Vector3(visual.offset.x, visual.offset.y, 0f));
        float cross = halfHeight * 2f * PIVOT_CROSS;
        sink.Line(pivot + new Vector3(-cross, -cross, 0f), pivot + new Vector3(cross, cross, 0f));
        sink.Line(pivot + new Vector3(-cross, cross, 0f), pivot + new Vector3(cross, -cross, 0f));
        DrawArrow(pivot, transform.TransformPoint(Vector3.RIGHT) - transform.worldPosition, halfHeight * 2f * MOVE_ARROW, sink);
        DrawArrow(pivot, transform.TransformPoint(Vector3.UP) - transform.worldPosition, halfHeight * 2f * MOVE_ARROW, sink);
    }

    /// <summary>
    /// Draws one move-handle arrow from the pivot along a local axis of the selected image.
    /// </summary>
    private static void DrawArrow(
        Vector3 origin,
        Vector3 direction,
        float length,
        IEditorGizmoSink sink
    ) {
        float magnitude = MathF.Sqrt(direction.x * direction.x + direction.y * direction.y);
        if (!(magnitude > 0.0001f))
        {
            return;
        }
        var axis = new Vector3(direction.x / magnitude, direction.y / magnitude, 0f);
        var side = new Vector3(-axis.y, axis.x, 0f);
        Vector3 tip = origin + axis * length;
        float head = length * 0.22f;
        sink.Line(origin, tip);
        sink.Line(tip, tip - axis * head + side * (head * 0.5f));
        sink.Line(tip, tip - axis * head - side * (head * 0.5f));
        sink.Line(tip - axis * head + side * (head * 0.5f), tip - axis * head - side * (head * 0.5f));
    }

    private static void DrawRectangle(
        Transform transform,
        float left,
        float bottom,
        float right,
        float top,
        IEditorGizmoSink sink
    ) {
        Vector3[] corners =
        [
            transform.TransformPoint(new Vector3(left, bottom, 0f)),
            transform.TransformPoint(new Vector3(right, bottom, 0f)),
            transform.TransformPoint(new Vector3(right, top, 0f)),
            transform.TransformPoint(new Vector3(left, top, 0f))
        ];
        for (int index = 0; index < corners.Length; index++)
        {
            sink.Line(corners[index], corners[(index + 1) % corners.Length]);
        }
    }
}
