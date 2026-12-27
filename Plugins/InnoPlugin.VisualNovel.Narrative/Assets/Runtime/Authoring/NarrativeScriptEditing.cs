using System;
using System.Collections.Generic;
using System.Linq;

namespace InnoPlugin.VisualNovel.Narrative;

/// <summary>
/// Edits script text line by line; card views and command-line tools use it so the text stays the single source of truth.
/// </summary>
public static class NarrativeScriptEditing
{
    /// <summary>
    /// Splits a script into lines without line endings.
    /// </summary>
    /// <param name="source">The script text.</param>
    /// <returns>The lines.</returns>
    public static List<string> Split(string source)
        => (source ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').ToList();

    /// <summary>
    /// Replaces the content of a line, keeping its indentation.
    /// </summary>
    /// <param name="source">The script text.</param>
    /// <param name="line">The one-based line.</param>
    /// <param name="content">The new content without indentation.</param>
    /// <returns>The edited script.</returns>
    public static string ReplaceLine(
        string source,
        int line,
        string content
    ) {
        List<string> lines = Split(source);
        Check(lines, line);
        lines[line - 1] = Indentation(lines[line - 1]) + (content ?? string.Empty).Trim();
        return string.Join('\n', lines);
    }

    /// <summary>
    /// Inserts a line after a line, using the same indentation, or one level deeper when that line opens a block.
    /// </summary>
    /// <param name="source">The script text.</param>
    /// <param name="line">The one-based line to insert after; zero inserts at the top.</param>
    /// <param name="content">The new content without indentation.</param>
    /// <returns>The edited script.</returns>
    public static string InsertLine(
        string source,
        int line,
        string content
    ) {
        List<string> lines = Split(source);
        line = Math.Clamp(line, 0, lines.Count);
        string indentation = string.Empty;
        if (line > 0)
        {
            string previous = lines[line - 1];
            indentation = Indentation(previous);
            int comment = NarrativeLexer.FindComment(previous);
            if (previous[..comment].TrimEnd().EndsWith(':'))
            {
                indentation += "    ";
            }
        }
        lines.InsertRange(line, Split(content).Select(text => indentation + text));
        return string.Join('\n', lines);
    }

    /// <summary>
    /// Deletes a line together with the indented block it opens.
    /// </summary>
    /// <param name="source">The script text.</param>
    /// <param name="line">The one-based line.</param>
    /// <returns>The edited script.</returns>
    public static string DeleteLine(
        string source,
        int line
    ) {
        List<string> lines = Split(source);
        Check(lines, line);
        lines.RemoveRange(line - 1, BlockLength(lines, line));
        return string.Join('\n', lines);
    }

    /// <summary>
    /// Moves a line together with its block up or down past one sibling.
    /// </summary>
    /// <param name="source">The script text.</param>
    /// <param name="line">The one-based line.</param>
    /// <param name="direction">Minus one moves up; one moves down.</param>
    /// <param name="moved">The one-based line where the moved line now starts.</param>
    /// <returns>The edited script; unchanged when no sibling exists in that direction.</returns>
    public static string MoveLine(
        string source,
        int line,
        int direction,
        out int moved
    ) {
        List<string> lines = Split(source);
        Check(lines, line);
        moved = line;
        int depth = Indentation(lines[line - 1]).Length;
        int length = BlockLength(lines, line);
        if (direction < 0)
        {
            int sibling = line - 1;
            while (sibling >= 1 && (lines[sibling - 1].Trim().Length == 0 || Indentation(lines[sibling - 1]).Length > depth))
            {
                sibling--;
            }
            if (sibling < 1 || Indentation(lines[sibling - 1]).Length != depth)
            {
                return string.Join('\n', lines);
            }
            List<string> block = lines.GetRange(line - 1, length);
            lines.RemoveRange(line - 1, length);
            lines.InsertRange(sibling - 1, block);
            moved = sibling;
        }
        else
        {
            int next = line + length;
            while (next <= lines.Count && lines[next - 1].Trim().Length == 0)
            {
                next++;
            }
            if (next > lines.Count || Indentation(lines[next - 1]).Length != depth)
            {
                return string.Join('\n', lines);
            }
            int nextLength = BlockLength(lines, next);
            List<string> block = lines.GetRange(line - 1, length);
            lines.InsertRange(next - 1 + nextLength, block);
            lines.RemoveRange(line - 1, length);
            moved = next + nextLength - length;
        }
        return string.Join('\n', lines);
    }

    /// <summary>
    /// Replaces one token of a line, such as the speaker, the quoted text or a target name.
    /// </summary>
    /// <param name="source">The script text.</param>
    /// <param name="line">The one-based line.</param>
    /// <param name="token">The zero-based token index.</param>
    /// <param name="value">The new token text; quoted tokens are quoted and escaped automatically.</param>
    /// <returns>The edited script; unchanged when the token does not exist.</returns>
    public static string ReplaceToken(
        string source,
        int line,
        int token,
        string value
    ) {
        List<string> lines = Split(source);
        Check(lines, line);
        string text = lines[line - 1];
        List<NarrativeToken> tokens = NarrativeLexer.Tokenize(text);
        if ((token < 0 || token >= tokens.Count))
        {
            return string.Join('\n', lines);
        }
        NarrativeToken target = tokens[token];
        value ??= string.Empty;
        string replacement = target.isQuoted
            ? "\"" + value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\""
            : value.Trim();
        bool colon = !target.isQuoted && target.text.EndsWith(':') && !replacement.EndsWith(':');
        lines[line - 1] = text[..target.start] + replacement + (colon ? ":" : string.Empty) + text[Math.Min(target.end, text.Length)..];
        return string.Join('\n', lines);
    }

    private static int BlockLength(
        List<string> lines,
        int line
    ) {
        int depth = Indentation(lines[line - 1]).Length;
        int end = line;
        int last = line;
        while (end < lines.Count && (lines[end].Trim().Length == 0 || Indentation(lines[end]).Length > depth))
        {
            end++;
            if (lines[end - 1].Trim().Length != 0)
            {
                last = end;
            }
        }
        return last - line + 1;
    }

    private static string Indentation(string line) => line[..(line.Length - line.TrimStart().Length)];

    private static void Check(
        List<string> lines,
        int line
    ) {
        if (line < 1 || line > lines.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(line), $"Line {line} does not exist; the script has {lines.Count} lines.");
        }
    }
}
