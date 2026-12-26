using System;
using System.Collections.Generic;
using System.Linq;
using InnoEngine.Input;
using InnoEngine.Mathematics;
using InnoEngine.References;
using InnoEngine.Rendering;
using InnoEngine.Scene;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Builds stage frames for host outputs and selects the camera that renders them.
/// </summary>
/// <remarks>
/// The runtime render model and the Editor viewports share this type so Scene View, Game View and exported
/// players draw the stage through the same extraction and pipeline.
/// </remarks>
public sealed class StageRenderer
{
    private readonly RenderPipelineAsset m_pipeline = new() { pipelineTypeId = StageIDs.PIPELINE };

    /// <summary>
    /// Gets the pipeline asset that encodes stage frames.
    /// </summary>
    public RenderPipelineAsset pipeline => m_pipeline;

    /// <summary>
    /// Finds the enabled stage camera with the highest priority.
    /// </summary>
    /// <param name="content">
    /// The scenes visible to the output.
    /// </param>
    /// <returns>
    /// The selected camera, or <see langword="null"/> when no enabled stage camera exists.
    /// </returns>
    public static StageCamera? FindCamera(ContentReadScope content)
    {
        ArgumentNullException.ThrowIfNull(content);
        StageCamera? selected = null;
        foreach (GameScene scene in content.GetValues<GameScene>())
        {
            if (scene.isDestroyed)
            {
                continue;
            }
            foreach (StageCamera camera in scene.GetComponents<StageCamera>())
            {
                if (camera.isActiveAndEnabled && (selected is null || camera.priority > selected.priority))
                {
                    selected = camera;
                }
            }
        }
        return selected;
    }

