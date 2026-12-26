namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Records one executed instruction in a debugger trace.
/// </summary>
public struct NarrativeTraceEntry
{
    /// <summary>
    /// Gets or sets the position of the entry since the debugger attached.
    /// </summary>
    public int sequence { get; set; }

    /// <summary>
    /// Gets or sets the instruction index.
    /// </summary>
    public int instruction { get; set; }

    /// <summary>
    /// Gets or sets the index of the owning chapter.
    /// </summary>
    public int chapter { get; set; }

    /// <summary>
    /// Gets or sets the one-based source line.
    /// </summary>
    public int line { get; set; }

    /// <summary>
    /// Gets or sets the owning fragment.
    /// </summary>
    public string fragment { get; set; }

    /// <summary>
    /// Gets or sets the instruction summary.
    /// </summary>
    public string summary { get; set; }
}
