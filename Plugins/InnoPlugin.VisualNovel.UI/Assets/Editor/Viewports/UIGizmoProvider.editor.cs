using System;
using InnoEditor.Annotations;
using InnoEditor.Rendering;
using InnoEngine.Mathematics;
using InnoEngine.Scene;

namespace InnoPlugin.VisualNovel.UI.Editor;

/// <summary>
/// Draws the reference frame, every element rectangle and the selected element's anchor guides in the Scene View.
/// </summary>
[EditorGizmoProviderExtension("innoplugin.visualnovel.ui.scene-gizmos")]
public sealed class UIGizmoProvider : EditorGizmoProvider
{
    private const float CORNER = 28f;
    private const float MOVE_ARROW = 96f;
    private const float SAFE_INSET = 0.05f;

    /// <inheritdoc/>
    public override void Collect(
        EditorGizmoContext context,
        IEditorGizmoSink sink
    ) {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(sink);
        foreach (UICanvas canvas in UISceneLayout.Canvases(context.content))
        {
            Vector3 origin = canvas.transform.worldPosition;
            var center = new Vector2(origin.x, origin.y);
            var frame = new Vector2(UICanvas.REFERENCE_WIDTH, UICanvas.REFERENCE_HEIGHT);
            Box(sink, center, frame);
            Corners(sink, center, frame * (1f - SAFE_INSET * 2f), CORNER * 2f);
            foreach (UIElement element in UISceneLayout.Elements(canvas))
            {
                (Vector2 position, Vector2 size) = UISceneLayout.Rect(canvas, element);
                GameObject owner = element.gameObject;
                if (owner.identity.runtimeIdentity != context.selected)
                {
                    if (element.visible)
                    {
                        Box(sink, position, size);
                    }
                    else
                    {
                        Corners(sink, position, size, CORNER);
                    }
                    continue;
                }
                Box(sink, position, size);
                Box(sink, position, size + new Vector2(8f, 8f));
                Handles(sink, position, size);
                Arrow(sink, position.x, position.y, position.x + MOVE_ARROW, position.y);
                Arrow(sink, position.x, position.y, position.x, position.y + MOVE_ARROW);
                AnchorGuides(sink, element, position, size, center, frame);
            }
        }
    }

    private static void Box(
        IEditorGizmoSink sink,
        Vector2 center,
        Vector2 size
    ) {
        float left = center.x - size.x * 0.5f;
        float right = center.x + size.x * 0.5f;
        float bottom = center.y - size.y * 0.5f;
        float top = center.y + size.y * 0.5f;
        Line(sink, left, bottom, right, bottom);
        Line(sink, right, bottom, right, top);
        Line(sink, right, top, left, top);
        Line(sink, left, top, left, bottom);
    }

    private static void Corners(
        IEditorGizmoSink sink,
        Vector2 center,
        Vector2 size,
        float length
    ) {
        float tick = MathF.Min(length, MathF.Min(size.x, size.y) * 0.25f);
        for (int index = 0; index < 4; index++)
        {
            float signX = (index & 1) == 0 ? -1f : 1f;
            float signY = (index & 2) == 0 ? -1f : 1f;
            float x = center.x + signX * size.x * 0.5f;
            float y = center.y + signY * size.y * 0.5f;
            Line(sink, x, y, x - signX * tick, y);
            Line(sink, x, y, x, y - signY * tick);
        }
    }

    private static void Handles(
        IEditorGizmoSink sink,
        Vector2 center,
        Vector2 size
    ) {
        float extent = Math.Clamp(MathF.Min(size.x, size.y) * 0.04f, 5f, 12f);
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                if (x == 0 && y == 0)
                {
                    continue;
                }
                Box(
                    sink,
                    new Vector2(center.x + x * size.x * 0.5f, center.y + y * size.y * 0.5f),
                    new Vector2(extent * 2f, extent * 2f)
                );
            }
        }
    }

    private static void AnchorGuides(
        IEditorGizmoSink sink,
        UIElement element,
        Vector2 position,
        Vector2 size,
        Vector2 frameCenter,
        Vector2 frame
    ) {
        float left = frameCenter.x - frame.x * 0.5f;
        float right = frameCenter.x + frame.x * 0.5f;
        float bottom = frameCenter.y - frame.y * 0.5f;
        float top = frameCenter.y + frame.y * 0.5f;
        if (element.horizontalAnchor is UIHorizontalAnchor.Left or UIHorizontalAnchor.Stretch)
        {
            Arrow(sink, position.x - size.x * 0.5f, position.y, left, position.y);
        }
        if (element.horizontalAnchor is UIHorizontalAnchor.Right or UIHorizontalAnchor.Stretch)
        {
            Arrow(sink, position.x + size.x * 0.5f, position.y, right, position.y);
        }
        if (element.horizontalAnchor == UIHorizontalAnchor.Center)
        {
            Line(sink, frameCenter.x, position.y - CORNER, frameCenter.x, position.y + CORNER);
            Line(sink, position.x, position.y, frameCenter.x, position.y);
        }
        if (element.verticalAnchor is UIVerticalAnchor.Bottom or UIVerticalAnchor.Stretch)
        {
            Arrow(sink, position.x, position.y - size.y * 0.5f, position.x, bottom);
        }
        if (element.verticalAnchor is UIVerticalAnchor.Top or UIVerticalAnchor.Stretch)
        {
            Arrow(sink, position.x, position.y + size.y * 0.5f, position.x, top);
        }
        if (element.verticalAnchor == UIVerticalAnchor.Middle)
        {
            Line(sink, position.x - CORNER, frameCenter.y, position.x + CORNER, frameCenter.y);
            Line(sink, position.x, position.y, position.x, frameCenter.y);
        }
    }

    private static void Arrow(
        IEditorGizmoSink sink,
        float fromX,
        float fromY,
        float toX,
        float toY
    ) {
        Line(sink, fromX, fromY, toX, toY);
        float length = MathF.Sqrt((toX - fromX) * (toX - fromX) + (toY - fromY) * (toY - fromY));
        if (length < 1f)
        {
            return;
        }
        float head = MathF.Min(14f, length * 0.5f);
        float directionX = (toX - fromX) / length;
        float directionY = (toY - fromY) / length;
        float baseX = toX - directionX * head;
        float baseY = toY - directionY * head;
        Line(sink, toX, toY, baseX - directionY * head * 0.5f, baseY + directionX * head * 0.5f);
        Line(sink, toX, toY, baseX + directionY * head * 0.5f, baseY - directionX * head * 0.5f);
    }

    private static void Line(
        IEditorGizmoSink sink,
        float fromX,
        float fromY,
        float toX,
        float toY
    ) => sink.Line(new Vector3(fromX, fromY, 0f), new Vector3(toX, toY, 0f));
}
