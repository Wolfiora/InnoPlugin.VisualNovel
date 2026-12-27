using InnoEngine.Mathematics;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Describes the orthographic view a stage frame is built for.
/// </summary>
/// <param name="center">
/// The world position at the center of the view.
/// </param>
/// <param name="halfExtents">
/// The half width and half height of the view in world units.
/// </param>
/// <param name="roll">
/// The rotation of the view around its axis in radians.
/// </param>
/// <param name="parallaxCenter">
/// The camera position layers move against, or <see langword="null"/> to draw layers where they were authored.
/// </param>
/// <param name="parallaxZoom">
/// The camera zoom layers scale against.
/// </param>
public readonly record struct StageViewPose(
    Vector2 center,
    Vector2 halfExtents,
    float roll,
    Vector2? parallaxCenter = null,
    float parallaxZoom = 1f
);
