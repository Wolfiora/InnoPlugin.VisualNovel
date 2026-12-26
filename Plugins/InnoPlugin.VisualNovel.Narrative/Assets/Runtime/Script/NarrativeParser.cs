using System;
using System.Collections.Generic;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Turns the script text of one chapter into fragments of statements.
/// </summary>
internal sealed class NarrativeParser
{
    private static readonly HashSet<string> FLAGS = new(StringComparer.Ordinal) { "loop", "default", "skippable", "flip" };
    private static readonly string[] ASSIGNMENTS = ["+=", "-=", "*=", "/=", "="];

    private readonly int m_chapter;
    private readonly string m_chapterID;
    private readonly List<NarrativeDiagnostic> m_diagnostics;
    private readonly List<Line> m_lines = [];

    internal NarrativeParser(
        int chapter,
        string chapterID,
        string source,
        List<NarrativeDiagnostic> diagnostics
    ) {
        m_chapter = chapter;
        m_chapterID = chapterID;
        m_diagnostics = diagnostics;
        string[] raw = (source ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        for (int i = 0; i < raw.Length; i++)
        {
            string text = raw[i];
            int indent = 0;
            int offset = 0;
            while (offset < text.Length && (text[offset] == ' ' || text[offset] == '\t'))
            {
                indent += text[offset] == '\t' ? 4 : 1;
                offset++;
            }
            int end = NarrativeLexer.FindComment(text);
            if (text.AsSpan(offset, Math.Max(0, end - offset)).Trim().Length == 0)
            {
                continue;
            }
            m_lines.Add(new Line { number = i + 1, indent = indent, text = text });
        }
    }

    internal List<FragmentDraft> Parse()
    {
        var fragments = new List<FragmentDraft>();
        FragmentDraft? current = null;
        int index = 0;
        while (index < m_lines.Count)
        {
            Line line = m_lines[index];
            List<NarrativeToken> tokens = NarrativeLexer.Tokenize(line.text);
            if (tokens[0].text == "label" && !tokens[0].isQuoted)
            {
                index++;
                string name = tokens.Count > 1 ? tokens[1].text.TrimEnd(':') : string.Empty;
                if (name.Length == 0)
                {
                    Report("VN1001", "A label needs a name.", line.number, tokens[0].start, tokens[0].end - tokens[0].start);
                    name = $"{m_chapterID}_{line.number}";
                }
                if (tokens.Count > 2 && tokens[2].text != ":")
                {
                    Report("VN1005", $"Unexpected '{tokens[2].text}' after the label name.", line.number, tokens[2].start, tokens[2].end - tokens[2].start);
                }
                current = new FragmentDraft { name = name, line = line.number, column = tokens[0].start + 1 };
                fragments.Add(current);
                if (index < m_lines.Count && m_lines[index].indent > line.indent)
                {
                    current.statements.AddRange(ParseBlock(ref index, m_lines[index].indent, 0, false));
                }
                continue;
            }
            if (current is null)
            {
                current = new FragmentDraft { name = fragments.Count == 0 && m_chapter == 0 ? "start" : m_chapterID, line = line.number, column = 1, isImplicit = true };
                fragments.Add(current);
            }
            current.statements.AddRange(ParseBlock(ref index, line.indent, 0, false));
        }
        return fragments;
    }

    private List<NarrativeStatement> ParseBlock(
        ref int index,
        int indent,
        int depth,
        bool menu
    ) {
        var statements = new List<NarrativeStatement>();
        while (index < m_lines.Count)
        {
            Line line = m_lines[index];
            if (line.indent < indent)
            {
                break;
            }
            List<NarrativeToken> tokens = NarrativeLexer.Tokenize(line.text);
            bool label = tokens[0].text == "label" && !tokens[0].isQuoted;
            if (label && depth == 0 && !menu)
            {
                break;
            }
            if (line.indent > indent)
            {
                Report("VN1002", "Unexpected indentation.", line.number, 0, line.indent);
            }
            index++;
            if (label)
            {
                Report("VN1004", "A label cannot be nested inside another block.", line.number, tokens[0].start, 5);
                continue;
            }
            NarrativeStatement? statement = ParseStatement(line, tokens, depth, menu);
            if (statement is null)
            {
                continue;
            }
            statements.Add(statement);
            bool block = statement.kind is NarrativeStatementKind.Menu or NarrativeStatementKind.Choice or NarrativeStatementKind.If
                or NarrativeStatementKind.Elif or NarrativeStatementKind.Else;
            bool nested = index < m_lines.Count && m_lines[index].indent > line.indent;
            if (block && nested)
            {
                statement.children.AddRange(
                    ParseBlock(ref index, m_lines[index].indent, depth + 1, statement.kind == NarrativeStatementKind.Menu)
                );
            }
            else if (block)
            {
                Report("VN1003", "Expected an indented block.", line.number, tokens[0].start, line.text.TrimEnd().Length - tokens[0].start);
            }
        }
        return statements;
    }

    private NarrativeStatement? ParseStatement(
        Line line,
        List<NarrativeToken> tokens,
        int depth,
        bool menu
    ) {
        NarrativeToken head = tokens[0];
        var statement = new NarrativeStatement { chapter = m_chapter, line = line.number, column = head.start + 1, depth = depth };
        bool colon = StripColon(tokens);
        if (tokens.Count == 0)
        {
            Report("VN1005", "Unexpected ':'.", line.number, head.start, 1);
            return null;
        }
        head = tokens[0];
        if (menu)
        {
            if (!head.isQuoted)
            {
                Report("VN1006", "A menu contains only choices written as quoted text followed by ':'.", line.number, head.start, head.end - head.start);
                return null;
            }
            statement.kind = NarrativeStatementKind.Choice;
            statement.text = head.text;
            for (int i = 1; i < tokens.Count; i++)
            {
                if (tokens[i].text == "default" && !tokens[i].isQuoted)
                {
                    statement.isDefault = true;
                }
                else if (tokens[i].text == "id" && i + 1 < tokens.Count)
                {
                    statement.lineID = tokens[++i].text;
                }
                else if (tokens[i].text == "if" && i + 1 < tokens.Count)
                {
                    int tail = tokens.Count;
                    for (int k = i + 1; k < tokens.Count - 1; k++)
                    {
                        if (tokens[k].text == "id" && !tokens[k].isQuoted)
                        {
                            tail = k;
                            break;
                        }
                    }
                    statement.expression = line.text[tokens[i].end..tokens[tail - 1].end].Trim();
                    i = tail - 1;
                }
                else
                {
                    Report("VN1005", $"Unexpected '{tokens[i].text}' in a choice.", line.number, tokens[i].start, tokens[i].end - tokens[i].start);
                }
            }
            RequireColon(colon, line, tokens);
            return statement;
        }
        if (head.isQuoted || (tokens.Count > 1 && tokens[1].isQuoted && !head.isExpression && IsName(head.text) && !IsKeyword(head.text)))
        {
            int textIndex = head.isQuoted ? 0 : 1;
            statement.kind = NarrativeStatementKind.Say;
            statement.speaker = head.isQuoted ? string.Empty : head.text;
            statement.text = tokens[textIndex].text;
            ParseClauses(statement, line, tokens, textIndex + 1);
            ExtractLineID(statement);
            ForbidColon(colon, line, tokens);
            return statement;
        }
        string rest = line.text[head.end..NarrativeLexer.FindComment(line.text)].Trim();
        if (colon && rest.EndsWith(':'))
        {
            rest = rest[..^1].TrimEnd();
        }
        switch (head.text)
        {
            case "$":
                statement.kind = NarrativeStatementKind.Assign;
                ParseAssignment(statement, line, tokens, rest);
                ForbidColon(colon, line, tokens);
                return statement;
            case "define":
            case "persistent":
                statement.kind = NarrativeStatementKind.Define;
                statement.isDefault = head.text == "persistent";
                ParseAssignment(statement, line, tokens, rest);
                if (statement.variant != "=")
                {
                    Report("VN1007", "A declaration is written as 'define name = value'.", line.number, head.start, head.end - head.start);
                }
                ForbidColon(colon, line, tokens);
                return statement;
            case "character":
                statement.kind = NarrativeStatementKind.Character;
                if (!Operand(statement, line, tokens, 1, "a character identity"))
                {
                    return null;
                }
                int clause = 2;
                if (tokens.Count > 2 && tokens[2].isQuoted)
                {
                    statement.text = tokens[2].text;
                    clause = 3;
                }
                else
                {
                    statement.text = statement.target;
                }
                ParseClauses(statement, line, tokens, clause);
                ForbidColon(colon, line, tokens);
                return statement;
            case "scene":
            case "hide":
            case "stop":
                statement.kind = head.text == "scene" ? NarrativeStatementKind.Scene
                    : head.text == "hide" ? NarrativeStatementKind.Hide : NarrativeStatementKind.Stop;
                if (!Operand(statement, line, tokens, 1, head.text == "stop" ? "an audio channel" : "a target"))
                {
                    return null;
                }
                ParseClauses(statement, line, tokens, 2);
                ForbidColon(colon, line, tokens);
                return statement;
            case "show":
            case "play":
                statement.kind = head.text == "show" ? NarrativeStatementKind.Show : NarrativeStatementKind.Play;
                if (!Operand(statement, line, tokens, 1, head.text == "play" ? "an audio channel" : "a target"))
                {
                    return null;
                }
                int next = 2;
                if (tokens.Count > 2 && (head.text == "play" || !IsClauseStart(tokens, 2)))
                {
                    statement.variant = tokens[2].text;
                    next = 3;
                }
                else if (head.text == "play")
                {
                    Report("VN1008", "Expected an audio clip after the channel.", line.number, tokens[1].start, tokens[1].end - tokens[1].start);
                }
                ParseClauses(statement, line, tokens, next);
                ForbidColon(colon, line, tokens);
                return statement;
            case "menu":
                statement.kind = NarrativeStatementKind.Menu;
                int after = 1;
                if (tokens.Count > 1 && tokens[1].isQuoted)
                {
                    statement.text = tokens[1].text;
                    after = 2;
                }
                ParseClauses(statement, line, tokens, after);
                ExtractLineID(statement);
                RequireColon(colon, line, tokens);
                return statement;
            case "if":
            case "elif":
                statement.kind = head.text == "if" ? NarrativeStatementKind.If : NarrativeStatementKind.Elif;
                statement.expression = rest;
                if (rest.Length == 0)
                {
                    Report("VN1009", "Expected a condition.", line.number, head.start, head.end - head.start);
                }
                RequireColon(colon, line, tokens);
                return statement;
            case "else":
                statement.kind = NarrativeStatementKind.Else;
                if (tokens.Count > 1)
                {
                    Report("VN1005", $"Unexpected '{tokens[1].text}' after else.", line.number, tokens[1].start, tokens[1].end - tokens[1].start);
                }
                RequireColon(colon, line, tokens);
                return statement;
            case "call":
            case "jump":
                statement.kind = head.text == "call" ? NarrativeStatementKind.Call : NarrativeStatementKind.Jump;
                if (!Operand(statement, line, tokens, 1, "a label"))
                {
                    return null;
                }
                if (tokens.Count > 2)
                {
                    Report("VN1005", $"Unexpected '{tokens[2].text}' after the label.", line.number, tokens[2].start, tokens[2].end - tokens[2].start);
                }
                ForbidColon(colon, line, tokens);
                return statement;
            case "return":
                statement.kind = NarrativeStatementKind.Return;
                ForbidColon(colon, line, tokens);
                return statement;
            case "wait":
                statement.kind = NarrativeStatementKind.Wait;
                int start = 1;
                if (tokens.Count > 1 && !FLAGS.Contains(tokens[1].text))
                {
                    statement.arguments.Add(Argument("duration", tokens[1]));
                    start = 2;
                }
                ParseClauses(statement, line, tokens, start);
                ForbidColon(colon, line, tokens);
                return statement;
        }
        if (head.text.StartsWith('@') && head.text.Length > 1)
        {
            statement.kind = NarrativeStatementKind.Extension;
            ParseExtension(statement, line);
            return statement;
        }
        Report(
            "VN1010",
            $"Unknown statement '{head.text}'. Dialogue is written as: Speaker \"text\".",
            line.number,
            head.start,
            head.end - head.start
        );
        return null;
    }

    private void ParseAssignment(
        NarrativeStatement statement,
        Line line,
        List<NarrativeToken> tokens,
        string rest
    ) {
        int split = -1;
        string found = string.Empty;
        foreach (string candidate in ASSIGNMENTS)
        {
            int at = rest.IndexOf(candidate, StringComparison.Ordinal);
            if (at >= 0 && (split < 0 || at < split))
            {
                split = at;
                found = candidate;
            }
        }
        if (split <= 0)
        {
            Report("VN1007", "Expected 'name = value'.", line.number, tokens[0].start, line.text.TrimEnd().Length - tokens[0].start);
            return;
        }
        statement.target = rest[..split].Trim();
        statement.variant = found;
        statement.expression = rest[(split + found.Length)..].Trim();
        if (!IsName(statement.target))
        {
            Report("VN1007", $"'{statement.target}' is not a valid variable name.", line.number, tokens[0].end + 1, Math.Max(1, statement.target.Length));
        }
        if (statement.expression.Length == 0)
        {
            Report("VN1009", "Expected a value.", line.number, tokens[0].start, line.text.TrimEnd().Length - tokens[0].start);
        }
    }

    private void ParseExtension(
        NarrativeStatement statement,
        Line line
    ) {
        List<NarrativeToken> tokens = NarrativeLexer.Tokenize(line.text, true);
        statement.target = tokens[0].text[1..];
        int i = 1;
        while (i < tokens.Count)
        {
            NarrativeToken name = tokens[i];
            if (i + 2 < tokens.Count && tokens[i + 1].text == "=" && !tokens[i + 1].isQuoted)
            {
                statement.arguments.Add(Argument(name.text, tokens[i + 2]));
                i += 3;
            }
            else if (i + 1 < tokens.Count && tokens[i + 1].text == "=" && !tokens[i + 1].isQuoted)
            {
                Report("VN1009", $"Expected a value for '{name.text}'.", line.number, name.start, name.end - name.start);
                i += 2;
            }
            else
            {
                statement.arguments.Add(
                    new NarrativeArgument { name = name.text, value = NarrativeValue.From(true), expression = string.Empty }
                );
                i++;
            }
        }
    }

    private void ParseClauses(
        NarrativeStatement statement,
        Line line,
        List<NarrativeToken> tokens,
        int start
    ) {
        int i = start;
        while (i < tokens.Count)
        {
            NarrativeToken token = tokens[i];
            if (token.isQuoted || token.isExpression || !IsName(token.text))
            {
                Report("VN1005", $"Unexpected '{token.text}'.", line.number, token.start, token.end - token.start);
                i++;
                continue;
            }
            string name = token.text == "with" ? "transition" : token.text;
            if (FLAGS.Contains(token.text) || i + 1 >= tokens.Count)
            {
                statement.arguments.Add(new NarrativeArgument { name = name, value = NarrativeValue.From(true), expression = string.Empty });
                i++;
            }
            else
            {
                statement.arguments.Add(Argument(name, tokens[i + 1]));
                i += 2;
            }
        }
    }

    private static void ExtractLineID(NarrativeStatement statement)
    {
        for (int i = 0; i < statement.arguments.Count; i++)
        {
            if (statement.arguments[i].name == "id")
            {
                statement.lineID = statement.arguments[i].value.ToString();
                statement.arguments.RemoveAt(i);
                return;
            }
        }
    }

    private static NarrativeArgument Argument(
        string name,
        NarrativeToken token
    ) {
        if (token.isExpression)
        {
            return new NarrativeArgument { name = name, expression = token.text, value = default };
        }
        return new NarrativeArgument
        {
            name = name,
            expression = string.Empty,
            value = token.isQuoted ? NarrativeValue.From(token.text) : NarrativeValue.Parse(token.text)
        };
    }

    private bool Operand(
        NarrativeStatement statement,
        Line line,
        List<NarrativeToken> tokens,
        int index,
        string expected
    ) {
        if (tokens.Count <= index)
        {
            Report("VN1008", $"Expected {expected}.", line.number, tokens[0].start, tokens[0].end - tokens[0].start);
            return false;
        }
        statement.target = tokens[index].text;
        return true;
    }

    private static bool IsClauseStart(
        List<NarrativeToken> tokens,
        int index
    ) => tokens[index].text is "at" or "with" or "duration" or "layer" || FLAGS.Contains(tokens[index].text);

    private static bool StripColon(List<NarrativeToken> tokens)
    {
        NarrativeToken last = tokens[^1];
        if (last.isQuoted || last.isExpression || !last.text.EndsWith(':'))
        {
            return false;
        }
        if (last.text.Length == 1)
        {
            tokens.RemoveAt(tokens.Count - 1);
        }
        else
        {
            tokens[^1] = new NarrativeToken { text = last.text[..^1], start = last.start, end = last.end - 1 };
        }
        return true;
    }

    private void RequireColon(
        bool colon,
        Line line,
        List<NarrativeToken> tokens
    ) {
        if (!colon)
        {
            Report("VN1011", "Expected ':' at the end of the line.", line.number, tokens[^1].end, 1);
        }
    }

    private void ForbidColon(
        bool colon,
        Line line,
        List<NarrativeToken> tokens
    ) {
        if (colon)
        {
            Report("VN1005", "Unexpected ':' at the end of the line.", line.number, tokens[^1].end, 1);
        }
    }

    internal static bool IsName(string text)
    {
        if (text.Length == 0 || !NarrativeExpression.IsIdentifierStart(text[0]))
        {
            return false;
        }
        foreach (char value in text)
        {
            if (!NarrativeExpression.IsIdentifierPart(value) && value != '-')
            {
                return false;
            }
        }
        return true;
    }

    internal static bool IsKeyword(string text)
        => Array.IndexOf(NarrativeCompiler.KEYWORDS, text) >= 0;

    private void Report(
        string code,
        string message,
        int line,
        int offset,
        int length
    ) => m_diagnostics.Add(
        new NarrativeDiagnostic
        {
            code = code,
            severity = NarrativeDiagnosticSeverity.Error,
            message = message,
            chapter = m_chapter,
            line = line,
            column = offset + 1,
            length = Math.Max(1, length)
        }
    );

    internal sealed class FragmentDraft
    {
        public string name = string.Empty;
        public int line;
        public int column;
        public bool isImplicit;
        public List<NarrativeStatement> statements = [];
    }

    private struct Line
    {
        public int number;
        public int indent;
        public string text;
    }
}
