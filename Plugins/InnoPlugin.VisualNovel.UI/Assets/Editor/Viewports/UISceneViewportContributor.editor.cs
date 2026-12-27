using System;
using System.Collections.Generic;
using System.Globalization;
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
    internal const string MOVE_TOOL = "ui/move";
    internal const string RESIZE_TOOL = "ui/resize";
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
        List<EditorViewportControl> tools = [];
        m_regions.Clear();
        foreach (UICanvas canvas in UISceneLayout.Canvases(context.content))
        {
            foreach (UIElement element in UISceneLayout.Elements(canvas))
            {
                (Vector2 center, Vector2 size) = UISceneLayout.Rect(canvas, element);
                float left = 0.5f + (center.x - size.x * 0.5f - camera.x) / (2f * halfWidth);
                float right = 0.5f + (center.x + size.x * 0.5f - camera.x) / (2f * halfWidth);
                float top = 0.5f - (center.y + size.y * 0.5f - camera.y) / (2f * halfHeight);
                float bottom = 0.5f - (center.y - size.y * 0.5f - camera.y) / (2f * halfHeight);
                m_regions.Add((element, new Vector4(left, top, right, bottom)));
                if (ReferenceEquals(context.selectedTarget, element.gameObject))
                {
                    AddTools(tools, element, new Vector4(left, top, right, bottom), halfWidth, halfHeight);
                }
            }
        }
        // The host offers the last matching region first; the smallest rectangle goes last so nested and
        // full-screen elements stay reachable, and later siblings win ties because they draw on top.
        foreach ((UIElement element, Vector4 bounds) in m_regions.OrderByDescending(Area))
        {
            regions.Add(
                new EditorViewportPickRegion(
                    EditorObjectReference.Capture(element.gameObject),
                    bounds.x,
                    bounds.y,
                    bounds.z,
                    bounds.w
                )
            );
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
            pickRegions = regions,
            tools = tools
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

    private static float Area((UIElement element, Vector4 bounds) region)
        => (region.bounds.z - region.bounds.x) * (region.bounds.w - region.bounds.y);

    private static void AddTools(
        List<EditorViewportControl> tools,
        UIElement element,
        Vector4 bounds,
        float halfWidth,
        float halfHeight
    ) {
        Guid id = element.identity.persistentID;
        var horizontal = new Vector2(2f * halfWidth, 0f);
        var vertical = new Vector2(0f, -2f * halfHeight);
        tools.Add(new EditorViewportControl(MOVE_TOOL, "Move UI Element", id, MOVE_TOOL, Vector2.ZERO, horizontal, vertical));
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                if (x == 0 && y == 0)
                {
                    continue;
                }
                var handle = new Vector2(
                    (bounds.x + bounds.z) * 0.5f + x * (bounds.z - bounds.x) * 0.5f,
                    (bounds.y + bounds.w) * 0.5f - y * (bounds.w - bounds.y) * 0.5f
                );
                tools.Add(
                    new EditorViewportControl(
                        RESIZE_TOOL,
                        "Resize UI Element",
                        id,
                        RESIZE_TOOL + "/" + x.ToString(CultureInfo.InvariantCulture) + "/" + y.ToString(CultureInfo.InvariantCulture),
                        Vector2.ZERO,
                        horizontal,
                        vertical,
                        handle
                    )
                );
            }
        }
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
        if (owner.GetComponent<UIElement>() is { canvas: { } canvas } element)
        {
            (Vector2 center, Vector2 size) = UISceneLayout.Rect(canvas, element);
            return new EditorViewportFocusBounds(new Vector3(center.x, center.y, 0f), MathF.Max(32f, MathF.Max(size.x, size.y) * 0.6f));
        }
        return owner.GetComponent<UICanvas>() is not null
            ? new EditorViewportFocusBounds(owner.transform.worldPosition, UICanvas.REFERENCE_WIDTH * 0.6f)
            : null;
    }
}
