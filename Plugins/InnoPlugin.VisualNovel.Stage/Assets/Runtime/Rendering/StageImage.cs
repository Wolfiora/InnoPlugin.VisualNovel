using System;
using InnoEngine.Mathematics;
using InnoEngine.Rendering;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Describes one resolved image of a stage visual: its texture, world size and pivot.
/// </summary>
internal readonly record struct StageImage(
    TextureAsset? texture,
    StageDynamicTexture? dynamicTexture,
    Vector2 size,
    Vector2 pivot
) {
    internal static StageImage empty => default;

    /// <summary>
    /// Gets the sampled region as (left, top, right, bottom) in texture coordinates; all zero samples the whole texture.
    /// </summary>
    internal Vector4 region { get; init; }

    internal bool hasRegion => region.z > region.x && region.w > region.y;

    internal bool hasTexture => texture is { isMissing: false } || dynamicTexture is { isReady: true };

    internal bool isDrawable => hasTexture && size.x > 0f && size.y > 0f;

    internal bool SharesGeometryWith(StageImage other)
        => MathF.Abs(size.x - other.size.x) < 0.0001f
           && MathF.Abs(size.y - other.size.y) < 0.0001f
           && MathF.Abs(pivot.x - other.pivot.x) < 0.0001f
           && MathF.Abs(pivot.y - other.pivot.y) < 0.0001f
           && region == other.region;
}

/// <summary>
/// Holds CPU pixels that a stage component uploads as a texture, such as decoded video frames.
/// </summary>
internal sealed class StageDynamicTexture(string resourceID)
{
    internal string resourceID { get; } = resourceID;
    internal int width { get; private set; }
    internal int height { get; private set; }
    internal byte[] pixels { get; private set; } = [];
    internal long revision { get; private set; }

    internal bool isReady => width > 0 && height > 0 && pixels.Length == width * height * 4;

    internal void SetPixels(
        int width,
        int height,
        byte[] rgba
    ) {
        ArgumentNullException.ThrowIfNull(rgba);
        if (width <= 0 || height <= 0 || rgba.Length != width * height * 4)
        {
            throw new ArgumentException("Pixel data must contain width * height RGBA8 texels.", nameof(rgba));
        }
        this.width = width;
        this.height = height;
        pixels = rgba;
        revision++;
    }
}
