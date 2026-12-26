using System;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Rendering;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Identifies the component type a captured visual state belongs to.
/// </summary>
public enum StageVisualKind
{
    /// <summary>
    /// A <see cref="StageSprite"/>.
    /// </summary>
    Sprite,

    /// <summary>
    /// A <see cref="StageBackground"/>.
    /// </summary>
    Background,

    /// <summary>
    /// A <see cref="StageCharacter"/>.
    /// </summary>
    Character
}

/// <summary>
/// Stores the target state of one stage visual.
/// </summary>
public struct StageVisualState
{
    /// <summary>
    /// Gets or sets the persistent identity of the owning GameObject for visuals authored in the scene.
    /// </summary>
    [SerializableProperty]
    public Guid objectID { get; set; }

    /// <summary>
    /// Gets or sets the actor identity for visuals spawned by a <see cref="StageSystem"/>; empty for authored
    /// visuals.
    /// </summary>
    [SerializableProperty]
    public string actorID { get; set; }

    /// <summary>
    /// Gets or sets the component type.
    /// </summary>
    [SerializableProperty]
    public StageVisualKind kind { get; set; }

    /// <summary>
    /// Gets or sets the local position.
    /// </summary>
    [SerializableProperty]
    public Vector3 position { get; set; }

    /// <summary>
    /// Gets or sets the local rotation in degrees.
    /// </summary>
    [SerializableProperty]
    public Vector3 rotation { get; set; }

    /// <summary>
    /// Gets or sets the local scale.
    /// </summary>
    [SerializableProperty]
    public Vector3 scale { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the visual is shown.
    /// </summary>
    [SerializableProperty]
    public bool visible { get; set; }

    /// <summary>
    /// Gets or sets the tint.
    /// </summary>
    [SerializableProperty]
    public Color tint { get; set; }

    /// <summary>
    /// Gets or sets the opacity.
    /// </summary>
    [SerializableProperty]
    public float opacity { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the image is mirrored horizontally.
    /// </summary>
    [SerializableProperty]
    public bool flipX { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the image is mirrored vertically.
    /// </summary>
    [SerializableProperty]
    public bool flipY { get; set; }

    /// <summary>
    /// Gets or sets the order inside the layer.
    /// </summary>
    [SerializableProperty]
    public int sortingOrder { get; set; }

    /// <summary>
    /// Gets or sets the texture of a sprite or background.
    /// </summary>
    [SerializableProperty]
    public TextureAsset? texture { get; set; }

    /// <summary>
    /// Gets or sets the fit mode of a background.
    /// </summary>
    [SerializableProperty]
    public StageFitMode fitMode { get; set; }

    /// <summary>
    /// Gets or sets the pivot of a sprite.
    /// </summary>
    [SerializableProperty]
    public Vector2 pivot { get; set; }

    /// <summary>
    /// Gets or sets the character definition of a character.
    /// </summary>
    [SerializableProperty]
    public StageCharacterAsset? character { get; set; }

    /// <summary>
    /// Gets or sets the expression name of a character.
    /// </summary>
    [SerializableProperty]
    public string expression { get; set; }

    /// <summary>
    /// Gets or sets the anchor of a character.
    /// </summary>
    [SerializableProperty]
    public StageAnchor anchor { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a character is dimmed.
    /// </summary>
    [SerializableProperty]
    public bool dimmed { get; set; }
}

/// <summary>
/// Stores the complete target state of a stage: the camera and every visual. Save systems serialize it and
/// <see cref="StageSystem.Restore"/> applies it.
/// </summary>
/// <remarks>
/// A snapshot never contains transition progress. Capturing during a transition stores the state the transition is
/// heading toward, so a loaded game shows the settled stage.
/// </remarks>
[StableTypeID("e7b3c9d1-5a2f-4e86-b4c0-7d1a9e3f5b09")]
public sealed class StageSnapshot : ISerializable
{
    private StageVisualState[] m_visuals = [];

    /// <summary>
    /// Gets or sets a value indicating whether the snapshot contains camera state.
    /// </summary>
    [SerializableProperty]
    public bool hasCamera { get; set; }

    /// <summary>
    /// Gets or sets the camera local position.
    /// </summary>
    [SerializableProperty]
    public Vector3 cameraPosition { get; set; }

    /// <summary>
    /// Gets or sets the camera roll in degrees.
    /// </summary>
    [SerializableProperty]
    public float cameraRoll { get; set; }

    /// <summary>
    /// Gets or sets the camera zoom.
    /// </summary>
    [SerializableProperty]
    public float cameraZoom { get; set; } = 1f;

    /// <summary>
    /// Gets or sets the captured visuals.
    /// </summary>
    [SerializableProperty]
    public StageVisualState[] visuals
    {
        get => m_visuals;
        set => m_visuals = value is null ? [] : [.. value];
    }
}
