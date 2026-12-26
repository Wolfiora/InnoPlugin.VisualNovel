using System;
using System.Collections.Generic;
using System.Linq;
using InnoPlugin.VisualNovel.Narrative;

namespace InnoPlugin.VisualNovel.Narrative.Editor;

public sealed partial class NarrativeStoryEditor
{
    private static bool DrawVariables(
        NarrativeForm form,
        View view,
        NarrativeStoryAsset story,
        NarrativeProgram program
    ) {
        form.Heading("Variables");
        NarrativeVariableUsage[] usages = NarrativeReport.FindVariableUsages(program);
        if (usages.Length == 0)
        {
            form.Label("No variables yet. Declare one with: $ name = 0, define name = 0 or persistent name = 0.");
            return false;
        }
        float width = form.width;
        float[] columns = [8, width * 0.34f, width * 0.5f, width * 0.68f, width * 0.84f];
        float height = (usages.Length + 1) * ROW_HEIGHT + 8;
        form.Canvas(height);
        form.Fill(0, 0, width, height, NarrativeForm.SURFACE);
        form.Fill(0, 0, width, ROW_HEIGHT + 4, NarrativeForm.BACKGROUND);
        string[] titles = ["Name", "Type", "Scope", "Default", "References"];
        for (int i = 0; i < titles.Length; i++)
        {
            form.Caption(titles[i], columns[i], 2, 120, ROW_HEIGHT, NarrativeForm.MUTED);
        }
        for (int i = 0; i < usages.Length; i++)
        {
            NarrativeVariable variable = usages[i].variable;
            float y = 4 + (i + 1) * ROW_HEIGHT;
            if (variable.name == view.variable)
            {
                form.Fill(0, y, width, ROW_HEIGHT, NarrativeForm.SELECTION);
            }
            form.Caption(Shorten(variable.name, columns[1] - columns[0]), columns[0], y, columns[1] - columns[0], ROW_HEIGHT, NarrativeForm.TEXT);
            form.Caption(variable.defaultValue.kind.ToString(), columns[1], y, 90, ROW_HEIGHT, NarrativeForm.TYPE);
            form.Caption(
                variable.scope.ToString(),
                columns[2],
                y,
                90,
                ROW_HEIGHT,
                variable.scope == NarrativeVariableScope.Persistent ? NarrativeForm.WARNING : NarrativeForm.METHOD
            );
            form.Caption(Shorten(Literal(variable.defaultValue), columns[4] - columns[3]), columns[3], y, columns[4] - columns[3], ROW_HEIGHT, NarrativeForm.NUMBER);
            form.Caption($"{usages[i].reads} read · {usages[i].writes} write", columns[4], y, width - columns[4], ROW_HEIGHT, NarrativeForm.MUTED);
            if (form.Hit("variable/" + variable.name, 0, y, width, ROW_HEIGHT))
            {
                view.variable = variable.name;
            }
        }
        form.EndCanvas();

        int selected = Array.FindIndex(usages, usage => usage.variable.name == view.variable);
        if (selected < 0)
        {
            form.Label("Select a variable to edit its scope and default value.");
            return false;
        }
        NarrativeVariableUsage current = usages[selected];
        form.Heading("Variable");
        form.Label($"{current.variable.name} · declared in chapter {current.variable.chapter + 1}, line {current.variable.line}");
        int scope = (int)current.variable.scope;
        string literal = Literal(current.variable.defaultValue);
        bool edited = form.Index("Scope", ref scope, ["Save (per save file)", "Persistent (shared by all saves)"]);
        edited |= form.Text("Default", ref literal);
        form.Label(current.references.Length == 0 ? "No references." : "References (chapter:line): " + string.Join(", ", current.references));
        if (!edited || (current.variable.chapter < 0 || current.variable.chapter >= story.chapters.Length) || current.variable.line < 1)
        {
            return false;
        }
        NarrativeChapterSource[] chapters = story.chapters;
        string keyword = scope == (int)NarrativeVariableScope.Persistent ? "persistent" : "define";
        chapters[current.variable.chapter].source = NarrativeScriptEditing.ReplaceLine(
            chapters[current.variable.chapter].source ?? string.Empty,
            current.variable.line,
            $"{keyword} {current.variable.name} = {(literal.Trim().Length == 0 ? "0" : literal.Trim())}"
        );
        story.chapters = chapters;
        return true;
    }

    private static string Literal(NarrativeValue value)
        => value.kind switch
        {
            NarrativeValueKind.Text => "\"" + value.ToString().Replace("\"", "\\\"", StringComparison.Ordinal) + "\"",
            NarrativeValueKind.Boolean => value.isTruthy ? "true" : "false",
            _ => value.ToString()
        };
}
