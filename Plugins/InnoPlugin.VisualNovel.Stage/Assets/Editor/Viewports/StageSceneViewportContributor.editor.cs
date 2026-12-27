using InnoPlugin.VisualNovel.Stage;
using System;
using System.Collections.Generic;
using InnoEditor.Interactions;
using InnoEditor.Rendering;
using InnoEngine.Mathematics;
using InnoEngine.Rendering;
using InnoEngine.Scene;

namespace InnoPlugin.VisualNovel.Stage.Editor;

/// <summary>
/// Draws the stage in the Scene viewport with free planar navigation, object picking and transform manipulation.
/// </summary>
/// <remarks>
/// The Scene viewport is the editing surface: it ignores the stage camera pose, shows the camera as a frame gizmo
/// and lets the host transform tools move, rotate and scale the picked stage objects on the XY plane.
/// </remarks>
[EditorViewportContributorExtension(
    "InnoPlugin.VisualNovel.Stage." + nameof(StageSceneViewportContributor),
    "inno.editor.viewport.scene",
    order: 1000,
    controllerPriority: 100,
    sceneLabel = "Stage"
)]
public sealed class StageSceneViewportContributor : EditorViewportContributor
{
    internal const string MOVE_TOOL = "stage/move";

    private const float FRAME_MARGIN = 1.15f;

    private readonly StageRenderer m_renderer = new();

    private StageViewFrame? m_latestFrame;

    /// <inheritdoc/>
    public override bool CanContribute(EditorViewportContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        foreach (GameScene scene in context.content.GetValues<GameScene>())
        {
            if (!scene.isDestroyed
                && scene.identity.persistentID == context.content.activeContent
                && (scene.GetComponents<StageCamera>().Count > 0
                    || scene.GetComponents<StageVisual>().Count > 0
                    || scene.GetComponents<StageLayer>().Count > 0)
            ) {
                return true;
            }
        }
        return false;
    }

    /// <inheritdoc/>
    public override EditorViewportNavigationProfile ConfigureNavigation(EditorViewportContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        InitializeNavigation(context);
        return new EditorViewportNavigationProfile(
            new EditorViewportNavigationProfileID("innoplugin.visualnovel.stage.navigation.scene"),
            EditorViewportNavigationCapabilities.Planar | EditorViewportNavigationCapabilities.FrameSelection,
            EditorViewportNavigationMode.Planar
        )
        {
            worldUp = Vector3.UP,
            focusBounds = TryGetSelectionBounds(context),
            minimumOrthographicSize = 0.01f,
            maximumOrthographicSize = 100000f
        };
    }

    /// <inheritdoc/>
    public override EditorViewportContribution Build(EditorViewportContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        InitializeNavigation(context);
        EditorViewportNavigationState navigation = context.navigation;
        float halfHeight = MathF.Max(0.0001f, navigation.orthographicSize);
        float halfWidth = halfHeight * context.pixelWidth / Math.Max(1, context.pixelHeight);
        var center = new Vector2(navigation.position.x, navigation.position.y);

        // Parallax is evaluated against the stage camera so layers stay where the Game viewport shows them while
        // the Scene viewport itself pans and zooms freely.
        StageCamera? camera = StageRenderer.FindCamera(context.content);
        Vector2? parallaxCenter = null;
        float parallaxZoom = 1f;
        if (camera is not null)
        {
            Vector3 position = camera.transform.worldPosition;
            parallaxCenter = new Vector2(position.x, position.y);
            parallaxZoom = camera.zoom;
        }

        m_latestFrame = m_renderer.BuildView(
            context.content,
            new StageViewPose(center, new Vector2(halfWidth, halfHeight), 0f, parallaxCenter, parallaxZoom),
            new RenderViewport(0, 0, context.pixelWidth, context.pixelHeight),
            context.presentation.backgroundColor,
            context.viewportID,
            context.viewContent,
            context.input,
            context.frameIndex
        );
        return new EditorViewportContribution(
            m_latestFrame.data,
            m_latestFrame.pipeline,
            manipulationSpace: new EditorViewportManipulationSpace(
                m_latestFrame.viewMatrix,
                m_latestFrame.projectionMatrix,
                isOrthographic: true,
                plane: EditorViewportManipulationPlane.XY
            )
        )
        {
            pickRegions = CapturePickRegions(m_latestFrame),
            tools = CaptureTools(context, m_latestFrame)
        };
    }

