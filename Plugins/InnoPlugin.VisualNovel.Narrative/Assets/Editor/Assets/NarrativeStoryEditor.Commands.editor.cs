using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using InnoEditor.Assets;
using InnoPlugin.VisualNovel.Narrative;

namespace InnoPlugin.VisualNovel.Narrative.Editor;

public sealed partial class NarrativeStoryEditor
{
    /// <inheritdoc/>
    public IReadOnlyList<AssetCommand> GetCommands(Type assetType)
        => [
            new AssetCommand("get-script", "Print the script text of a chapter.", new AssetCommandParameter("chapter", "integer")),
            new AssetCommand(
                "set-script",
                "Replace the script text of a chapter.",
                new AssetCommandParameter("chapter", "integer"),
                new AssetCommandParameter("source", "text")
            ),
            new AssetCommand(
                "add-chapter",
                "Append a chapter with a name and script text.",
                new AssetCommandParameter("name", "text"),
                new AssetCommandParameter("source", "text")
            ),
            new AssetCommand("remove-chapter", "Remove a chapter.", new AssetCommandParameter("chapter", "integer")),
            new AssetCommand(
                "rename-chapter",
                "Rename a chapter.",
                new AssetCommandParameter("chapter", "integer"),
                new AssetCommandParameter("name", "text")
            ),
            new AssetCommand(
                "insert-line",
                "Insert script text after a one-based line (zero inserts at the top), matching its indentation.",
                new AssetCommandParameter("chapter", "integer"),
                new AssetCommandParameter("line", "integer"),
                new AssetCommandParameter("text", "text")
            ),
            new AssetCommand(
                "replace-line",
                "Replace the content of a one-based line, keeping its indentation.",
                new AssetCommandParameter("chapter", "integer"),
                new AssetCommandParameter("line", "integer"),
                new AssetCommandParameter("text", "text")
            ),
            new AssetCommand(
                "delete-line",
                "Delete a one-based line and the block it opens.",
                new AssetCommandParameter("chapter", "integer"),
                new AssetCommandParameter("line", "integer")
            ),
            new AssetCommand("compile", "Compile the story and print compiler diagnostics with chapter, line and column."),
            new AssetCommand("validate", "Print compiler diagnostics plus undeclared characters, unreachable code and unused variables."),
            new AssetCommand("outline", "Print chapters and labels with their lines."),
            new AssetCommand(
                "graph",
                "Print the narrative map: labels of a chapter (minus one for all chapters), or chapters when scope is 'chapters'.",
                new AssetCommandParameter("scope", "text"),
                new AssetCommandParameter("chapter", "integer")
            ),
            new AssetCommand("variables", "Print variables with type, scope, default and references."),
            new AssetCommand(
                "complete",
                "Print completion proposals at a one-based line and column of a chapter.",
                new AssetCommandParameter("chapter", "integer"),
                new AssetCommandParameter("line", "integer"),
                new AssetCommandParameter("column", "integer")
            ),
            new AssetCommand("highlight", "Print syntax highlighting spans of a chapter.", new AssetCommandParameter("chapter", "integer")),
            new AssetCommand(
                "localization",
                "Print source text, translation and completion statistics of a locale.",
                new AssetCommandParameter("locale", "text")
            ),
            new AssetCommand(
                "set-translation",
                "Set the translation of a line; empty text removes it.",
                new AssetCommandParameter("locale", "text"),
                new AssetCommandParameter("line", "text"),
                new AssetCommandParameter("text", "text")
            ),
            new AssetCommand(
                "set-voice",
                "Bind a voice clip to a line; an empty locale is the default voice and an empty clip removes the binding.",
                new AssetCommandParameter("line", "text"),
                new AssetCommandParameter("locale", "text"),
                new AssetCommandParameter("clip", "text")
            ),
            new AssetCommand(
                "run",
                "Play the story headlessly and print the transcript; choices is a comma-separated list of menu indices.",
                new AssetCommandParameter("choices", "text"),
                new AssetCommandParameter("locale", "text")
            ),
            new AssetCommand(
                "debug",
                "Play to the n-th blocking request and print the debugger state: current instruction, call stack, variables, trace.",
                new AssetCommandParameter("choices", "text"),
                new AssetCommandParameter("requests", "integer")
            )
        ];

