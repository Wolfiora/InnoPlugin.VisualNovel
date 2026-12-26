namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Describes one node of a narrative graph: a label, or a chapter in the project graph.
/// </summary>
public struct NarrativeGraphNode
{
    /// <summary>
    /// Gets or sets the label or chapter name.
    /// </summary>
    public string name { get; set; }

    /// <summary>
    /// Gets or sets the index of the owning chapter.
    /// </summary>
    public int chapter { get; set; }

    /// <summary>
    /// Gets or sets the one-based source line, or zero for chapters.
    /// </summary>
    public int line { get; set; }

    /// <summary>
    /// Gets or sets the layout column: the distance from the entry node.
    /// </summary>
    public int column { get; set; }

    /// <summary>
    /// Gets or sets the layout row inside the column.
    /// </summary>
    public int row { get; set; }

    /// <summary>
    /// Gets or sets the number of dialogue lines.
    /// </summary>
    public int lines { get; set; }

    /// <summary>
    /// Gets or sets the number of menus.
    /// </summary>
    public int menus { get; set; }

    /// <summary>
    /// Gets or sets whether execution can reach the node.
    /// </summary>
    public bool isReachable { get; set; }
}