    /// <summary>
    /// Determines whether any visible scene contains stage content.
    /// </summary>
    /// <param name="content">
    /// The scenes visible to the output.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when a scene contains a stage camera, visual or layer; otherwise
    /// <see langword="false"/>.
    /// </returns>
    public static bool HasStageContent(ContentReadScope content)
    {
        ArgumentNullException.ThrowIfNull(content);
        foreach (GameScene scene in content.GetValues<GameScene>())
        {
            if (!scene.isDestroyed
                && (scene.GetComponents<StageCamera>().Count > 0
                    || scene.GetComponents<StageVisual>().Count > 0
                    || scene.GetComponents<StageLayer>().Count > 0)
            ) {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Computes the view a stage camera produces for an output size, including shake and parallax.
    /// </summary>
    /// <param name="camera">
    /// The camera to evaluate.
    /// </param>
    /// <param name="pixelWidth">
    /// The output width in pixels.
    /// </param>
    /// <param name="pixelHeight">
    /// The output height in pixels.
    /// </param>
    /// <returns>
    /// The camera view pose.
    /// </returns>
    public static StageViewPose GetCameraPose(
        StageCamera camera,
        int pixelWidth,
        int pixelHeight
    ) {
        ArgumentNullException.ThrowIfNull(camera);
        Vector3 position = camera.transform.worldPosition;
        var center = new Vector2(position.x + camera.shakeOffset.x, position.y + camera.shakeOffset.y);
        return new StageViewPose(
            center,
            camera.GetViewHalfExtents(pixelWidth, pixelHeight),
            camera.transform.worldRotation.ToEulerAnglesZYX().z,
            center,
            camera.zoom
        );
    }

    /// <summary>
    /// Builds the stage frame of a host viewport for an explicit view pose.
    /// </summary>
    /// <param name="content">
    /// The scenes visible to the output.
    /// </param>
    /// <param name="pose">
    /// The view pose to draw from.
    /// </param>
    /// <param name="viewport">
    /// The output rectangle in pixels.
    /// </param>
    /// <param name="clearColor">
    /// The color that clears the output.
    /// </param>
    /// <param name="sessionID">
    /// The stable identity of the output.
    /// </param>
    /// <param name="viewContent">
    /// The external view content collector of the output, or <see langword="null"/> to draw the stage only.
    /// </param>
    /// <param name="input">
    /// The input routed to external view content.
    /// </param>
    /// <param name="frameIndex">
    /// The host frame index.
    /// </param>
    /// <returns>
    /// The built frame with its pipeline input and picking data.
    /// </returns>
    public StageViewFrame BuildView(
        ContentReadScope content,
        StageViewPose pose,
        RenderViewport viewport,
        Color clearColor,
        string sessionID,
        IViewContentCollector? viewContent,
        RenderOutputInput input,
        ulong frameIndex
    ) {
        ArgumentNullException.ThrowIfNull(content);
        return new StageViewFrame(
            BuildFrame(content, pose, viewport, clearColor, true, sessionID, viewContent, input, frameIndex, 0f),
            m_pipeline
        );
    }

    internal StageFrame BuildFrame(
        ContentReadScope content,
        StageViewPose pose,
        RenderViewport viewport,
        Color clearColor,
        bool clearTarget,
        string sessionID,
        IViewContentCollector? viewContent,
        RenderOutputInput input,
        ulong frameIndex,
        float deltaTime
    ) {
        StageFrame frame = StageFrameBuilder.Build(
            content.GetValues<GameScene>(),
            pose,
            new RenderViewport(0, 0, viewport.width, viewport.height),
            clearColor,
            clearTarget,
            "stage/" + sessionID
        );
        if (viewContent is null)
        {
            return frame;
        }
        IReadOnlyList<ViewContentItem> items = viewContent.Collect(
            new ViewContentContext(content, sessionID, frame.view, frameIndex, deltaTime, input)
        );
        if (items.Count == 0)
        {
            return frame;
        }
        RouteInput(items, frame.view, input, frameIndex);
        return new StageFrame
        {
            view = frame.view,
            clearColor = frame.clearColor,
            clearTarget = frame.clearTarget,
            viewCenter = frame.viewCenter,
            viewHalfExtents = frame.viewHalfExtents,
            viewRoll = frame.viewRoll,
            quads = frame.quads,
            viewContent = items
        };
    }

    internal static RenderFrameData CreateData(StageFrame frame)
    {
        var data = new RenderFrameData();
        data.Set(StageIDs.frameChannel, frame);
        return data;
    }

    private static void RouteInput(
        IReadOnlyList<ViewContentItem> items,
        RenderView view,
        RenderOutputInput input,
        ulong frameIndex
    ) {
        // External content draws in submission order, so the last pointer target is the front-most one.
        var targets = new List<IViewPointerTarget>();
        for (int index = items.Count - 1; index >= 0; index--)
        {
            if (items[index].pointerTarget is { } pointer && !targets.Contains(pointer))
            {
                targets.Add(pointer);
            }
        }
        if (targets.Count == 0)
        {
            return;
        }
        if (!input.interactionEnabled)
        {
            foreach (IViewPointerTarget pointer in targets)
            {
                pointer.SetKeyboardFocus(false);
                pointer.Advance(RenderOutputInput.suspended, default, frameIndex);
            }
            return;
        }

        IViewPointerTarget? target = Pick(input, out Vector2 targetPosition);
        foreach (IViewPointerTarget pointer in targets)
        {
            if (pointer is IProjectedPointerTarget surface)
            {
                surface.BindProjection(
                    view,
                    position => ReferenceEquals(Pick(new RenderOutputInput(position, true, InputSnapshot.empty), out _), pointer)
                );
            }
        }
        if (input.buttonsPressed.Count > 0)
        {
            foreach (IViewPointerTarget pointer in targets)
            {
                pointer.SetKeyboardFocus(ReferenceEquals(pointer, target));
            }
        }
        IViewPointerTarget? keyboardTarget = targets.FirstOrDefault(static pointer => pointer.hasKeyboardFocus);
        foreach (IViewPointerTarget pointer in targets)
        {
            bool receivesPointer = ReferenceEquals(pointer, target);
            bool receivesKeyboard = ReferenceEquals(pointer, keyboardTarget);
            RenderOutputInput routed = receivesPointer && receivesKeyboard ? input
                                       : receivesPointer ? Select(input, pointerOnly: true)
                                       : receivesKeyboard ? Select(input, pointerOnly: false)
                                       : RenderOutputInput.empty;
            pointer.Advance(routed, receivesPointer ? targetPosition : default, frameIndex);
        }

        IViewPointerTarget? Pick(
            RenderOutputInput sample,
            out Vector2 local
        ) {
            local = default;
            foreach (IViewPointerTarget pointer in targets)
            {
                if (pointer.hasPointerCapture)
                {
                    _ = pointer.TryHit(view, sample, out local);
                    return pointer;
                }
            }
            if (!sample.pointerInside)
            {
                return null;
            }
            foreach (IViewPointerTarget pointer in targets)
            {
                if (pointer.TryHit(view, sample, out local))
                {
                    return pointer;
                }
            }
            return null;
        }
    }

    private static RenderOutputInput Select(
        RenderOutputInput input,
        bool pointerOnly
    ) {
        InputSnapshot source = input.snapshot;
        if (pointerOnly)
        {
            var pointerFrame = new InputSnapshot(
                source.frameIndex,
                mouseButtonsPressed: source.mouseButtonsPressed,
                mouseButtonsReleased: source.mouseButtonsReleased,
                mousePosition: source.mousePosition,
                mouseDelta: source.mouseDelta,
                scrollDelta: source.scrollDelta,
                modifiers: source.modifiers,
                changes: source.changes.Where(static change => IsPointerChange(change.kind) || change.kind == InputChangeKind.FocusLost)
            );
            return new RenderOutputInput(input.pointerPosition, input.pointerInside, pointerFrame, input.interactionEnabled);
        }
        var keyboardFrame = new InputSnapshot(
            source.frameIndex,
            keysPressed: source.keysPressed,
            keysReleased: source.keysReleased,
            modifiers: source.modifiers,
            textInput: source.textInput,
            changes: source.changes.Where(static change => !IsPointerChange(change.kind)),
            composition: source.composition
        );
        return new RenderOutputInput(default, false, keyboardFrame, input.interactionEnabled);
    }

    private static bool IsPointerChange(InputChangeKind kind)
        => kind is InputChangeKind.PointerMoved
               or InputChangeKind.ButtonPressed
               or InputChangeKind.ButtonReleased
               or InputChangeKind.Scrolled;
}
