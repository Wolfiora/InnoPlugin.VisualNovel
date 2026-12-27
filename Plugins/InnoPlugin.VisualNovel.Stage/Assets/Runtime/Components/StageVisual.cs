using System;
using InnoEditor.Annotations;
using InnoEngine.Core;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Scene;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Provides the appearance, visibility, transition and tween behavior shared by every drawable stage component.
/// </summary>
/// <remarks>
/// The serialized properties always describe the target state. Running transitions only affect presentation, so a
/// scene saved or captured mid-transition restores to the state the transition was heading toward.
/// </remarks>
[StableTypeID("6c1f4e8a-2d7b-4b90-a3c5-0e9d7f2b4a08")]
public abstract class StageVisual : GameBehavior
{
    private readonly StageOperationQueue m_operations = new();
    private StageTransition m_presenceTransition;
    private float m_presence = 1f;
    private bool m_presenceActive;
    private StageTransition m_changeTransition;
    private StageImage m_previousImage;
    private float m_changeProgress = 1f;
    private bool m_changeActive;
    private StageOperation? m_presenceOperation;
    private StageOperation? m_changeOperation;
    private float m_opacity = 1f;

    /// <summary>
    /// Gets or sets a value indicating whether the visual is shown. Use <see cref="Show"/> and <see cref="Hide"/>
    /// to change it with a transition.
    /// </summary>
    [SerializableProperty]
    [Header("Appearance", "Tint, opacity and mirroring are applied when the visual is drawn; the source image is never modified.")]
    [Tooltip("Whether the visual is drawn. Hidden visuals keep their state and can be shown again with a transition.")]
    public bool visible { get; set; } = true;

    /// <summary>
    /// Gets or sets the displacement of the image from the Transform position, in local stage units. The Scene View
    /// Move tool edits this value.
    /// </summary>
    [SerializableProperty]
    [Tooltip("Displacement of the image from the Transform position, in stage units. Drag with the Scene View Move tool.")]
    public Vector2 offset { get; set; }

    /// <summary>
    /// Gets or sets the color multiplied with the image.
    /// </summary>
    [SerializableProperty]
    [Tooltip("Color multiplied with the image.")]
    [InspectorName("Tint (RGBA)")]
    public Vector4 tintRgba { get; set; } = new(1f, 1f, 1f, 1f);

    /// <summary>
    /// Gets or sets the color multiplied with the image.
    /// </summary>
    public Color tint
    {
        get => new(tintRgba.x, tintRgba.y, tintRgba.z, tintRgba.w);
        set => tintRgba = new Vector4(value.r, value.g, value.b, value.a);
    }

