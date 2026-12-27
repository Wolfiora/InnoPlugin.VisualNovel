using System;
using InnoEditor.Annotations;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Scene;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Groups the stage visuals below its GameObject into one sorting layer with a parallax distance.
/// </summary>
/// <remarks>
/// A visual belongs to the nearest Stage Layer on itself or its ancestors. Visuals without a layer draw at order
/// zero and distance zero.
/// </remarks>
[StableTypeID("1c8d3a2f-6b54-4f0e-8d1a-93b6c2e4a701")]
[Icon(IconIDs.LAYER)]
public sealed class StageLayer : GameBehavior
{
    private float m_opacity = 1f;

    /// <summary>
    /// Gets or sets the draw order of the layer; larger values draw in front.
    /// </summary>
    [SerializableProperty]
    [Header("Layer", "Every stage visual below this object sorts and moves with the layer.")]
    [Tooltip("Larger values draw in front of smaller values.")]
    public int order { get; set; }

    /// <summary>
    /// Gets or sets the parallax distance. Zero moves with the stage, positive values lag behind the camera like
    /// distant scenery, and negative values move faster like foreground objects.
    /// </summary>
    [SerializableProperty]
    [Tooltip("0 moves with the stage. Positive values are farther away and follow the camera; negative values are closer and move faster.")]
    public float distance
    {
        get;
        set => field = float.IsFinite(value) ? MathF.Max(-0.9f, value) : 0f;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the layer and its visuals are drawn.
    /// </summary>
    [SerializableProperty]
    [Header("Appearance", "Multiplied with every visual in the layer.")]
    public bool visible { get; set; } = true;

    /// <summary>
    /// Gets or sets the color multiplied with every visual in the layer.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Tint (RGBA)")]
    public Vector4 tintRgba { get; set; } = new(1f, 1f, 1f, 1f);

    /// <summary>
    /// Gets or sets the color multiplied with every visual of the layer.
    /// </summary>
    public Color tint
    {
        get => new(tintRgba.x, tintRgba.y, tintRgba.z, tintRgba.w);
        set => tintRgba = new Vector4(value.r, value.g, value.b, value.a);
    }

    /// <summary>
    /// Gets or sets the opacity multiplied with every visual in the layer.
    /// </summary>
    [SerializableProperty]
    [Range(0f, 1f)]
    public float opacity
    {
        get => m_opacity;
        set => m_opacity = float.IsFinite(value) ? Math.Clamp(value, 0f, 1f) : 1f;
    }

    /// <summary>
    /// Gets the fraction of camera movement the layer follows: zero for the stage plane, approaching one for
    /// distant layers and negative for foreground layers.
    /// </summary>
    public float parallaxFactor => distance >= 0f ? distance / (1f + distance) : distance;

    /// <summary>
    /// Finds the layer that owns a transform by searching the object and its ancestors.
    /// </summary>
    /// <param name="transform">
    /// The transform whose layer is requested.
    /// </param>
    /// <returns>
    /// The nearest enabled layer, or <see langword="null"/> when the transform has no layer.
    /// </returns>
    public static StageLayer? Find(Transform transform)
    {
        ArgumentNullException.ThrowIfNull(transform);
        for (Transform? current = transform; current is not null; current = current.parent)
        {
            if (current.gameObject.TryGetComponent<StageLayer>(out StageLayer? layer) && layer is { enabled: true })
            {
                return layer;
            }
        }
        return null;
    }
}
