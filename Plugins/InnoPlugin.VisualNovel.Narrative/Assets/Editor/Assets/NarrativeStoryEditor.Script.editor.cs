using System;
using System.Collections.Generic;
using System.Linq;
using InnoPlugin.VisualNovel.Narrative;

namespace InnoPlugin.VisualNovel.Narrative.Editor;

public sealed partial class NarrativeStoryEditor
{
    private const float ROW_HEIGHT = 22;

    private static readonly (string title, string text)[] TEMPLATES =
    [
        ("Dialogue", "Speaker \"New line.\""),
        ("Narration", "\"New narration.\""),
        ("Menu", "menu \"Question?\":\n    \"First choice\":\n        \"Result of the first choice.\"\n    \"Second choice\":\n        \"Result of the second choice.\""),
        ("Scene", "scene background with crossfade duration 1"),
        ("Show", "show Character expression"),
        ("Hide", "hide Character"),
        ("Play Music", "play music clip volume 80% loop fadein 1"),
        ("Stop Music", "stop music fadeout 1"),
        ("Set Variable", "$ variable = 0"),
        ("If", "if variable > 0:\n    \"The condition holds.\""),
        ("Jump", "jump start"),
        ("Call", "call start"),
        ("Label", "label new_label:"),
        ("Wait", "wait 1"),
        ("Comment", "# Note")
    ];

