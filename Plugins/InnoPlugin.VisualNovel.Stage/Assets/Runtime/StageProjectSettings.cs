using System;
using InnoEditor.Annotations;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Serialization;
using InnoEngine.Settings;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Stores the project-wide stage layout: reference resolution, world scale, anchors and default transitions.
/// </summary>
[StableTypeID("5b0a9e0e-3d0e-4a39-9b65-6d4a6a3c7f11")]
[ProjectSettingDefinition(StageIDs.PROJECT_SETTINGS)]
public sealed class StageProjectSettings : ISerializable
{
    private Vector2 m_referenceResolution = new(1920f, 1080f);
    private float m_pixelsPerUnit = 100f;

    /// <summary>
    /// Gets the identity used to read these settings through <see cref="Settings"/>.
    /// </summary>
    public static ProjectSettingID id => new(StageIDs.PROJECT_SETTINGS);

    /// <summary>
    /// Gets or sets the design resolution in pixels that stage cameras frame and backgrounds fit.
    /// </summary>
    [SerializableProperty]
    [Header("Reference Frame", "The design resolution every Stage Camera frames. Scene View draws it as the safe frame.")]
    [Tooltip("Design resolution in pixels. Backgrounds fit this frame and anchors are measured inside it.")]
    public Vector2 referenceResolution
    {
        get => m_referenceResolution;
        set => m_referenceResolution = new Vector2(Sanitize(value.x, 1920f), Sanitize(value.y, 1080f));
    }

    /// <summary>
    /// Gets or sets how many image pixels cover one world unit.
    /// </summary>
    [SerializableProperty]
    [Tooltip("Image pixels per world unit. Individual sprites and characters may override it.")]
    public float pixelsPerUnit
    {
        get => m_pixelsPerUnit;
        set => m_pixelsPerUnit = Sanitize(value, 100f);
    }

    /// <summary>
    /// Gets or sets the horizontal position of the Left anchor as a fraction of the reference width.
    /// </summary>
    [SerializableProperty]
    [Header("Character Anchors", "Normalized positions inside the reference frame; zero is the left or bottom edge.")]
    [Range(0f, 1f)]
    public float leftAnchor { get; set; } = 0.22f;

    /// <summary>
    /// Gets or sets the horizontal position of the Center anchor as a fraction of the reference width.
    /// </summary>
    [SerializableProperty]
    [Range(0f, 1f)]
    public float centerAnchor { get; set; } = 0.5f;

    /// <summary>
    /// Gets or sets the horizontal position of the Right anchor as a fraction of the reference width.
    /// </summary>
    [SerializableProperty]
    [Range(0f, 1f)]
    public float rightAnchor { get; set; } = 0.78f;

    /// <summary>
    /// Gets or sets the vertical position of character feet as a fraction of the reference height.
    /// </summary>
    [SerializableProperty]
    [Range(0f, 1f)]
    [Tooltip("Height of the character baseline inside the reference frame; zero is the bottom edge.")]
    public float baseline { get; set; }

    /// <summary>
    /// Gets or sets the brightness multiplier applied to characters that are not speaking.
    /// </summary>
    [SerializableProperty]
    [Header("Speaker Dimming", "Characters marked as dimmed are multiplied by this brightness.")]
    [Range(0f, 1f)]
    public float dimBrightness { get; set; } = 0.55f;

    /// <summary>
    /// Gets or sets the duration in seconds of the dimming blend.
    /// </summary>
    [SerializableProperty]
    public float dimDuration { get; set; } = 0.2f;

    /// <summary>
    /// Gets or sets the transition used when a background changes without an explicit transition.
    /// </summary>
    [SerializableProperty]
    [Header("Default Transitions", "Used by the Stage System when a call does not pass its own transition.")]
    public StageTransition backgroundTransition { get; set; } = StageTransition.CrossFade(0.6f);

    /// <summary>
    /// Gets or sets the transition used when a character or sprite is shown or hidden without an explicit transition.
    /// </summary>
    [SerializableProperty]
    public StageTransition showTransition { get; set; } = StageTransition.Fade(0.35f);

    /// <summary>
    /// Gets or sets the transition used when a character changes expression without an explicit transition.
    /// </summary>
    [SerializableProperty]
    public StageTransition expressionTransition { get; set; } = StageTransition.CrossFade(0.2f);

    /// <summary>
    /// Gets the size of the reference frame in world units.
    /// </summary>
    public Vector2 referenceSize => m_referenceResolution / m_pixelsPerUnit;

    /// <summary>
    /// Gets the current project's stage settings.
    /// </summary>
    public static StageProjectSettings current => Settings.Get<StageProjectSettings>(id);

    /// <summary>
    /// Converts a named anchor to a position in stage space, whose origin is the center of the reference frame.
    /// </summary>
    /// <param name="anchor">
    /// The anchor to resolve; <see cref="StageAnchor.Custom"/> resolves to the frame center on the baseline.
    /// </param>
    /// <returns>
    /// The anchor position in world units relative to the reference frame center.
    /// </returns>
    public Vector2 GetAnchorPosition(StageAnchor anchor)
    {
        float horizontal = anchor switch
        {
            StageAnchor.Left => leftAnchor,
            StageAnchor.Right => rightAnchor,
            _ => centerAnchor
        };
        Vector2 frame = referenceSize;
        return new Vector2((horizontal - 0.5f) * frame.x, (baseline - 0.5f) * frame.y);
    }

    private static float Sanitize(
        float value,
        float fallback
    ) => float.IsFinite(value) && value > 0f ? value : fallback;
}

/// <summary>
/// Names the standard horizontal character positions inside the reference frame.
/// </summary>
public enum StageAnchor
{
    /// <summary>
    /// The object keeps the position stored in its Transform.
    /// </summary>
    Custom,

    /// <summary>
    /// The project's Left anchor.
    /// </summary>
    Left,

    /// <summary>
    /// The project's Center anchor.
    /// </summary>
    Center,

    /// <summary>
    /// The project's Right anchor.
    /// </summary>
    Right
}
