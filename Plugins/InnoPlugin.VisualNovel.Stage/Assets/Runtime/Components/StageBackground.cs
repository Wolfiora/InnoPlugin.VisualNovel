using System;
using InnoEditor.Annotations;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Rendering;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Selects how a background image is sized against the reference frame.
/// </summary>
public enum StageFitMode
{
    /// <summary>
    /// Scales uniformly until the frame is completely covered; the image may be cropped by the frame.
    /// </summary>
    Cover,

    /// <summary>
    /// Scales uniformly until the whole image is inside the frame; bars may remain.
    /// </summary>
    Contain,

    /// <summary>
    /// Scales each axis independently to match the frame exactly.
    /// </summary>
    Stretch,

    /// <summary>
    /// Keeps the image at its pixel size converted by the project's pixels per unit.
    /// </summary>
    Original
}

/// <summary>
/// Draws a background image fitted to the project's reference frame and changes it with transitions.
/// </summary>
[StableTypeID("b4f1d6a8-52c3-4e7f-9a0b-6d8e3c1f2a04")]
[Icon(IconIDs.IMAGE)]
public sealed class StageBackground : StageVisual
{
    /// <summary>
    /// Gets or sets the background texture. Use <see cref="SetTexture"/> to change it with a transition.
    /// </summary>
    [SerializableProperty]
    [Header("Background", "The image is centered on this object's Transform and fitted to the reference frame.")]
    [HelpBox("Assign a Texture to draw this background.", nameof(texture), InspectorCondition.NotAssigned)]
    public TextureAsset? texture { get; set; }

    /// <summary>
    /// Gets or sets how the image is sized against the reference frame.
    /// </summary>
    [SerializableProperty]
    [Tooltip("0 Cover, 1 Contain, 2 Stretch, 3 Original. Cover fills the frame, Contain shows the whole image, Stretch ignores aspect, Original keeps pixel size.")]
    [InspectorName("Fit Mode")]
    [Range(0, 3)]
    public int fitModeIndex { get; set; }

    /// <summary>
    /// Gets or sets the typed value of <see cref="fitModeIndex"/>.
    /// </summary>
    public StageFitMode fitMode
    {
        get => (StageFitMode)Math.Clamp(fitModeIndex, 0, 3);
        set => fitModeIndex = (int)value;
    }

    /// <summary>
    /// Replaces the background with a transition between the previous and the next image.
    /// </summary>
    /// <param name="next">
    /// The texture to show; <see langword="null"/> clears the background.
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
        StageProjectSettings settings = StageProjectSettings.current;
        return new StageImage(image, null, Fit(image.width, image.height, settings, fitMode), new Vector2(0.5f, 0.5f));
    }

    internal static Vector2 Fit(
        float pixelWidth,
        float pixelHeight,
        StageProjectSettings settings,
        StageFitMode mode
    ) {
        Vector2 frame = settings.referenceSize;
        float horizontal = frame.x / pixelWidth;
        float vertical = frame.y / pixelHeight;
        return mode switch
        {
            StageFitMode.Stretch => frame,
            StageFitMode.Contain => new Vector2(pixelWidth, pixelHeight) * MathF.Min(horizontal, vertical),
            StageFitMode.Original => new Vector2(pixelWidth, pixelHeight) / settings.pixelsPerUnit,
            _ => new Vector2(pixelWidth, pixelHeight) * MathF.Max(horizontal, vertical)
        };
    }
}
