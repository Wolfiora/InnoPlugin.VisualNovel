using System;
using System.Collections.Generic;
using System.Linq;
using InnoEditor.Interactions;
using InnoEditor.Rendering;
using InnoEngine.Mathematics;
using InnoEngine.Scene;

namespace InnoPlugin.VisualNovel.UI.Editor;

/// <summary>
/// Turns the Scene View into the UI designer: one world unit is one reference pixel, elements are selected by
/// clicking their rectangle and moved with the host transform gizmo.
/// </summary>
[EditorViewportContributorExtension(
    "innoplugin.visualnovel.ui.viewport.scene",
    "inno.editor.viewport.scene",
    order: 2000,
    controllerPriority: 10,
    sceneLabel = "UI"
)]
public sealed class UISceneViewportContributor : EditorViewportContributor
{
    private const float FRAME_MARGIN = 1.15f;
    private readonly List<(UIElement element, Vector4 bounds)> m_regions = [];

    /// <inheritdoc/>
    public override bool CanContribute(EditorViewportContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return UIRenderModel.FindCanvas(context.content) is not null;
    }

    /// <inheritdoc/>
    public override EditorViewportNavigationProfile ConfigureNavigation(EditorViewportContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        InitializeNavigation(context);
        return new EditorViewportNavigationProfile(
            new EditorViewportNavigationProfileID("innoplugin.visualnovel.ui.navigation.scene"),
            EditorViewportNavigationCapabilities.Planar | EditorViewportNavigationCapabilities.FrameSelection,
            EditorViewportNavigationMode.Planar
        )
        {
            worldUp = Vector3.UP,
            focusBounds = SelectionBounds(context),
            minimumOrthographicSize = 8f,
            maximumOrthographicSize = 20000f
        };
    }

    /// <inheritdoc/>
    public override EditorViewportContribution Build(EditorViewportContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        InitializeNavigation(context);
        EditorViewportNavigationState navigation = context.navigation;
        float halfHeight = MathF.Max(0.001f, navigation.orthographicSize);
        float halfWidth = halfHeight * MathF.Max(1, context.pixelWidth) / MathF.Max(1, context.pixelHeight);
        Vector3 camera = navigation.position;
        Matrix view = Matrix.CreateTranslation(-camera.x, -camera.y, 0f);
        var projection = new Matrix(
            1f / halfWidth, 0f, 0f, 0f,
            0f, 1f / halfHeight, 0f, 0f,
            0f, 0f, 1f, 0f,
            0f, 0f, 0f, 1f
        );
        List<EditorViewportPickRegion> regions = [];
        m_regions.Clear();
        foreach (UICanvas canvas in UISceneLayout.Canvases(context.content))
        {
            // Later siblings draw on top, so they are offered to the picker first.
            foreach (UIElement element in UISceneLayout.Elements(canvas).Reverse())
            {
                (Vector2 center, Vector2 size) = UISceneLayout.Rect(element);
                float left = 0.5f + (center.x - size.x * 0.5f - camera.x) / (2f * halfWidth);
                float right = 0.5f + (center.x + size.x * 0.5f - camera.x) / (2f * halfWidth);
                float top = 0.5f - (center.y + size.y * 0.5f - camera.y) / (2f * halfHeight);
                float bottom = 0.5f - (center.y - size.y * 0.5f - camera.y) / (2f * halfHeight);
                m_regions.Add((element, new Vector4(left, top, right, bottom)));
                regions.Add(
                    new EditorViewportPickRegion(EditorObjectReference.Capture(element.gameObject), left, top, right, bottom)
                    {
                        origin = element.transform.localPosition,
                        horizontal = new Vector3(2f * halfWidth, 0f, 0f),
                        vertical = new Vector3(0f, -2f * halfHeight, 0f)
                    }
                );
            }
        }
        return new EditorViewportContribution(
            UIRenderModel.CreateFrameData(context.presentation.backgroundColor),
            UIRenderModel.sharedPipeline,
            manipulationSpace: new EditorViewportManipulationSpace(
                view,
                projection,
                isOrthographic: true,
                plane: EditorViewportManipulationPlane.XY
            )
        )
        {
            pickRegions = regions
        };
    }

    /// <inheritdoc/>
    public override void HandlePointer(EditorViewportPointerContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.button != 0)
        {
            return;
        }
        float x = context.x;
        float y = context.y;
        if (x > 1f || y > 1f)
        {
            x /= MathF.Max(1, context.viewport.pixelWidth);
            y /= MathF.Max(1, context.viewport.pixelHeight);
        }
        UIElement? best = null;
        float bestArea = float.MaxValue;
        foreach ((UIElement element, Vector4 bounds) in m_regions)
        {
            // The smallest rectangle under the pointer wins so nested and full-screen elements stay reachable.
            float area = (bounds.z - bounds.x) * (bounds.w - bounds.y);
            if (x >= bounds.x && x < bounds.z && y >= bounds.y && y < bounds.w && area < bestArea && !element.isDestroyed)
            {
                best = element;
                bestArea = area;
            }
        }
        context.Select(best?.gameObject);
    }

    private static void InitializeNavigation(EditorViewportContext context)
    {
        EditorViewportNavigationState navigation = context.navigation;
        if (navigation.isInitialized)
        {
            return;
        }
        Vector3 center = UIRenderModel.FindCanvas(context.content)?.transform.worldPosition ?? Vector3.ZERO;
        navigation.ConfigureOrthographic(
            new Vector3(center.x, center.y, -10f),
            Quaternion.identity,
            UICanvas.REFERENCE_HEIGHT * 0.5f * FRAME_MARGIN
        );
        navigation.pivot = new Vector3(center.x, center.y, 0f);
        navigation.focusDistance = 10f;
    }

    private static EditorViewportFocusBounds? SelectionBounds(EditorViewportContext context)
    {
        GameObject? owner = context.selectedTarget switch
        {
            GameObject gameObject when !gameObject.isDestroyed => gameObject,
            GameBehavior behavior when !behavior.isDestroyed => behavior.gameObject,
            _ => null
        };
        if (owner is null)
        {
            return null;
        }
        if (owner.GetComponent<UIElement>() is { } element)
        {
            (Vector2 center, Vector2 size) = UISceneLayout.Rect(element);
            return new EditorViewportFocusBounds(new Vector3(center.x, center.y, 0f), MathF.Max(32f, MathF.Max(size.x, size.y) * 0.6f));
        }
        return owner.GetComponent<UICanvas>() is not null
            ? new EditorViewportFocusBounds(owner.transform.worldPosition, UICanvas.REFERENCE_WIDTH * 0.6f)
            : null;
    }
}
