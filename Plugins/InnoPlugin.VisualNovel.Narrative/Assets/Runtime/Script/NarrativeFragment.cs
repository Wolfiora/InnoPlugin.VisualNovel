using System.Collections.Generic;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Describes one labelled fragment of a chapter.
/// </summary>
public sealed class NarrativeFragment
{
    /// <summary>
    /// Gets the label name.
    /// </summary>
    public string name { get; init; } = string.Empty;

    /// <summary>
    /// Gets the index of the owning chapter.
    /// </summary>
    public int chapter { get; init; }

    /// <summary>
    /// Gets the one-based line of the label, or of the first statement of an implicit fragment.
    /// </summary>
    public int line { get; init; }

    /// <summary>
    /// Gets whether the fragment was created for statements written before the first label.
    /// </summary>
    public bool isImplicit { get; init; }

    /// <summary>
    /// Gets the index of the first instruction.
    /// </summary>
    public int start { get; internal set; }

    /// <summary>
    /// Gets the index after the last instruction.
    /// </summary>
    public int end { get; internal set; }

    /// <summary>
    /// Gets the statements of the fragment body.
    /// </summary>
    public IReadOnlyList<NarrativeStatement> statements { get; init; } = [];
}
