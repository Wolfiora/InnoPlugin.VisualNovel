using System;
using InnoEditor.Annotations;
using InnoEngine.Rendering;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Selects how a stage visual blends between two states.
/// </summary>
public enum StageTransitionKind
{
    /// <summary>
    /// The change applies immediately.
    /// </summary>
    None,

    /// <summary>
    /// Opacity fades between hidden and shown; a content change fades out, then in.
    /// </summary>
    Fade,

    /// <summary>
    /// The previous and next content blend into each other.
    /// </summary>
    CrossFade,

    /// <summary>
    /// Coverage follows the luminance of a mask texture.
    /// </summary>
    Dissolve,

    /// <summary>
    /// The visual moves in from, or out toward, one side while fading.
    /// </summary>
    Slide,

    /// <summary>
    /// A soft linear edge sweeps across the visual.
    /// </summary>
    Wipe
}

/// <summary>
/// Names the side a slide or wipe transition travels toward.
/// </summary>
public enum StageDirection
{
    /// <summary>
    /// Travels toward the left edge.
    /// </summary>
    Left,

    /// <summary>
    /// Travels toward the right edge.
    /// </summary>
    Right,

    /// <summary>
    /// Travels toward the top edge.
    /// </summary>
    Up,

    /// <summary>
    /// Travels toward the bottom edge.
    /// </summary>
    Down
}

/// <summary>
/// Describes one transition: its kind, duration, easing and kind-specific parameters.
/// </summary>
public struct StageTransition
{
    private const float DEFAULT_SOFTNESS = 0.1f;

    /// <summary>
    /// Gets or sets how the two states blend.
    /// </summary>
    [SerializableProperty]
    public StageTransitionKind kind { get; set; }

    /// <summary>
    /// Gets or sets the duration in seconds. Zero or less applies the change immediately.
    /// </summary>
    [SerializableProperty]
    public float duration { get; set; }

    /// <summary>
    /// Gets or sets the timing curve.
    /// </summary>
    [SerializableProperty]
    public StageEasing easing { get; set; }

    /// <summary>
    /// Gets or sets the travel direction of a slide or wipe.
    /// </summary>
    [SerializableProperty]
    public StageDirection direction { get; set; }

    /// <summary>
    /// Gets or sets the grayscale mask that orders a dissolve; dark texels appear first.
    /// </summary>
    [SerializableProperty]
    public TextureAsset? mask { get; set; }

    /// <summary>
    /// Gets or sets the edge softness of a dissolve or wipe, from zero (hard) to one.
    /// </summary>
    [SerializableProperty]
    [Range(0f, 1f)]
    public float softness { get; set; }

    /// <summary>
    /// Gets or sets the slide travel distance in world units. Zero uses half of the visual's width or height.
    /// </summary>
    [SerializableProperty]
    public float distance { get; set; }

    /// <summary>
    /// Gets a transition that applies changes immediately.
    /// </summary>
    public static StageTransition none => default;

    /// <summary>
    /// Gets a value indicating whether this transition changes state without animating.
    /// </summary>
    public readonly bool isInstant => kind == StageTransitionKind.None || !(duration > 0f);

    /// <summary>
    /// Creates a fade transition.
    /// </summary>
    /// <param name="duration">
    /// The duration in seconds.
    /// </param>
    /// <param name="easing">
    /// The timing curve.
    /// </param>
    /// <returns>
    /// The configured transition.
    /// </returns>
    public static StageTransition Fade(
        float duration,
        StageEasing easing = StageEasing.EaseInOut
    ) => new() { kind = StageTransitionKind.Fade, duration = duration, easing = easing };

    /// <summary>
    /// Creates a cross-fade transition.
    /// </summary>
    /// <param name="duration">
    /// The duration in seconds.
    /// </param>
    /// <param name="easing">
    /// The timing curve.
    /// </param>
    /// <returns>
    /// The configured transition.
    /// </returns>
    public static StageTransition CrossFade(
        float duration,
        StageEasing easing = StageEasing.EaseInOut
    ) => new() { kind = StageTransitionKind.CrossFade, duration = duration, easing = easing };

    /// <summary>
    /// Creates a mask-driven dissolve transition.
    /// </summary>
    /// <param name="mask">
    /// The grayscale mask; <see langword="null"/> dissolves uniformly like a fade.
    /// </param>
    /// <param name="duration">
    /// The duration in seconds.
    /// </param>
    /// <param name="softness">
    /// The edge softness from zero to one.
    /// </param>
    /// <param name="easing">
    /// The timing curve.
    /// </param>
    /// <returns>
    /// The configured transition.
    /// </returns>
    public static StageTransition Dissolve(
        TextureAsset? mask,
        float duration,
        float softness = DEFAULT_SOFTNESS,
        StageEasing easing = StageEasing.Linear
    ) => new()
    {
        kind = StageTransitionKind.Dissolve,
        duration = duration,
        easing = easing,
        mask = mask,
        softness = softness
    };

    /// <summary>
    /// Creates a slide transition.
    /// </summary>
    /// <param name="direction">
    /// The side the visual travels toward when entering.
    /// </param>
    /// <param name="duration">
    /// The duration in seconds.
    /// </param>
    /// <param name="distance">
    /// The travel distance in world units; zero derives it from the visual size.
    /// </param>
    /// <param name="easing">
    /// The timing curve.
    /// </param>
    /// <returns>
    /// The configured transition.
    /// </returns>
    public static StageTransition Slide(
        StageDirection direction,
        float duration,
        float distance = 0f,
        StageEasing easing = StageEasing.CubicOut
    ) => new()
    {
        kind = StageTransitionKind.Slide,
        duration = duration,
        easing = easing,
        direction = direction,
        distance = distance
    };

    /// <summary>
    /// Creates a linear wipe transition.
    /// </summary>
    /// <param name="direction">
    /// The side the wipe edge travels toward.
    /// </param>
    /// <param name="duration">
    /// The duration in seconds.
    /// </param>
    /// <param name="softness">
    /// The edge softness from zero to one.
    /// </param>
    /// <param name="easing">
    /// The timing curve.
    /// </param>
    /// <returns>
    /// The configured transition.
    /// </returns>
    public static StageTransition Wipe(
        StageDirection direction,
        float duration,
        float softness = DEFAULT_SOFTNESS,
        StageEasing easing = StageEasing.Linear
    ) => new()
    {
        kind = StageTransitionKind.Wipe,
        duration = duration,
        easing = easing,
        direction = direction,
        softness = softness
    };

    internal readonly float clampedSoftness => float.IsFinite(softness) ? Math.Clamp(softness, 0f, 1f) : DEFAULT_SOFTNESS;
}
