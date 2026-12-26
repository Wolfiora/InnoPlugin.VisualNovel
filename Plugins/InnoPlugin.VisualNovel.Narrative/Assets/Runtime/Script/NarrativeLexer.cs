using System;
using System.Collections.Generic;
using System.Text;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Splits script lines into tokens; shared by the compiler and by Editor syntax highlighting.
/// </summary>
public static class NarrativeLexer
{
    /// <summary>
    /// Finds where the comment of a line starts.
    /// </summary>
    /// <param name="line">The line text.</param>
    /// <returns>The zero-based offset of the comment marker, or the line length when there is no comment.</returns>
    public static int FindComment(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        bool quoted = false;
        for (int i = 0; i < line.Length; i++)
        {
            char current = line[i];
            if (current == '\\' && quoted)
            {
                i++;
            }
            else if (current == '"')
            {
                quoted = !quoted;
            }
            else if (current == '#' && !quoted && (i == 0 || char.IsWhiteSpace(line[i - 1])) && !IsColor(line, i))
            {
                return i;
            }
        }
        return line.Length;
    }

    /// <summary>
    /// Splits the code part of a line into tokens.
    /// </summary>
    /// <param name="line">The line text.</param>
    /// <param name="splitAssignments">Whether <c>=</c> outside quotes is returned as its own token.</param>
    /// <returns>The tokens in source order.</returns>
    public static List<NarrativeToken> Tokenize(
        string line,
        bool splitAssignments = false
    ) {
        ArgumentNullException.ThrowIfNull(line);
        var tokens = new List<NarrativeToken>();
        int end = FindComment(line);
        int i = 0;
        while (i < end)
        {
            char current = line[i];
            if (char.IsWhiteSpace(current))
            {
                i++;
                continue;
            }
            int start = i;
            if (current == '"')
            {
                var builder = new StringBuilder();
                i++;
                while (i < end && line[i] != '"')
                {
                    if (line[i] == '\\' && i + 1 < end)
                    {
                        i++;
                        builder.Append(line[i] == 'n' ? '\n' : line[i]);
                    }
                    else
                    {
                        builder.Append(line[i]);
                    }
                    i++;
                }
                i = Math.Min(end, i + 1);
                tokens.Add(new NarrativeToken { text = builder.ToString(), start = start, end = i, isQuoted = true });
                continue;
            }
            if (current == '(')
            {
                int depth = 0;
                while (i < end)
                {
                    if (line[i] == '(')
                    {
                        depth++;
                    }
                    else if (line[i] == ')' && --depth == 0)
                    {
                        i++;
                        break;
                    }
                    i++;
                }
                string inner = line[(start + 1)..Math.Max(start + 1, line[i - 1] == ')' ? i - 1 : i)];
                tokens.Add(new NarrativeToken { text = inner, start = start, end = i, isExpression = true });
                continue;
            }
            if (splitAssignments && current == '=')
            {
                i++;
                tokens.Add(new NarrativeToken { text = "=", start = start, end = i });
                continue;
            }
            while (i < end && !char.IsWhiteSpace(line[i]) && line[i] != '"' && !(splitAssignments && line[i] == '='))
            {
                i++;
            }
            tokens.Add(new NarrativeToken { text = line[start..i], start = start, end = i });
        }
        return tokens;
    }

    private static bool IsColor(
        string line,
        int index
    ) {
        int end = index + 1;
        while (end < line.Length && Uri.IsHexDigit(line[end]))
        {
            end++;
        }
        int digits = end - index - 1;
        return digits is 3 or 6 or 8 && (end == line.Length || char.IsWhiteSpace(line[end]) || line[end] == ':');
    }
}
