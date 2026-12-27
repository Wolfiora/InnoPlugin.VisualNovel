using System;
using InnoEditor.Annotations;
using InnoEngine.Core;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Scene;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Selects how the reference frame maps onto an output whose aspect ratio differs from it.
/// </summary>
public enum StageCameraFit
{
    /// <summary>
    /// The whole reference frame stays visible; extra stage is revealed on the longer axis.
    /// </summary>
    Contain,

    /// <summary>
    /// The output is filled by the reference frame; the frame is cropped on the longer axis.
    /// </summary>
    Cover,

    /// <summary>
    /// The reference height always fills the output height.
    /// </summary>
    FitHeight,

    /// <summary>
    /// The reference width always fills the output width.
    /// </summary>
    FitWidth
}

/// <summary>
/// Frames the stage with an orthographic view of the project's reference resolution and animates pan, zoom,
/// roll, focus and shake.
/// </summary>
/// <remarks>
/// The camera position is its Transform position. The enabled camera with the highest priority renders the
/// Game View and exported players.
/// </remarks>
[StableTypeID("d2e8f4a6-1c3b-4a59-b7d0-8f6e2c4a1b07")]
[Icon(IconIDs.CAMERA)]
public sealed class StageCamera : GameBehavior
{
    private readonly StageOperationQueue m_operations = new();
    private float m_zoom = 1f;
    private Vector2 m_shakeOffset;
    private float m_shakeAmplitude;
    private float m_shakeFrequency;
    private float m_shakeRemaining;
    private float m_shakeDuration;
    private float m_shakeTime;
    private StageOperation? m_shakeOperation;

    /// <summary>
    /// Gets or sets the selection priority; the enabled camera with the highest priority renders the output.
    /// </summary>
    [SerializableProperty]
    [Header("Output", "The enabled Stage Camera with the highest priority renders Game View and players.")]
    public int priority { get; set; }

    /// <summary>
    /// Gets or sets the color that clears the output before the stage is drawn.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Background Color (RGBA)")]
    public Vector4 clearRgba { get; set; } = new(0f, 0f, 0f, 1f);

    /// <summary>
    /// Gets or sets the color that clears the output before the stage is drawn.
    /// </summary>
    public Color clearColor
    {
        get => new(clearRgba.x, clearRgba.y, clearRgba.z, clearRgba.w);
        set => clearRgba = new Vector4(value.r, value.g, value.b, value.a);
    }

    /// <summary>
    /// Gets or sets how the reference frame maps onto outputs with a different aspect ratio.
    /// </summary>
    [SerializableProperty]
    [Header("Framing", "The camera frames the project's reference resolution, scaled by Zoom.")]
    [Tooltip("0 Contain, 1 Cover, 2 Fit Height, 3 Fit Width. Contain keeps the whole reference frame visible. Cover fills the output and crops the frame.")]
    [InspectorName("Fit")]
    [Range(0, 3)]
    public int fitIndex { get; set; }

    /// <summary>
    /// Gets or sets the typed value of <see cref="fitIndex"/>.
    /// </summary>
    public StageCameraFit fit
    {
        get => (StageCameraFit)Math.Clamp(fitIndex, 0, 3);
        set => fitIndex = (int)value;
    }

    /// <summary>
    /// Gets or sets the magnification; one shows the reference frame and two shows half of it.
    /// </summary>
    [SerializableProperty]
    [Range(0.1f, 8f)]
    [Tooltip("1 shows the reference frame. Larger values magnify the stage.")]
    public float zoom
    {
        get => m_zoom;
        set => m_zoom = float.IsFinite(value) ? Math.Clamp(value, 0.01f, 100f) : 1f;
    }

    /// <summary>
    /// Gets the current shake displacement in world units.
    /// </summary>
    public Vector2 shakeOffset => m_shakeOffset;

    /// <summary>
    /// Gets a value indicating whether a camera move or shake is still running.
    /// </summary>
    public bool isTransitioning => !m_operations.isIdle;

    /// <summary>
    /// Pans the camera to a stage position.
    /// </summary>
    /// <param name="position">
    /// The target camera center in local units.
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
    public StageOperation PanTo(
        Vector2 position,
        float duration,
        StageEasing easing = StageEasing.EaseInOut
    ) {
        Vector3 start = transform.localPosition;
        var target = new Vector3(position.x, position.y, start.z);
        return m_operations.Start(
            duration,
            easing,
            progress => transform.localPosition = Vector3.Lerp(start, target, progress)
        );
    }

    /// <summary>
    /// Changes the magnification.
    /// </summary>
    /// <param name="value">
    /// The target zoom.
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
    public StageOperation ZoomTo(
        float value,
        float duration,
        StageEasing easing = StageEasing.EaseInOut
    ) {
        float start = zoom;
        return m_operations.Start(duration, easing, progress => zoom = start + (value - start) * progress);
    }

