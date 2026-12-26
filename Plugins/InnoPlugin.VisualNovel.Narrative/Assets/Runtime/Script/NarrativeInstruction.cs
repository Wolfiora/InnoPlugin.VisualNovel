using System;
using System.Collections.Generic;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Describes one compiled instruction of a narrative program.
/// </summary>
public sealed class NarrativeInstruction
{
    /// <summary>
    /// Gets the index inside the program.
    /// </summary>
    public int index { get; internal set; }

    /// <summary>
    /// Gets the operation.
    /// </summary>
    public NarrativeOpcode opcode { get; init; }

    /// <summary>
    /// Gets the index of the owning chapter.
    /// </summary>
    public int chapter { get; init; }

    /// <summary>
    /// Gets the one-based source line.
    /// </summary>
    public int line { get; init; }

    /// <summary>
    /// Gets the one-based source column.
    /// </summary>
    public int column { get; init; }

    /// <summary>
    /// Gets the name of the owning fragment.
    /// </summary>
    public string fragment { get; init; } = string.Empty;

    /// <summary>
    /// Gets the stable line identity of dialogue and menu prompts.
    /// </summary>
    public string lineID { get; init; } = string.Empty;

    /// <summary>
    /// Gets the speaker of dialogue, or empty text for narration.
    /// </summary>
    public string speaker { get; init; } = string.Empty;

    /// <summary>
    /// Gets the source text of dialogue and menu prompts.
    /// </summary>
    public string text { get; init; } = string.Empty;

    /// <summary>
    /// Gets the main operand: a label, variable, stage target, audio channel or extension command identity.
    /// </summary>
    public string target { get; init; } = string.Empty;

    /// <summary>
    /// Gets the secondary operand: an expression name, audio clip or assignment operator.
    /// </summary>
    public string variant { get; init; } = string.Empty;

    /// <summary>
    /// Gets the condition or assigned expression, when the operation has one.
    /// </summary>
    public NarrativeExpression? expression { get; init; }

    /// <summary>
    /// Gets the named parameters.
    /// </summary>
    public IReadOnlyList<NarrativeArgument> arguments { get; init; } = Array.Empty<NarrativeArgument>();

    /// <summary>
    /// Gets the menu choices.
    /// </summary>
    public IReadOnlyList<NarrativeChoice> choices { get; init; } = Array.Empty<NarrativeChoice>();

    /// <summary>
    /// Gets the target instruction index of a branch, goto, jump or call; minus one when unresolved.
    /// </summary>
    public int jump { get; internal set; } = -1;

    internal NarrativeExpression?[] argumentExpressions { get; init; } = [];

    /// <summary>
    /// Gets a short single-line description for debuggers and traces.
    /// </summary>
    public string summary => opcode switch
    {
        NarrativeOpcode.Say => speaker.Length == 0 ? $"\"{text}\"" : $"{speaker} \"{text}\"",
        NarrativeOpcode.Menu => $"menu \"{text}\" ({choices.Count} choices)",
        NarrativeOpcode.Assign => $"$ {target} {variant} {expression?.source}",
        NarrativeOpcode.Branch => $"if {expression?.source}",
        NarrativeOpcode.Goto => "goto",
        NarrativeOpcode.Extension => $"@{target}",
        NarrativeOpcode.Return => "return",
        _ => $"{opcode.ToString().ToLowerInvariant()} {target} {variant}".TrimEnd()
    };
}