    /// <inheritdoc/>
    public AssetCommandResult Execute(
        AssetEditorFrame context,
        string id,
        IReadOnlyDictionary<string, string> input
    ) {
        NarrativeStoryAsset story = (NarrativeStoryAsset)context.asset;
        story.chapters ??= [];
        story.locales ??= [];
        story.voices ??= [];
        string Text(string key) => input.TryGetValue(key, out string? value) ? value ?? string.Empty : string.Empty;
        int Integer(
            string key,
            int fallback = 0
        ) => int.TryParse(Text(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : fallback;
        int Chapter()
        {
            int index = Integer("chapter");
            return (index >= 0 && index < story.chapters.Length)
                ? index
                : throw new ArgumentException($"Chapter {index} does not exist; the story has {story.chapters.Length} chapter(s).");
        }
        int[] Choices() => Text("choices")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(static value => int.Parse(value, CultureInfo.InvariantCulture))
            .ToArray();
        AssetCommandResult Changed(string output) => new(output, context.Encode(story));
        AssetCommandResult Rewrite(Func<string, string> edit)
        {
            int chapter = Chapter();
            NarrativeChapterSource[] chapters = story.chapters;
            chapters[chapter].source = edit(chapters[chapter].source ?? string.Empty);
            story.chapters = chapters;
            return Changed(NarrativeReport.DescribeDiagnostics(story.Compile().diagnostics));
        }

        switch (id)
        {
            case "get-script":
                return new AssetCommandResult(story.chapters[Chapter()].source ?? string.Empty);
            case "set-script":
                return Rewrite(_ => Text("source"));
            case "insert-line":
                return Rewrite(source => NarrativeScriptEditing.InsertLine(source, Integer("line"), Text("text")));
            case "replace-line":
                return Rewrite(source => NarrativeScriptEditing.ReplaceLine(source, Integer("line"), Text("text")));
            case "delete-line":
                return Rewrite(source => NarrativeScriptEditing.DeleteLine(source, Integer("line")));
            case "add-chapter":
            {
                string name = Text("name").Length == 0 ? $"Chapter {story.chapters.Length + 1}" : Text("name");
                story.chapters = [.. story.chapters, new NarrativeChapterSource { id = CreateChapterID(story), name = name, source = Text("source") }];
                return Changed($"chapter {story.chapters.Length - 1} {name}\n");
            }
            case "remove-chapter":
            {
                int chapter = Chapter();
                story.chapters = story.chapters.Where((_, index) => index != chapter).ToArray();
                return Changed($"{story.chapters.Length} chapter(s)\n");
            }
            case "rename-chapter":
            {
                int chapter = Chapter();
                NarrativeChapterSource[] chapters = story.chapters;
                chapters[chapter].name = Text("name");
                story.chapters = chapters;
                return Changed($"chapter {chapter} {Text("name")}\n");
            }
            case "set-translation":
                SetTranslation(story, Text("locale"), Text("line"), Text("text"));
                return Changed(NarrativeReport.DescribeLocalization(story.Compile(), story.CreateLocalization(), Text("locale")).Split('\n')[^2] + "\n");
            case "set-voice":
                SetVoice(story, Text("line"), Text("locale"), Text("clip"));
                return Changed($"{story.voices.Length} voice binding(s)\n");
        }

        NarrativeProgram program = story.Compile();
        switch (id)
        {
            case "compile":
                return new AssetCommandResult(NarrativeReport.DescribeDiagnostics(program.diagnostics));
            case "validate":
                return new AssetCommandResult(NarrativeReport.DescribeDiagnostics(NarrativeValidator.Validate(program)));
            case "outline":
                return new AssetCommandResult(NarrativeReport.DescribeOutline(program));
            case "graph":
                return new AssetCommandResult(
                    NarrativeReport.DescribeGraph(
                        Text("scope") == "chapters" ? NarrativeGraph.BuildChapters(program) : NarrativeGraph.BuildLabels(program, Integer("chapter", -1))
                    )
                );
            case "variables":
                return new AssetCommandResult(NarrativeReport.DescribeVariables(program));
            case "complete":
            {
                string source = story.chapters[Chapter()].source ?? string.Empty;
                int offset = NarrativeScriptAnalysis.GetOffset(source, Integer("line", 1), Integer("column", 1));
                return new AssetCommandResult(
                    string.Concat(NarrativeScriptAnalysis.Complete(program, source, offset).Select(static item => $"{item.label}\t{item.description}\n"))
                );
            }
            case "highlight":
            {
                string source = story.chapters[Chapter()].source ?? string.Empty;
                var builder = new StringBuilder();
                foreach (NarrativeSpan span in NarrativeScriptAnalysis.Highlight(source))
                {
                    builder.Append(span.offset).Append('\t').Append(span.length).Append('\t').Append(span.style).Append('\t')
                        .Append(source.AsSpan(span.offset, span.length)).Append('\n');
                }
                return new AssetCommandResult(builder.ToString());
            }
            case "localization":
                return new AssetCommandResult(NarrativeReport.DescribeLocalization(program, story.CreateLocalization(), Text("locale")));
            case "run":
            {
                var executor = new NarrativeExecutor(program, story.CreateLocalization()) { locale = Text("locale") };
                return new AssetCommandResult(NarrativeReport.Play(executor, Choices()));
            }
            case "debug":
            {
                var executor = new NarrativeExecutor(program, story.CreateLocalization());
                using var debugger = new NarrativeDebugger(executor);
                int[] choices = Choices();
                int menu = 0;
                NarrativeRequest? request = executor.Start();
                for (int i = 1; request is not null && i < Math.Max(1, Integer("requests", 1)); i++)
                {
                    request = request.kind != NarrativeRequestKind.Menu ? executor.Advance()
                        : menu < choices.Length ? executor.Choose(choices[menu++]) : executor.ChooseDefault();
                }
                return new AssetCommandResult(debugger.Describe(20));
            }
            default:
                throw new ArgumentException($"Unknown story command '{id}'.", nameof(id));
        }
    }

    private static string CreateChapterID(NarrativeStoryAsset story)
    {
        int number = story.chapters.Length + 1;
        while (story.chapters.Any(chapter => chapter.id == $"chapter_{number}"))
        {
            number++;
        }
        return $"chapter_{number}";
    }

    private static void SetTranslation(
        NarrativeStoryAsset story,
        string locale,
        string lineID,
        string text
    ) {
        if (string.IsNullOrWhiteSpace(locale) || string.IsNullOrWhiteSpace(lineID))
        {
            throw new ArgumentException("A locale and a line identity are required.");
        }
        NarrativeLocalization localization = story.CreateLocalization();
        localization.SetTranslation(locale, lineID, text);
        story.locales = localization.locales.Select(localization.GetTable).ToArray();
    }

    private static void SetVoice(
        NarrativeStoryAsset story,
        string lineID,
        string locale,
        string clip
    ) {
        if (string.IsNullOrWhiteSpace(lineID))
        {
            throw new ArgumentException("A line identity is required.");
        }
        NarrativeLocalization localization = story.CreateLocalization();
        localization.SetVoice(new NarrativeVoiceBinding { lineID = lineID, locale = locale, clip = clip });
        story.voices = localization.GetVoices();
    }
}
