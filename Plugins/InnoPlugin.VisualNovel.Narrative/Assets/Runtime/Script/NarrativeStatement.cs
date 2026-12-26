using System.Collections.Generic;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Describes one parsed script statement; the statement tree is the data shown by both the text and the card view.
/// </summary>
public sealed class NarrativeStatement
{
    /// <summary>
    /// Gets or sets the statement kind.
    /// </summary>
    public NarrativeStatementKind kind { get; set; }

    /// <summary>
    /// Gets or sets the index of the owning chapter.
    /// </summary>
    public int chapter { get; set; }

    /// <summary>
    /// Gets or sets the one-based source line.
    /// </summary>
    public int line { get; set; }

    /// <summary>
    /// Gets or sets the one-based source column of the first token.
    /// </summary>
    public int column { get; set; }

    /// <summary>
    /// Gets or sets the nesting depth below the fragment.
    /// </summary>
    public int depth { get; set; }

    /// <summary>
    /// Gets or sets the stable line identity of dialogue, menu prompts and choices.
    /// </summary>
    public string lineID { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the speaker of dialogue, or empty text for narration.
    /// </summary>
    public string speaker { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the displayed source text of dialogue, prompts and choices.
    /// </summary>
    public string text { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the main operand: a label, variable, stage target, audio channel or extension command identity.
    /// </summary>
    public string target { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the secondary operand: an expression name, audio clip or assignment operator.
    /// </summary>
    public string variant { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the condition or assigned expression text.
    /// </summary>
    public string expression { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets whether a choice is the default selection.
    /// </summary>
    public bool isDefault { get; set; }

    /// <summary>
    /// Gets the named parameters in source order.
    /// </summary>
    public List<NarrativeArgument> arguments { get; } = [];

    /// <summary>
    /// Gets the nested statements.
    /// </summary>
    public List<NarrativeStatement> children { get; } = [];
}
