namespace InnoPlugin.VisualNovel;

/// <summary>
/// Identifies the mixing group of a visual novel sound.
/// </summary>
public enum NovelAudioChannel
{
    /// <summary>
    /// Looping background music; one clip at a time.
    /// </summary>
    Music,

    /// <summary>
    /// Looping environment sound; one clip at a time.
    /// </summary>
    Ambience,

    /// <summary>
    /// One-shot sound effects.
    /// </summary>
    Sound,

    /// <summary>
    /// Character voice; a new line replaces the previous one.
    /// </summary>
    Voice
}
