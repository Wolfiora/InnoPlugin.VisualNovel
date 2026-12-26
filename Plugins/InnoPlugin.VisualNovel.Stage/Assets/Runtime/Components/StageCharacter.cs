using System;
using InnoEditor.Annotations;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Rendering;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Shows a character portrait: one named expression of a <see cref="StageCharacterAsset"/> at a stage anchor,
/// with speaker dimming and an optional breathing motion.
/// </summary>
[StableTypeID("9a5c2e7d-4b18-4f6a-8c3d-1e7b5a0f9c06")]
[Icon(IconIDs.SPRITE)]
public sealed class StageCharacter : StageVisual
{
    private StageAnchor m_anchor = StageAnchor.Custom;
    private float m_dimAmount;
    private float m_breathPhase;
    private StageOperation? m_dimOperation;
    private bool m_dimmed;

    /// <summary>
    /// Gets or sets the character definition.
    /// </summary>
    [SerializableProperty]
    [Header("Character", "The character definition and the expression currently shown.")]
    [HelpBox("Assign a Character asset to draw this portrait.", nameof(character), InspectorCondition.NotAssigned)]
    public StageCharacterAsset? character { get; set; }

    /// <summary>
    /// Gets or sets the name of the expression shown. Use <see cref="SetExpression"/> to change it with a
    /// transition.
    /// </summary>
    [SerializableProperty]
    [Tooltip("Name of an expression declared by the Character asset. Empty uses the default expression.")]
    public string expression { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the standard position of the character. Setting a named anchor on an active character moves
    /// the object to it; choose <see cref="StageAnchor.Custom"/> to keep a hand-placed position.
    /// </summary>
    [SerializableProperty]
    [Header("Placement", "Named anchors come from the Stage project settings; Custom keeps the Transform position.")]
    [InspectorName("Anchor")]
    [Range(0, 3)]
    [Tooltip("0 Custom, 1 Left, 2 Center, 3 Right. Named anchors snap the object to the project's anchors.")]
    public int anchorIndex
    {
        get => (int)anchor;
        set => anchor = (StageAnchor)Math.Clamp(value, 0, 3);
    }

    /// <summary>
    /// Gets or sets the typed value of <see cref="anchorIndex"/>.
    /// </summary>
    public StageAnchor anchor
    {
        get => m_anchor;
        set
        {
            m_anchor = value;
            if (value != StageAnchor.Custom && isActiveAndEnabled)
            {
                transform.localPosition = GetAnchorPosition(value);
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the character is darkened because another character is speaking.
    /// Use <see cref="SetDimmed"/> to blend the change.
    /// </summary>
    [SerializableProperty]
    [Header("Speaker", "Dim characters that are not speaking so the speaker stands out.")]
    public bool dimmed
    {
        get => m_dimmed;
        set
        {
            m_dimOperation?.Cancel();
            m_dimmed = value;
            m_dimAmount = value ? 1f : 0f;
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the portrait breathes with a slow vertical stretch during Play.
    /// </summary>
    [SerializableProperty]
    [Header("Breathing", "A subtle idle motion applied around the pivot while the game runs.")]
    public bool breathing { get; set; }

    /// <summary>
    /// Gets or sets the breathing stretch as a fraction of the portrait height.
    /// </summary>
    [SerializableProperty]
    [ShowIf(nameof(breathing))]
    [Range(0f, 0.05f)]
    public float breathingAmount { get; set; } = 0.008f;

    /// <summary>
    /// Gets or sets the duration in seconds of one breath.
    /// </summary>
    [SerializableProperty]
    [ShowIf(nameof(breathing))]
    public float breathingPeriod
    {
        get;
        set => field = float.IsFinite(value) && value > 0.1f ? value : 0.1f;
    } = 3.6f;

    /// <summary>
    /// Changes the expression with a transition between the previous and the next portrait.
    /// </summary>
    /// <param name="expressionName">
    /// The expression name declared by the character asset; empty selects the default expression.
    /// </param>
    /// <param name="transition">
    /// The transition to play.
    /// </param>
    /// <returns>
    /// The running operation, already completed when the transition is instant.
    /// </returns>
    public StageOperation SetExpression(
        string? expressionName,
        StageTransition transition = default
    ) => ChangeContent(() => expression = expressionName ?? string.Empty, transition);

    /// <summary>
    /// Replaces the character definition and expression with a transition.
    /// </summary>
    /// <param name="next">
    /// The character to show.
    /// </param>
    /// <param name="expressionName">
    /// The expression name; empty selects the default expression.
    /// </param>
    /// <param name="transition">
    /// The transition to play.
    /// </param>
    /// <returns>
    /// The running operation, already completed when the transition is instant.
    /// </returns>
    public StageOperation SetCharacter(
        StageCharacterAsset? next,
        string? expressionName = null,
        StageTransition transition = default
    ) => ChangeContent(
        () =>
        {
            character = next;
            expression = expressionName ?? string.Empty;
        },
        transition
    );

    /// <summary>
    /// Darkens or restores the character over a duration.
    /// </summary>
    /// <param name="value">
    /// <see langword="true"/> to darken the character; <see langword="false"/> to restore it.
    /// </param>
    /// <param name="duration">
    /// The blend duration in seconds; a negative value uses the project setting.
    /// </param>
    /// <returns>
    /// The running operation.
    /// </returns>
    public StageOperation SetDimmed(
        bool value,
        float duration = -1f
    ) {
        m_dimOperation?.Cancel();
        m_dimmed = value;
        float start = m_dimAmount;
        float target = value ? 1f : 0f;
        float seconds = duration < 0f ? StageProjectSettings.current.dimDuration : duration;
        return m_dimOperation = operations.Start(
            seconds,
            StageEasing.EaseInOut,
            progress => m_dimAmount = start + (target - start) * progress
        );
    }

    /// <summary>
    /// Moves the character to a named anchor over a duration.
    /// </summary>
    /// <param name="target">
    /// The anchor to move to.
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
    public StageOperation MoveToAnchor(
        StageAnchor target,
        float duration,
        StageEasing easing = StageEasing.EaseInOut
    ) {
        m_anchor = target;
        return target == StageAnchor.Custom
               ? StageOperation.completed
               : MoveTo(GetAnchorPosition(target), duration, easing);
    }

    /// <summary>
    /// Resolves the local position of a named anchor for this character.
    /// </summary>
    /// <param name="target">
    /// The anchor to resolve.
    /// </param>
    /// <returns>
    /// The local position, keeping the current depth.
    /// </returns>
    public Vector3 GetAnchorPosition(StageAnchor target)
    {
        Vector2 position = StageProjectSettings.current.GetAnchorPosition(target);
        Vector2 offset = character?.anchorOffset ?? Vector2.ZERO;
        return new Vector3(position.x + offset.x, position.y + offset.y, transform.localPosition.z);
    }

    internal void RestoreAnchor(StageAnchor value) => m_anchor = value;

    internal override float presentationBrightness
        => 1f - m_dimAmount * (1f - StageProjectSettings.current.dimBrightness);

    internal override Vector2 presentationScale
        => breathing
           ? new Vector2(1f, 1f + breathingAmount * 0.5f * (1f - MathF.Cos(m_breathPhase * MathF.PI * 2f)))
           : Vector2.ONE;

    internal override void OnAdvance(float deltaTime)
    {
        if (breathing)
        {
            m_breathPhase = (m_breathPhase + deltaTime / breathingPeriod) % 1f;
        }
    }

    internal override StageImage ResolveImage()
    {
        if (character is not { isMissing: false } definition
            || definition.ResolveTexture(expression) is not { isMissing: false } image
        ) {
            return StageImage.empty;
        }
        float scale = definition.pixelsPerUnit > 0f
                      ? definition.pixelsPerUnit
                      : StageProjectSettings.current.pixelsPerUnit;
        return new StageImage(image, null, new Vector2(image.width / scale, image.height / scale), definition.pivot);
    }
}
