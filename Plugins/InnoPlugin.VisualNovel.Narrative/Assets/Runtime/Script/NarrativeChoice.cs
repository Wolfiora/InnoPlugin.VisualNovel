namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Describes one compiled menu choice.
/// </summary>
public sealed class NarrativeChoice
{
    /// <summary>
    /// Gets the stable line identity of the choice text.
    /// </summary>
    public string lineID { get; init; } = string.Empty;

    /// <summary>
    /// Gets the source text.
    /// </summary>
    public string text { get; init; } = string.Empty;

    /// <summary>
    /// Gets the availability condition, or null when the choice is always available.
    /// </summary>
    public NarrativeExpression? condition { get; init; }

    /// <summary>
    /// Gets whether the choice is the default selection.
    /// </summary>
    public bool isDefault { get; init; }

    /// <summary>
    /// Gets the one-based source line.
    /// </summary>
    public int line { get; init; }

    /// <summary>
    /// Gets the index of the first instruction of the choice body.
    /// </summary>
    public int jump { get; internal set; }
}