    /// <summary>
    /// Rolls the camera around its view axis.
    /// </summary>
    /// <param name="degrees">
    /// The target roll in degrees.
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
    public StageOperation RollTo(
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
    /// Pans and zooms so a world position is centered.
    /// </summary>
    /// <param name="worldPosition">
    /// The world position to center.
    /// </param>
    /// <param name="targetZoom">
    /// The zoom to reach.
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
    public StageOperation Focus(
        Vector3 worldPosition,
        float targetZoom,
        float duration,
        StageEasing easing = StageEasing.EaseInOut
    ) {
        Vector3 start = transform.worldPosition;
        var target = new Vector3(worldPosition.x, worldPosition.y, start.z);
        float startZoom = zoom;
        return m_operations.Start(
            duration,
            easing,
            progress =>
            {
                transform.SetWorldTransform(Vector3.Lerp(start, target, progress), transform.worldRotation, transform.worldScale);
                zoom = startZoom + (targetZoom - startZoom) * progress;
            }
        );
    }

    /// <summary>
    /// Pans and zooms so a stage visual is centered on its visible middle.
    /// </summary>
    /// <param name="target">
    /// The visual to center.
    /// </param>
    /// <param name="targetZoom">
    /// The zoom to reach.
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
    public StageOperation Focus(
        StageVisual target,
        float targetZoom,
        float duration,
        StageEasing easing = StageEasing.EaseInOut
    ) {
        ArgumentNullException.ThrowIfNull(target);
        StageImage image = target.ResolveImage();
        var localCenter = new Vector3((0.5f - image.pivot.x) * image.size.x, (0.5f - image.pivot.y) * image.size.y, 0f);
        return Focus(target.transform.TransformPoint(localCenter), targetZoom, duration, easing);
    }

    /// <summary>
    /// Shakes the camera with a decaying random displacement.
    /// </summary>
    /// <param name="amplitude">
    /// The maximum displacement in world units.
    /// </param>
    /// <param name="duration">
    /// The duration in seconds.
    /// </param>
    /// <param name="frequency">
    /// The number of direction changes per second.
    /// </param>
    /// <returns>
    /// The running operation.
    /// </returns>
    public StageOperation Shake(
        float amplitude,
        float duration,
        float frequency = 28f
    ) {
        m_shakeOperation?.Skip();
        m_shakeAmplitude = MathF.Max(0f, amplitude);
        m_shakeFrequency = MathF.Max(1f, frequency);
        m_shakeDuration = MathF.Max(0f, duration);
        m_shakeRemaining = m_shakeDuration;
        m_shakeTime = 0f;
        return m_shakeOperation = m_operations.Start(
            duration,
            StageEasing.Linear,
            progress =>
            {
                m_shakeRemaining = m_shakeDuration * (1f - progress);
                m_shakeTime = m_shakeDuration * progress;
                float decay = 1f - progress;
                float phase = m_shakeTime * m_shakeFrequency;
                m_shakeOffset = new Vector2(
                    MathF.Sin(phase * 6.2831855f) * MathF.Cos(phase * 2.39f),
                    MathF.Sin(phase * 5.1f + 1.3f) * MathF.Cos(phase * 3.17f)
                ) * (m_shakeAmplitude * decay);
            },
            _ => m_shakeOffset = Vector2.ZERO
        );
    }

    /// <summary>
    /// Returns the camera to the stage center with no zoom or roll.
    /// </summary>
    /// <param name="duration">
    /// The duration in seconds.
    /// </param>
    /// <param name="easing">
    /// The timing curve.
    /// </param>
    /// <returns>
    /// The operation that completes when the pan finishes.
    /// </returns>
    public StageOperation ResetView(
        float duration = 0f,
        StageEasing easing = StageEasing.EaseInOut
    ) {
        m_shakeOperation?.Skip();
        _ = ZoomTo(1f, duration, easing);
        _ = RollTo(0f, duration, easing);
        return PanTo(Vector2.ZERO, duration, easing);
    }

    /// <summary>
    /// Completes every running camera operation immediately.
    /// </summary>
    public void SkipTransitions() => m_operations.SkipAll();

    /// <summary>
    /// Advances running operations by an explicit time step. The scene update calls this automatically.
    /// </summary>
    /// <param name="deltaTime">
    /// The elapsed time in seconds.
    /// </param>
    public void Advance(float deltaTime) => m_operations.Advance(deltaTime);

    /// <summary>
    /// Computes the half extents of the visible stage area for an output size.
    /// </summary>
    /// <param name="pixelWidth">
    /// The output width in pixels.
    /// </param>
    /// <param name="pixelHeight">
    /// The output height in pixels.
    /// </param>
    /// <returns>
    /// The half width and half height of the view in world units.
    /// </returns>
    public Vector2 GetViewHalfExtents(
        int pixelWidth,
        int pixelHeight
    ) {
        Vector2 frame = StageProjectSettings.current.referenceSize * 0.5f;
        float aspect = MathF.Max(1, pixelWidth) / (float)MathF.Max(1, pixelHeight);
        float heightFromWidth = frame.x / aspect;
        float halfHeight = fit switch
        {
            StageCameraFit.FitHeight => frame.y,
            StageCameraFit.FitWidth => heightFromWidth,
            StageCameraFit.Cover => MathF.Min(frame.y, heightFromWidth),
            _ => MathF.Max(frame.y, heightFromWidth)
        };
        halfHeight /= zoom;
        return new Vector2(halfHeight * aspect, halfHeight);
    }

    /// <summary>
    /// Advances running operations by the frame time.
    /// </summary>
    protected override void Update() => Advance(Time.deltaTime);

    /// <summary>
    /// Completes running operations when the camera is disabled.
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
}