    /// <inheritdoc/>
    public override void HandlePointer(EditorViewportPointerContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.button != 0 || m_latestFrame is null)
        {
            return;
        }
        context.Select(m_latestFrame.Pick(context.x, context.y));
    }

    // The Move tool turns a stroke across the viewport into a displacement in the local space of the selected visual.
    private static List<EditorViewportControl> CaptureTools(
        EditorViewportContext context,
        StageViewFrame frame
    ) {
        List<EditorViewportControl> tools = [];
        GameObject? owner = context.selectedTarget switch
        {
            GameObject gameObject when !gameObject.isDestroyed => gameObject,
            GameBehavior behavior when !behavior.isDestroyed => behavior.gameObject,
            _ => null
        };
        if (owner is null
            || !owner.TryGetComponent<StageVisual>(out StageVisual? visual)
            || visual is null
            || MathF.Abs(Matrix.Determinant(owner.transform.localToWorldMatrix)) < MathHelper.TOLERANCE
        ) {
            return tools;
        }
        Vector2 origin = frame.ViewportToWorld(0f, 0f);
        Vector2 horizontal = frame.ViewportToWorld(1f, 0f) - origin;
        Vector2 vertical = frame.ViewportToWorld(0f, 1f) - origin;
        Matrix inverse = owner.transform.worldToLocalMatrix;
        Vector3 localHorizontal = Vector3.TransformNormal(new Vector3(horizontal.x, horizontal.y, 0f), inverse);
        Vector3 localVertical = Vector3.TransformNormal(new Vector3(vertical.x, vertical.y, 0f), inverse);
        tools.Add(
            new EditorViewportControl(
                MOVE_TOOL,
                "Move Stage Visual",
                visual.identity.persistentID,
                MOVE_TOOL,
                Vector2.ZERO,
                new Vector2(localHorizontal.x, localHorizontal.y),
                new Vector2(localVertical.x, localVertical.y)
            )
        );
        return tools;
    }

    private static List<EditorViewportPickRegion> CapturePickRegions(StageViewFrame frame)
    {
        Vector2 origin = frame.ViewportToWorld(0f, 0f);
        Vector2 horizontal = frame.ViewportToWorld(1f, 0f) - origin;
        Vector2 vertical = frame.ViewportToWorld(0f, 1f) - origin;
        var regions = new List<EditorViewportPickRegion>(frame.pickQuads.Count);
        foreach (StagePickQuad quad in frame.pickQuads)
        {
            // The region rectangle is the unit square of the quad: (0,0) at its top-left corner, (1,1) at its
            // bottom-right corner. The sample mapping converts normalized image coordinates into that square.
            var edgeU = new Vector2(quad.topRight.x - quad.topLeft.x, quad.topRight.y - quad.topLeft.y);
            var edgeV = new Vector2(quad.bottomLeft.x - quad.topLeft.x, quad.bottomLeft.y - quad.topLeft.y);
            float determinant = edgeU.x * edgeV.y - edgeV.x * edgeU.y;
            if (!float.IsFinite(determinant) || MathF.Abs(determinant) < 1E-12f)
            {
                continue;
            }
            Vector2 ToSquare(Vector2 world)
                => new((world.x * edgeV.y - world.y * edgeV.x) / determinant, (world.y * edgeU.x - world.x * edgeU.y) / determinant);

            Transform transform = quad.owner.transform;
            var moveHorizontal = new Vector3(horizontal.x, horizontal.y, 0f);
            var moveVertical = new Vector3(vertical.x, vertical.y, 0f);
            if (transform.parent is { } parent)
            {
                if (MathF.Abs(Matrix.Determinant(parent.localToWorldMatrix)) < MathHelper.TOLERANCE)
                {
                    moveHorizontal = moveVertical = Vector3.ZERO;
                }
                else
                {
                    Matrix inverse = parent.worldToLocalMatrix;
                    moveHorizontal = Vector3.TransformNormal(moveHorizontal, inverse);
                    moveVertical = Vector3.TransformNormal(moveVertical, inverse);
                }
            }
            regions.Add(new EditorViewportPickRegion(EditorObjectReference.Capture(quad.owner), 0f, 0f, 1f, 1f)
            {
                sampleOrigin = ToSquare(origin - new Vector2(quad.topLeft.x, quad.topLeft.y)),
                sampleHorizontal = ToSquare(horizontal),
                sampleVertical = ToSquare(vertical),
                origin = transform.localPosition,
                horizontal = moveHorizontal,
                vertical = moveVertical
            });
        }
        return regions;
    }

    private static void InitializeNavigation(EditorViewportContext context)
    {
        EditorViewportNavigationState navigation = context.navigation;
        if (navigation.isInitialized)
        {
            return;
        }
        // Start framed on the reference frame of the stage camera so the whole stage is visible with a margin.
        StageCamera? camera = StageRenderer.FindCamera(context.content);
        Vector2 half = StageProjectSettings.current.referenceSize * 0.5f;
        Vector3 center = camera?.transform.worldPosition ?? Vector3.ZERO;
        float aspect = (float)context.pixelWidth / Math.Max(1, context.pixelHeight);
        float size = MathF.Max(half.y, half.x / MathF.Max(0.01f, aspect)) * FRAME_MARGIN;
        navigation.ConfigureOrthographic(new Vector3(center.x, center.y, -10f), Quaternion.identity, MathF.Max(0.01f, size));
        navigation.focusDistance = 10f;
        navigation.pivot = new Vector3(center.x, center.y, 0f);
    }

    private static EditorViewportFocusBounds? TryGetSelectionBounds(EditorViewportContext context)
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
        float radius = 0.5f;
        if (owner.TryGetComponent<StageVisual>(out StageVisual? visual) && visual is not null)
        {
            Vector2 size = visual.size;
            Vector3 scale = owner.transform.worldScale;
            radius = MathF.Max(radius, MathF.Max(size.x * MathF.Abs(scale.x), size.y * MathF.Abs(scale.y)) * 0.6f);
        }
        else if (owner.TryGetComponent<StageCamera>(out _))
        {
            Vector2 half = StageProjectSettings.current.referenceSize * 0.5f;
            radius = MathF.Max(half.x, half.y) * FRAME_MARGIN;
        }
        return new EditorViewportFocusBounds(owner.transform.worldPosition, radius);
    }
}
