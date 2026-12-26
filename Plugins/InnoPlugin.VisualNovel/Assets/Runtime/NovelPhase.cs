namespace InnoPlugin.VisualNovel;

/// <summary>
/// Describes what a <see cref="NovelDirector"/> is presenting.
/// </summary>
public enum NovelPhase
{
    /// <summary>
    /// The director has not started.
    /// </summary>
    Idle,

    /// <summary>
    /// The title screen is shown.
    /// </summary>
    Title,

    /// <summary>
    /// A story is running.
    /// </summary>
    Story,

    /// <summary>
    /// The story has reached its end.
    /// </summary>
    Ended
}
