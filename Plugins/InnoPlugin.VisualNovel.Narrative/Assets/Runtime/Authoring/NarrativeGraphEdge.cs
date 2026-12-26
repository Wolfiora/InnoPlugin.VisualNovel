namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Connects two nodes of a narrative graph.
/// </summary>
public struct NarrativeGraphEdge
{
    /// <summary>
    /// Gets or sets the source node name.
    /// </summary>
    public string from { get; set; }

    /// <summary>
    /// Gets or sets the destination node name.
    /// </summary>
    public string to { get; set; }

    /// <summary>
    /// Gets or sets how the story moves.
    /// </summary>
    public NarrativeGraphEdgeKind kind { get; set; }

    /// <summary>
    /// Gets or sets the choice text, or empty text.
    /// </summary>
    public string text { get; set; }

    /// <summary>
    /// Gets or sets the one-based source line of the transfer.
    /// </summary>
    public int line { get; set; }
}