    /// <summary>
    /// Gets or sets the opacity from zero (transparent) to one (opaque).
    /// </summary>
    [SerializableProperty]
    [Range(0f, 1f)]
    [Tooltip("Opacity multiplied with the tint alpha and the owning layer opacity.")]
    public float opacity
    {
        get => m_opacity;
        set => m_opacity = float.IsFinite(value) ? Math.Clamp(value, 0f, 1f) : 1f;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the image is mirrored horizontally.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Flip X")]
    public bool flipX { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the image is mirrored vertically.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Flip Y")]
    public bool flipY { get; set; }

    /// <summary>
    /// Gets or sets the draw order inside the owning layer; larger values draw in front.
    /// </summary>
    [SerializableProperty]
    [Header("Sorting", "Visuals sort by layer order first, then by this order, then by hierarchy order.")]
    [InspectorName("Order In Layer")]
    [Tooltip("Larger values draw in front of smaller values inside the same Stage Layer.")]
    public int sortingOrder { get; set; }

    /// <summary>
    /// Gets a value indicating whether a show, hide, content or tween operation is still running.
    /// </summary>
    public bool isTransitioning => !m_operations.isIdle;

    /// <summary>
    /// Gets the world-space size of the current image in world units, or zero when nothing is assigned.
    /// </summary>
    public Vector2 size => ResolveImage().size;

    /// <summary>
    /// Shows the visual with a transition.
    /// </summary>
    /// <param name="transition">
    /// The transition to play; an instant transition shows the visual immediately.
    /// </param>
    /// <returns>
    /// The running operation, already completed when the transition is instant.
    /// </returns>
    public StageOperation Show(StageTransition transition = default) => SetPresence(true, transition);

    /// <summary>
    /// Hides the visual with a transition.
    /// </summary>
    /// <param name="transition">
    /// The transition to play; an instant transition hides the visual immediately.
    /// </param>
    /// <returns>
    /// The running operation, already completed when the transition is instant.
    /// </returns>
    public StageOperation Hide(StageTransition transition = default) => SetPresence(false, transition);

    /// <summary>
    /// Tweens the local position.
    /// </summary>
    /// <param name="localPosition">
    /// The target local position.
    /// </param>
    /// <param name="duration">
    /// The duration in seconds.
    /// </param>
    /// <param name="easing">
    /// The timing curve.
    /// </param>
    /// <returns>
    /// The running operation.
    /// </returns>
    public StageOperation MoveTo(
        Vector3 localPosition,
        float duration,
        StageEasing easing = StageEasing.EaseInOut
    ) {
        Vector3 start = transform.localPosition;
        return m_operations.Start(
            duration,
            easing,
            progress => transform.localPosition = Vector3.Lerp(start, localPosition, progress)
        );
    }

    /// <summary>
    /// Tweens the local scale.
    /// </summary>
    /// <param name="localScale">
    /// The target local scale.
    /// </param>
    /// <param name="duration">
    /// The duration in seconds.
    /// </param>
    /// <param name="easing">
    /// The timing curve.
    /// </param>
    /// <returns>
    /// The running operation.
    /// </returns>
    public StageOperation ScaleTo(
        Vector3 localScale,
        float duration,
        StageEasing easing = StageEasing.EaseInOut
    ) {
        Vector3 start = transform.localScale;
        return m_operations.Start(
            duration,
            easing,
            progress => transform.localScale = Vector3.Lerp(start, localScale, progress)
        );
    }

    /// <summary>
    /// Tweens the local rotation around the Z axis.
    /// </summary>
    /// <param name="degrees">
    /// The target rotation in degrees.
    /// </param>
    /// <param name="duration">
    /// The duration in seconds.
    /// </param>
    /// <param name="easing">
    /// The timing curve.
    /// </param>
    /// <returns>
    /// The running operation.
    /// </returns>
    public StageOperation RotateTo(
        float degrees,
        float duration,
        StageEasing easing = StageEasing.EaseInOut
    ) {
        Vector3 start = transform.localEulerAnglesXYZDegrees;
        return m_operations.Start(
            duration,
            easing,
            progress => transform.localEulerAnglesXYZDegrees = new Vector3(
                start.x,
                start.y,
                start.z + (degrees - start.z) * progress
            )
        );
    }

    /// <summary>
    /// Tweens the tint color.
    /// </summary>
    /// <param name="color">
    /// The target tint.
    /// </param>
    /// <param name="duration">
    /// The duration in seconds.
    /// </param>
    /// <param name="easing">
    /// The timing curve.
    /// </param>
    /// <returns>
    /// The running operation.
    /// </returns>
    public StageOperation TintTo(
        Color color,
        float duration,
        StageEasing easing = StageEasing.EaseInOut
    ) {
        Color start = tint;
        return m_operations.Start(
            duration,
            easing,
            progress => tint = new Color(
                start.r + (color.r - start.r) * progress,
                start.g + (color.g - start.g) * progress,
                start.b + (color.b - start.b) * progress,
                start.a + (color.a - start.a) * progress
            )
        );
    }

    /// <summary>
    /// Tweens the opacity.
    /// </summary>
    /// <param name="value">
    /// The target opacity from zero to one.
    /// </param>
    /// <param name="duration">
    /// The duration in seconds.
    /// </param>
    /// <param name="easing">
    /// The timing curve.
    /// </param>
    /// <returns>
    /// The running operation.
    /// </returns>
    public StageOperation FadeTo(
        float value,
        float duration,
        StageEasing easing = StageEasing.EaseInOut
    ) {
        float start = opacity;
        return m_operations.Start(duration, easing, progress => opacity = start + (value - start) * progress);
    }

    /// <summary>
    /// Completes every running operation of this visual immediately, leaving it in its target state.
    /// </summary>
    public void SkipTransitions() => m_operations.SkipAll();

    /// <summary>
    /// Advances running operations by an explicit time step. The scene update calls this automatically; call it
    /// directly only to drive the visual outside Play, such as from an editor preview or a test.
    /// </summary>
    /// <param name="deltaTime">
    /// The elapsed time in seconds.
    /// </param>
    public void Advance(float deltaTime)
    {
        m_operations.Advance(deltaTime);
        OnAdvance(deltaTime);
    }

    /// <summary>
    /// Advances running operations by the frame time.
    /// </summary>
    protected override void Update() => Advance(Time.deltaTime);

    /// <summary>
    /// Stops running operations when the visual is disabled.
    /// </summary>
    protected override void OnDisable()
    {
        // A destroyed or detached object can no longer take the end state, so its operations are only released.
        if (!gameObject.isRuntimeValid)
        {
            m_operations.CancelAll();
            return;
        }
        m_operations.SkipAll();
    }

    internal StageOperationQueue operations => m_operations;

    internal bool hasPresentation => visible || m_presenceActive;

    internal float presence => m_presenceActive ? m_presence : visible ? 1f : 0f;

    internal StageTransition presenceTransition => m_presenceActive ? m_presenceTransition : default;

    internal bool isChangingContent => m_changeActive;

    internal float changeProgress => m_changeProgress;

    internal StageTransition changeTransition => m_changeTransition;

    internal StageImage previousImage => m_previousImage;

    /// <summary>
    /// Computes the rectangle of the current image in the local space of the owning transform.
    /// </summary>
    /// <param name="minimum">
    /// Receives the bottom-left corner.
    /// </param>
    /// <param name="maximum">
    /// Receives the top-right corner.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when an image is assigned; otherwise <see langword="false"/>.
    /// </returns>
    public bool TryGetLocalBounds(
        out Vector2 minimum,
        out Vector2 maximum
    ) {
        StageImage image = ResolveImage();
        minimum = new Vector2(offset.x - image.pivot.x * image.size.x, offset.y - image.pivot.y * image.size.y);
        maximum = minimum + image.size;
        return image.size.x > 0f && image.size.y > 0f;
    }

    internal abstract StageImage ResolveImage();

    internal virtual void OnAdvance(float deltaTime) {}

    internal virtual float presentationBrightness => 1f;

    internal virtual Vector2 presentationOffset => Vector2.ZERO;

    internal virtual Vector2 presentationScale => Vector2.ONE;

    internal StageOperation ChangeContent(
        Action apply,
        StageTransition transition
    ) {
        ArgumentNullException.ThrowIfNull(apply);
        m_changeOperation?.Skip();
        StageImage before = ResolveImage();
        apply();
        if (transition.isInstant || !hasPresentation || !before.isDrawable)
        {
            m_changeActive = false;
            m_previousImage = default;
            return StageOperation.completed;
        }
        m_previousImage = before;
        m_changeTransition = transition;
        m_changeProgress = 0f;
        m_changeActive = true;
        return m_changeOperation = m_operations.Start(
            transition.duration,
            transition.easing,
            progress => m_changeProgress = progress,
            _ =>
            {
                m_changeActive = false;
                m_previousImage = default;
                m_changeProgress = 1f;
            }
        );
    }

    private StageOperation SetPresence(
        bool shown,
        StageTransition transition
    ) {
        float start = presence;
        m_presenceOperation?.Cancel();
        visible = shown;
        if (transition.isInstant)
        {
            m_presenceActive = false;
            return StageOperation.completed;
        }
        float target = shown ? 1f : 0f;
        m_presenceTransition = transition;
        m_presence = start;
        m_presenceActive = true;
        return m_presenceOperation = m_operations.Start(
            transition.duration,
            transition.easing,
            progress => m_presence = start + (target - start) * progress,
            _ => m_presenceActive = false
        );
    }
}
