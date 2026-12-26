using System;
using System.Collections.Generic;
using System.Linq;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Provides syntax highlighting and completion for script text; used by editors and command-line tools.
/// </summary>
public static class NarrativeScriptAnalysis
{
    private static readonly HashSet<string> CLAUSES = new(StringComparer.Ordinal)
    {
        "with", "duration", "volume", "loop", "fadein", "fadeout", "at", "default", "id", "voice", "music", "sound", "flip", "if"
    };

    /// <summary>
    /// Computes the styled ranges of a script.
    /// </summary>
    /// <param name="source">The script text.</param>
    /// <returns>The spans in source order.</returns>
    public static NarrativeSpan[] Highlight(string source)
    {
        var spans = new List<NarrativeSpan>();
        int offset = 0;
        foreach (string raw in (source ?? string.Empty).Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            int comment = NarrativeLexer.FindComment(line);
            List<NarrativeToken> tokens = NarrativeLexer.Tokenize(line, true);
            string head = tokens.Count > 0 && !tokens[0].isQuoted ? tokens[0].text : string.Empty;
            bool expression = head is "$" or "if" or "elif" or "define" or "persistent";
            for (int i = 0; i < tokens.Count; i++)
            {
                NarrativeToken token = tokens[i];
                string style;
                if (token.isQuoted)
                {
                    style = "string";
                }
                else if (i == 0 && (NarrativeCompiler.keywords.Contains(token.text) || token.text == "$"))
                {
                    style = "keyword";
                }
                else if (i == 0 && token.text.StartsWith('@'))
                {
                    style = "method";
                }
                else if (i == 0)
                {
                    style = "type";
                }
                else if (token.text.Length > 0 && (char.IsDigit(token.text[0]) || token.text[0] == '#'))
                {
                    style = "number";
                }
                else if (token.text is "true" or "false" or "and" or "or" or "not")
                {
                    style = "keyword";
                }
                else if (head is "label" or "jump" or "call" && i == 1)
                {
                    style = "method";
                }
                else if (expression)
                {
                    style = char.IsLetter(token.text[0]) || token.text[0] == '_' ? "local" : "delimiter";
                }
                else if (CLAUSES.Contains(token.text))
                {
                    style = "parameter";
                }
                else if (token.text is ":" or "=")
                {
                    style = "delimiter";
                }
                else
                {
                    style = i == 1 ? "type" : "field";
                }
                int end = Math.Min(token.end, line.Length);
                if (style == "method" && token.text.EndsWith(':'))
                {
                    end--;
                }
                spans.Add(new NarrativeSpan { offset = offset + token.start, length = Math.Max(0, end - token.start), style = style });
            }
            if (comment < line.Length)
            {
                spans.Add(new NarrativeSpan { offset = offset + comment, length = line.Length - comment, style = "comment" });
            }
            offset += raw.Length + 1;
        }
        return spans.Where(static span => span.length > 0).ToArray();
    }

    /// <summary>
    /// Proposes completions at an offset: commands at the start of a line, labels after <c>jump</c> and <c>call</c>,
    /// characters after <c>show</c> and <c>hide</c>, and variables inside expressions and <c>{}</c> interpolation.
    /// </summary>
    /// <param name="program">The compiled story that supplies characters, labels and variables.</param>
    /// <param name="source">The script text being edited.</param>
    /// <param name="offset">The zero-based caret offset.</param>
    /// <param name="registry">The extension commands; the shared registry when null.</param>
    /// <returns>The proposals in display order.</returns>
    public static NarrativeCompletion[] Complete(
        NarrativeProgram program,
        string source,
        int offset,
        NarrativeCommandRegistry? registry = null
    ) {
        ArgumentNullException.ThrowIfNull(program);
        source ??= string.Empty;
        offset = Math.Clamp(offset, 0, source.Length);
        int lineStart = offset == 0 ? 0 : source.LastIndexOf('\n', offset - 1) + 1;
        string before = source[lineStart..offset];
        int wordStart = offset;
        while (wordStart > lineStart && (char.IsLetterOrDigit(source[wordStart - 1]) || source[wordStart - 1] is '_' or '.' or '-' or '@'))
        {
            wordStart--;
        }
        string prefix = source[wordStart..offset];
        string leading = source[lineStart..wordStart].Trim();
        var proposals = new List<(string label, string description)>();
        bool interpolation = before.LastIndexOf('{') > before.LastIndexOf('}');
        string head = leading.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
        if (interpolation || head is "$" or "if" or "elif")
        {
            proposals.AddRange(program.variables.Select(static variable => (variable.name, "variable")));
        }
        else if (leading.Length == 0)
        {
            proposals.AddRange(NarrativeCompiler.keywords.Select(static keyword => (keyword, "command")));
            proposals.AddRange(program.characters.Select(static character => (character.id, "character")));
            proposals.AddRange((registry ?? NarrativeCommandRegistry.shared).commands.Select(static command => ("@" + command.id, "extension")));
        }
        else if (leading is "jump" or "call")
        {
            proposals.AddRange(program.fragments.Where(static fragment => !fragment.isImplicit).Select(static fragment => (fragment.name, "label")));
        }
        else if (leading is "show" or "hide")
        {
            proposals.AddRange(program.characters.Select(static character => (character.id, "character")));
        }
        else if (head is "scene" or "show" or "play" or "stop" or "hide")
        {
            proposals.AddRange(CLAUSES.Where(static clause => clause is not ("default" or "id" or "if")).Select(static clause => (clause, "command")));
        }
        return proposals
            .Where(proposal => proposal.label.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .DistinctBy(static proposal => proposal.label)
            .Select(proposal => new NarrativeCompletion
            {
                offset = wordStart,
                length = offset - wordStart,
                label = proposal.label,
                description = proposal.description,
                replacement = proposal.label
            })
            .ToArray();
    }

    /// <summary>
    /// Converts a one-based line and column to a zero-based offset.
    /// </summary>
    /// <param name="source">The script text.</param>
    /// <param name="line">The one-based line.</param>
    /// <param name="column">The one-based column.</param>
    /// <returns>The offset, clamped to the text.</returns>
    public static int GetOffset(
        string source,
        int line,
        int column
    ) {
        source ??= string.Empty;
        int offset = 0;
        for (int i = 1; i < line; i++)
        {
            int next = source.IndexOf('\n', offset);
            if (next < 0)
            {
                return source.Length;
            }
            offset = next + 1;
        }
        int end = source.IndexOf('\n', offset);
        return Math.Min(offset + Math.Max(0, column - 1), end < 0 ? source.Length : end);
    }
}
