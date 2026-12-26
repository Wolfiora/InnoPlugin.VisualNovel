namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Describes one selectable choice of a menu request.
/// </summary>
public sealed class NarrativeRequestChoice
{
    /// <summary>
    /// Gets the index passed to <see cref="NarrativeExecutor.Choose"/>.
    /// </summary>
    public int index { get; init; }

    /// <summary>
    /// Gets the stable line identity.
    /// </summary>
    public string lineID { get; init; } = string.Empty;

    /// <summary>
    /// Gets the localized, interpolated text with inline tags.
    /// </summary>
    public string text { get; init; } = string.Empty;

    /// <summary>
    /// Gets whether the choice is the default selection.
    /// </summary>
    public bool isDefault { get; init; }

    /// <summary>
    /// Gets whether the choice condition holds; a disabled choice cannot be selected.
    /// </summary>
    public bool isEnabled { get; init; } = true;

    /// <summary>
    /// Gets whether the player selected the choice before.
    /// </summary>
    public bool isSeen { get; init; }
}
