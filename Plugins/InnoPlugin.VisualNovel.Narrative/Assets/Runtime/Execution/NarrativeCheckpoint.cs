namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Stores the execution state at one blocking point; rollback returns to an earlier checkpoint.
/// </summary>
public struct NarrativeCheckpoint
{
    /// <summary>
    /// Gets or sets the index of the blocking instruction.
    /// </summary>
    public int instruction { get; set; }

    /// <summary>
    /// Gets or sets the return addresses, outermost first.
    /// </summary>
    public int[] callStack { get; set; }

    /// <summary>
    /// Gets or sets the save-scope variables before the instruction ran.
    /// </summary>
    public NarrativeVariableValue[] variables { get; set; }

    /// <summary>
    /// Gets or sets the lasting presentation requests before the instruction ran.
    /// </summary>
    public NarrativeStageEntry[] stage { get; set; }

    /// <summary>
    /// Gets or sets the number of backlog entries before the instruction ran.
    /// </summary>
    public int backlogCount { get; set; }

    /// <summary>
    /// Gets or sets the deterministic random state before the instruction ran.
    /// </summary>
    public long random { get; set; }
}
