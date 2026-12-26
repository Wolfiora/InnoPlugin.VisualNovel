using System;
using System.Collections.Generic;
using System.Linq;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Holds a compiled story: chapters, fragments, instructions, declarations, translatable lines and diagnostics.
/// </summary>
public sealed class NarrativeProgram
{
    private readonly Dictionary<string, NarrativeFragment> m_labels;

    internal NarrativeProgram(
        IReadOnlyList<NarrativeChapter> chapters,
        IReadOnlyList<NarrativeInstruction> instructions,
        IReadOnlyList<NarrativeVariable> variables,
        IReadOnlyList<NarrativeCharacter> characters,
        IReadOnlyList<NarrativeLine> lines,
        IReadOnlyList<NarrativeDiagnostic> diagnostics,
        string hash
    ) {
        this.chapters = chapters;
        this.instructions = instructions;
        this.variables = variables;
        this.characters = characters;
        this.lines = lines;
        this.diagnostics = diagnostics;
        this.hash = hash;
        m_labels = new Dictionary<string, NarrativeFragment>(StringComparer.Ordinal);
        foreach (NarrativeFragment fragment in chapters.SelectMany(static chapter => chapter.fragments))
        {
            m_labels.TryAdd(fragment.name, fragment);
        }
    }

    /// <summary>
    /// Gets the chapters in story order.
    /// </summary>
    public IReadOnlyList<NarrativeChapter> chapters { get; }

    /// <summary>
    /// Gets all instructions; fragments own contiguous ranges.
    /// </summary>
    public IReadOnlyList<NarrativeInstruction> instructions { get; }

    /// <summary>
    /// Gets the declared variables.
    /// </summary>
    public IReadOnlyList<NarrativeVariable> variables { get; }

    /// <summary>
    /// Gets the declared characters.
    /// </summary>
    public IReadOnlyList<NarrativeCharacter> characters { get; }

    /// <summary>
    /// Gets every translatable line in story order.
    /// </summary>
    public IReadOnlyList<NarrativeLine> lines { get; }

    /// <summary>
    /// Gets the compiler diagnostics ordered by chapter, line and column.
    /// </summary>
    public IReadOnlyList<NarrativeDiagnostic> diagnostics { get; }

    /// <summary>
    /// Gets a stable hash of the sources, used to detect snapshots taken from another script revision.
    /// </summary>
    public string hash { get; }

    /// <summary>
    /// Gets whether any diagnostic is an error; a program with errors must not be executed.
    /// </summary>
    public bool hasErrors => diagnostics.Any(static diagnostic => diagnostic.isError);

    /// <summary>
    /// Gets all fragments in story order.
    /// </summary>
    public IEnumerable<NarrativeFragment> fragments => chapters.SelectMany(static chapter => chapter.fragments);

    /// <summary>
    /// Gets the fragment where a new playthrough starts: the label <c>start</c>, or the first fragment.
    /// </summary>
    public NarrativeFragment? entry => FindLabel("start") ?? fragments.FirstOrDefault();

    /// <summary>
    /// Finds a fragment by label.
    /// </summary>
    /// <param name="label">The label name.</param>
    /// <returns>The fragment, or null when the label does not exist.</returns>
    public NarrativeFragment? FindLabel(string label) => m_labels.GetValueOrDefault(label ?? string.Empty);

    /// <summary>
    /// Finds a declared character.
    /// </summary>
    /// <param name="id">The character identity used by scripts.</param>
    /// <returns>The declaration, or null when the character is not declared.</returns>
    public NarrativeCharacter? FindCharacter(string id)
    {
        foreach (NarrativeCharacter character in characters)
        {
            if (string.Equals(character.id, id, StringComparison.Ordinal))
            {
                return character;
            }
        }
        return null;
    }
}
