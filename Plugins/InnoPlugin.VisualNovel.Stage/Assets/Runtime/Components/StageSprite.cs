using InnoEditor.Annotations;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Rendering;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Draws one texture on the stage: props, CG illustrations, overlays and any other free image.
/// </summary>
[StableTypeID("7e2b9c41-0a5d-4d3b-b6f7-2c1e8a9d5b03")]
[Icon(IconIDs.SPRITE)]
public sealed class StageSprite : StageVisual
{
    /// <summary>
    /// Gets or sets the texture to draw. Use <see cref="SetTexture"/> to change it with a transition.
    /// </summary>
    [SerializableProperty]
    [Header("Sprite", "The image drawn at this object's Transform.")]
    [HelpBox("Assign a Texture to draw this sprite.", nameof(texture), InspectorCondition.NotAssigned)]
    public TextureAsset? texture { get; set; }

    /// <summary>
    /// Gets or sets the normalized pivot inside the image; (0.5, 0.5) is the center and (0.5, 0) the bottom center.
    /// </summary>
    [SerializableProperty]
    [Tooltip("Normalized point of the image placed at the Transform position.")]
    public Vector2 pivot { get; set; } = new(0.5f, 0.5f);

    /// <summary>
    /// Gets or sets the image pixels per world unit. Zero uses the project setting.
    /// </summary>
    [SerializableProperty]
    [Tooltip("Image pixels per world unit. 0 uses the Stage project setting.")]
    public float pixelsPerUnit
    {
        get;
        set => field = float.IsFinite(value) && value > 0f ? value : 0f;
    }

    /// <summary>
    /// Replaces the texture with a transition between the previous and the next image.
    /// </summary>
    /// <param name="next">
    /// The texture to show; <see langword="null"/> clears the sprite.
    /// </param>
    /// <param name="transition">
    /// The transition to play.
    /// </param>
    /// <returns>
    /// The running operation, already completed when the transition is instant.
    /// </returns>
    public StageOperation SetTexture(
        TextureAsset? next,
        StageTransition transition = default
    ) => ChangeContent(() => texture = next, transition);

    internal override StageImage ResolveImage()
    {
        if (texture is not { isMissing: false } image)
        {
            return StageImage.empty;
        }
        float scale = pixelsPerUnit > 0f ? pixelsPerUnit : StageProjectSettings.current.pixelsPerUnit;
        return new StageImage(image, null, new Vector2(image.width / scale, image.height / scale), pivot);
    }
}
