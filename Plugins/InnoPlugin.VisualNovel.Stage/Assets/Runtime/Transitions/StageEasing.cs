using System;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Selects the timing curve applied to a stage transition or tween.
/// </summary>
public enum StageEasing
{
    /// <summary>
    /// Progress advances at a constant rate.
    /// </summary>
    Linear,

    /// <summary>
    /// Progress starts slowly and accelerates.
    /// </summary>
    EaseIn,

    /// <summary>
    /// Progress starts quickly and decelerates.
    /// </summary>
    EaseOut,

    /// <summary>
    /// Progress accelerates, then decelerates.
    /// </summary>
    EaseInOut,

    /// <summary>
    /// Progress follows a cubic curve that decelerates strongly near the end.
    /// </summary>
    CubicOut,

    /// <summary>
    /// Progress overshoots the target slightly and settles back.
    /// </summary>
    BackOut
}

/// <summary>
/// Evaluates <see cref="StageEasing"/> curves.
/// </summary>
public static class StageEase
{
    private const float BACK_OVERSHOOT = 1.70158f;

    /// <summary>
    /// Maps linear progress onto the selected easing curve.
    /// </summary>
    /// <param name="easing">
    /// The curve to evaluate.
    /// </param>
    /// <param name="progress">
    /// Linear progress; values outside zero to one are clamped.
    /// </param>
    /// <returns>
    /// The eased progress. Only <see cref="StageEasing.BackOut"/> may exceed one before it settles.
    /// </returns>
    public static float Evaluate(
        StageEasing easing,
        float progress
    ) {
        float t = float.IsFinite(progress) ? Math.Clamp(progress, 0f, 1f) : 1f;
        float inverse = 1f - t;
        return easing switch
        {
            StageEasing.EaseIn => t * t,
            StageEasing.EaseOut => 1f - inverse * inverse,
            StageEasing.EaseInOut => t * t * (3f - 2f * t),
            StageEasing.CubicOut => 1f - inverse * inverse * inverse,
            StageEasing.BackOut => 1f + (BACK_OVERSHOOT + 1f) * MathF.Pow(t - 1f, 3f) + BACK_OVERSHOOT * MathF.Pow(t - 1f, 2f),
            _ => t
        };
    }
}
