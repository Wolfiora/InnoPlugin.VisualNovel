using System.Collections.Generic;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Describes one compiled chapter of a story.
/// </summary>
public sealed class NarrativeChapter
{
    /// <summary>
    /// Gets the index inside the story.
    /// </summary>
    public int index { get; init; }

    /// <summary>
    /// Gets the stable chapter identity.
    /// </summary>
    public string id { get; init; } = string.Empty;

    /// <summary>
    /// Gets the author-facing chapter name.
    /// </summary>
    public string name { get; init; } = string.Empty;

    /// <summary>
    /// Gets the fragments in source order.
    /// </summary>
    public IReadOnlyList<NarrativeFragment> fragments { get; init; } = [];
}