    private static bool DrawScript(
        NarrativeForm form,
        View view,
        NarrativeStoryAsset story,
        NarrativeProgram program,
        NarrativeDiagnostic[] diagnostics
    ) {
        bool changed = false;
        form.Heading("Chapter");
        if (story.chapters.Length == 0)
        {
            form.Label("The story has no chapters.");
            if (form.Button("Add Chapter", !form.readOnly))
            {
                story.chapters = [new NarrativeChapterSource { id = CreateChapterID(story), name = "Chapter 1", source = string.Empty }];
                return true;
            }
            return false;
        }
        form.Index("Chapter", ref view.chapter, story.chapters.Select(static (chapter, index) => $"{index + 1}. {chapter.name}").ToArray());
        NarrativeChapterSource[] chapters = story.chapters;
        string name = chapters[view.chapter].name ?? string.Empty;
        if (form.Text("Name", ref name))
        {
            chapters[view.chapter].name = name;
            changed = true;
        }
        if (form.Button("Add Chapter", !form.readOnly))
        {
            story.chapters = [.. chapters, new NarrativeChapterSource { id = CreateChapterID(story), name = $"Chapter {chapters.Length + 1}", source = "\"A new chapter begins.\"" }];
            view.chapter = chapters.Length;
            view.line = 1;
            return true;
        }

        string source = chapters[view.chapter].source ?? string.Empty;
        List<string> lines = NarrativeScriptEditing.Split(source);
        view.line = Math.Clamp(view.line, 1, lines.Count);
        var statements = new Dictionary<int, NarrativeStatement>();
        if (view.chapter < program.chapters.Count)
        {
            foreach (NarrativeStatement statement in NarrativeCompiler.Flatten(program.chapters[view.chapter].fragments.SelectMany(static fragment => fragment.statements)))
            {
                statements.TryAdd(statement.line, statement);
            }
        }
        ILookup<int, NarrativeDiagnostic> problems = diagnostics.Where(value => value.chapter == view.chapter).ToLookup(static value => value.line);

        form.Heading("Script");
        float width = form.width;
        form.Canvas(lines.Count * ROW_HEIGHT + 8);
        form.Fill(0, 0, width, lines.Count * ROW_HEIGHT + 8, NarrativeForm.SURFACE);
        form.Fill(0, 0, 38, lines.Count * ROW_HEIGHT + 8, NarrativeForm.BACKGROUND);
        for (int i = 0; i < lines.Count; i++)
        {
            int number = i + 1;
            float y = 4 + i * ROW_HEIGHT;
            string content = lines[i].Trim();
            int depth = (lines[i].Length - lines[i].TrimStart().Length) / 4;
            if (number == view.line)
            {
                form.Fill(38, y, width - 38, ROW_HEIGHT, NarrativeForm.SELECTION);
            }
            form.Caption(number.ToString(), 6, y, 30, ROW_HEIGHT, number == view.line ? NarrativeForm.TEXT : NarrativeForm.MUTED);
            NarrativeDiagnostic[] found = problems[number].ToArray();
            if (found.Length > 0)
            {
                form.Fill(38, y, 3, ROW_HEIGHT, found.Any(static value => value.isError) ? NarrativeForm.ERROR : NarrativeForm.WARNING);
            }
            float x = 48 + depth * 18;
            if (content.Length > 0)
            {
                statements.TryGetValue(number, out NarrativeStatement? statement);
                (string badge, string color) = Describe(statement, content);
                form.Fill(x, y + 3, 62, ROW_HEIGHT - 6, NarrativeForm.BACKGROUND);
                form.Outline(x, y + 3, 62, ROW_HEIGHT - 6, color);
                form.Caption(badge, x + 6, y, 54, ROW_HEIGHT, color);
                float left = x + 70;
                if (statement is { kind: NarrativeStatementKind.Say, speaker.Length: > 0 })
                {
                    form.Caption(statement.speaker, left, y, 84, ROW_HEIGHT, NarrativeForm.TYPE);
                    form.Caption(Shorten("\"" + statement.text + "\"", width - left - 96), left + 88, y, width - left - 92, ROW_HEIGHT, NarrativeForm.STRING);
                }
                else
                {
                    string tint = content.StartsWith('#') ? NarrativeForm.MUTED
                        : statement?.kind is NarrativeStatementKind.Say or NarrativeStatementKind.Choice ? NarrativeForm.STRING
                        : NarrativeForm.TEXT;
                    form.Caption(Shorten(content, width - left - 8), left, y, width - left - 4, ROW_HEIGHT, tint);
                }
            }
            if (form.Hit("line/" + number, 0, y, width, ROW_HEIGHT))
            {
                view.line = number;
            }
        }
        form.EndCanvas();

        foreach (NarrativeDiagnostic diagnostic in problems.SelectMany(static group => group).Take(8))
        {
            form.Label($"{(diagnostic.isError ? "Error" : "Warning")} {diagnostic.code}, line {diagnostic.line}: {diagnostic.message}");
        }

        string selected = lines[view.line - 1].Trim();
        statements.TryGetValue(view.line, out NarrativeStatement? current);
        form.Heading("Command");
        form.Label($"Line {view.line}: {Describe(current, selected).badge}" + (current is { lineID.Length: > 0 } ? $"  ·  ID {current.lineID}" : string.Empty));
        string edited = source;
        List<NarrativeToken> tokens = NarrativeLexer.Tokenize(lines[view.line - 1]);
        void Token(
            string label,
            int index
        ) {
            if (index < tokens.Count)
            {
                string value = tokens[index].text.TrimEnd(':');
                if (form.Text(label, ref value))
                {
                    edited = NarrativeScriptEditing.ReplaceToken(edited, view.line, index, value);
                }
            }
        }
        switch (current?.kind)
        {
            case NarrativeStatementKind.Say when tokens.Count > 0 && tokens[0].isQuoted:
                Token("Text", 0);
                break;
            case NarrativeStatementKind.Say:
                Token("Speaker", 0);
                Token("Text", 1);
                break;
            case NarrativeStatementKind.Choice:
                Token("Choice Text", 0);
                break;
            case NarrativeStatementKind.Menu when tokens.Count > 1 && tokens[1].isQuoted:
                Token("Prompt", 1);
                break;
            case NarrativeStatementKind.Label:
                Token("Name", 1);
                break;
            case NarrativeStatementKind.Jump:
            case NarrativeStatementKind.Call:
            {
                string[] labels = program.fragments.Where(static fragment => !fragment.isImplicit).Select(static fragment => fragment.name).ToArray();
                int index = Array.IndexOf(labels, current.target);
                if (labels.Length > 0 && form.Index("Target Label", ref index, labels))
                {
                    edited = NarrativeScriptEditing.ReplaceToken(edited, view.line, 1, labels[index]);
                }
                break;
            }
            case NarrativeStatementKind.Scene:
                Token("Background", 1);
                break;
            case NarrativeStatementKind.Show:
                Token("Character", 1);
                Token("Expression", 2);
                break;
            case NarrativeStatementKind.Hide:
                Token("Character", 1);
                break;
            case NarrativeStatementKind.Play:
                Token("Channel", 1);
                Token("Clip", 2);
                break;
            case NarrativeStatementKind.Stop:
                Token("Channel", 1);
                break;
            case NarrativeStatementKind.Wait:
                Token("Seconds", 1);
                break;
        }
        foreach (NarrativeArgument argument in current?.arguments ?? [])
        {
            form.Label($"{argument.name} = {(argument.expression.Length > 0 ? argument.expression : argument.value.ToString())}");
        }
        string raw = selected;
        if (form.Text("Source", ref raw))
        {
            edited = NarrativeScriptEditing.ReplaceLine(edited, view.line, raw);
        }

        form.Heading("Edit");
        form.Index("Template", ref view.template, TEMPLATES.Select(static template => template.title).ToArray());
        if (form.Button("Insert Below", !form.readOnly))
        {
            edited = NarrativeScriptEditing.InsertLine(edited, view.line, TEMPLATES[view.template].text);
            view.line++;
        }
        if (form.Button("Move Up", !form.readOnly))
        {
            edited = NarrativeScriptEditing.MoveLine(edited, view.line, -1, out view.line);
        }
        if (form.Button("Move Down", !form.readOnly))
        {
            edited = NarrativeScriptEditing.MoveLine(edited, view.line, 1, out view.line);
        }
        if (form.Button("Delete", !form.readOnly && lines.Count > 1))
        {
            edited = NarrativeScriptEditing.DeleteLine(edited, view.line);
        }
        if (!string.Equals(edited, source, StringComparison.Ordinal))
        {
            chapters[view.chapter].source = edited;
            changed = true;
        }
        if (changed)
        {
            story.chapters = chapters;
        }
        return changed;
    }

    private static (string badge, string color) Describe(
        NarrativeStatement? statement,
        string content
    ) {
        if (statement is null)
        {
            if (content.StartsWith('#'))
            {
                return ("Note", NarrativeForm.MUTED);
            }
            if (content.StartsWith("label ", StringComparison.Ordinal))
            {
                return ("Label", NarrativeForm.METHOD);
            }
            return (content.StartsWith("else", StringComparison.Ordinal) ? "Else" : "Text", NarrativeForm.KEYWORD);
        }
        return statement.kind switch
        {
            NarrativeStatementKind.Say => (statement.speaker.Length == 0 ? "Narrate" : "Say", NarrativeForm.STRING),
            NarrativeStatementKind.Menu or NarrativeStatementKind.Choice => (statement.kind.ToString(), NarrativeForm.WARNING),
            NarrativeStatementKind.Label or NarrativeStatementKind.Jump or NarrativeStatementKind.Call or NarrativeStatementKind.Return
                => (statement.kind.ToString(), NarrativeForm.METHOD),
            NarrativeStatementKind.Assign or NarrativeStatementKind.Define => ("Set", NarrativeForm.NUMBER),
            NarrativeStatementKind.If or NarrativeStatementKind.Elif or NarrativeStatementKind.Else => (statement.kind.ToString(), NarrativeForm.KEYWORD),
            NarrativeStatementKind.Extension => ("Command", NarrativeForm.ACCENT),
            NarrativeStatementKind.Character => ("Cast", NarrativeForm.TYPE),
            _ => (statement.kind.ToString(), NarrativeForm.TYPE)
        };
    }
}
