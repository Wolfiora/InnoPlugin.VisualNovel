using System.Linq;
using InnoEditor.PlayMode;
using InnoPlugin.VisualNovel.Narrative;

namespace InnoPlugin.VisualNovel.Narrative.Editor;

/// <summary>
/// Verifies the core Narrative contracts: compilation, branching, save and restore, and localization.
/// </summary>
public sealed class NarrativeStoryTests
{
    /// <summary>
    /// The sample story compiles and validates without problems.
    /// </summary>
    /// <param name="context">The test context.</param>
    [EditorTest]
    public void SampleStoryCompilesCleanly(EditorTestContext context)
    {
        NarrativeProgram program = NarrativeCompiler.Compile(NarrativeSampleStory.SOURCE);
        NarrativeDiagnostic[] findings = NarrativeValidator.Validate(program);
        context.assert.True(findings.Length == 0, findings.Length == 0 ? string.Empty : findings[0].ToString());
        context.assert.True(program.FindLabel("good_ending") is not null, "The good ending label is missing.");
        context.assert.True(program.FindLabel("normal_ending") is not null, "The normal ending label is missing.");
    }

    /// <summary>
    /// The four choice combinations reach the expected scores and endings.
    /// </summary>
    /// <param name="context">The test context.</param>
    [EditorTest]
    public void ChoiceRoutesReachExpectedEndings(EditorTestContext context)
    {
        NarrativeProgram program = NarrativeCompiler.Compile(NarrativeSampleStory.SOURCE);
        (int first, int second, double score, string ending)[] routes =
        [
            (0, 0, 4, "Good Ending"),
            (0, 1, 3, "Good Ending"),
            (1, 0, 1, "Normal Ending"),
            (1, 1, 0, "Normal Ending")
        ];
        foreach ((int first, int second, double score, string ending) in routes)
        {
            var executor = new NarrativeExecutor(program);
            string last = string.Empty;
            int menu = 0;
            NarrativeRequest? request = executor.Start();
            while (request is not null)
            {
                if (request.kind == NarrativeRequestKind.Menu)
                {
                    request = executor.Choose(menu++ == 0 ? first : second);
                }
                else
                {
                    last = request.text;
                    request = executor.Advance();
                }
            }
            context.assert.True(executor.state == NarrativeExecutionState.Finished, "The story did not finish.");
            context.assert.True(
                executor.variables.Get("affection").AsNumber() == score,
                $"Route {first},{second} scored {executor.variables.Get("affection")} instead of {score}."
            );
            context.assert.True(last.Contains(ending), $"Route {first},{second} ended with '{last}'.");
        }
    }

    /// <summary>
    /// A snapshot taken at a menu restores variables, stage and backlog in a new executor, which then continues.
    /// </summary>
    /// <param name="context">The test context.</param>
    [EditorTest]
    public void SnapshotRestoresInTheMiddleOfAMenu(EditorTestContext context)
    {
        NarrativeProgram program = NarrativeCompiler.Compile(NarrativeSampleStory.SOURCE);
        var source = new NarrativeExecutor(program);
        NarrativeRequest? request = source.Start();
        while (request!.kind != NarrativeRequestKind.Menu)
        {
            request = source.Advance();
        }
        request = source.Choose(0);
        while (request!.kind != NarrativeRequestKind.Menu)
        {
            request = source.Advance();
        }
        NarrativeSnapshot snapshot = source.CaptureSnapshot();

        var restored = new NarrativeExecutor(program);
        NarrativeRequest? pending = restored.Restore(snapshot);
        context.assert.True(pending is { kind: NarrativeRequestKind.Menu }, "The restored executor is not waiting at the menu.");
        context.assert.True(pending!.lineID == request.lineID, "The restored menu is a different menu.");
        context.assert.True(restored.variables.Get("affection").AsNumber() == 2, "The score was not restored.");
        context.assert.True(restored.backlog.Count == source.backlog.Count, "The backlog was not restored.");
        context.assert.True(
            restored.stage.Any(static entry => entry.kind == NarrativeRequestKind.Scene && entry.target == "club_room_dusk"),
            "The scene was not restored."
        );
        restored.Choose(1);
        context.assert.True(restored.variables.Get("affection").AsNumber() == 3, "The restored executor did not continue.");
        restored.Rollback();
        context.assert.True(
            restored.state == NarrativeExecutionState.WaitingForChoice && restored.variables.Get("affection").AsNumber() == 2,
            "Rollback did not return to the menu."
        );
    }

    /// <summary>
    /// Switching the locale at runtime re-emits the pending line translated, and statistics report completion.
    /// </summary>
    /// <param name="context">The test context.</param>
    [EditorTest]
    public void LocaleSwitchesAtRuntime(EditorTestContext context)
    {
        NarrativeProgram program = NarrativeCompiler.Compile(NarrativeSampleStory.SOURCE);
        var localization = new NarrativeLocalization();
        var executor = new NarrativeExecutor(program, localization);
        NarrativeRequest first = executor.Start()!;
        localization.SetTranslation("ja", first.lineID, "Translated opening.");
        string emitted = string.Empty;
        executor.requested += request => emitted = request.text;
        executor.locale = "ja";
        context.assert.True(emitted == "Translated opening.", $"The translated line was not emitted: '{emitted}'.");
        context.assert.True(executor.pending!.text == "Translated opening.", "The pending request was not translated.");
        executor.locale = string.Empty;
        context.assert.True(executor.pending!.text == first.text, "Switching back did not restore the source text.");
        NarrativeLocaleStatistics statistics = localization.GetStatistics(program, "ja");
        context.assert.True(statistics.translated == 1 && statistics.total == program.lines.Count, "The completion statistics are wrong.");
    }

    /// <summary>
    /// Diagnostics carry line and column, and extension commands compile only when registered.
    /// </summary>
    /// <param name="context">The test context.</param>
    [EditorTest]
    public void DiagnosticsAndExtensionCommands(EditorTestContext context)
    {
        NarrativeProgram broken = NarrativeCompiler.Compile("\"Hello.\"\n    jump nowhere\n");
        context.assert.True(broken.hasErrors, "A missing label must be an error.");
        NarrativeProgram unknown = NarrativeCompiler.Compile("jump nowhere\n");
        NarrativeDiagnostic error = unknown.diagnostics.First(static value => value.isError);
        context.assert.True(error.line == 1 && error.column >= 1, "The diagnostic has no position.");

        var registry = new NarrativeCommandRegistry();
        registry.Register(
            new NarrativeCommandDefinition(
                "test.shake",
                "Shake",
                "Shakes the screen.",
                false,
                new NarrativeCommandParameter("strength", NarrativeValueKind.Number, true)
            )
        );
        NarrativeProgram program = NarrativeCompiler.Compile("$ power = 3\n@test.shake strength=(power * 2)\n\"Done.\"\n", registry);
        context.assert.True(!program.hasErrors, program.diagnostics.FirstOrDefault().message ?? "Extension command failed to compile.");
        var executor = new NarrativeExecutor(program, null, registry);
        double strength = 0;
        executor.requested += request =>
        {
            if (request.kind == NarrativeRequestKind.Extension)
            {
                strength = request.GetNumber("strength");
            }
        };
        executor.Start();
        context.assert.True(strength == 6, $"The extension parameter evaluated to {strength}.");
    }

    /// <summary>
    /// The executor runs unchanged inside Play Mode while the scene steps.
    /// </summary>
    /// <param name="context">The test context.</param>
    [PlayTest(randomSeed = 7)]
    public void ExecutorRunsDuringPlay(PlayTestContext context)
    {
        var executor = new NarrativeExecutor(NarrativeCompiler.Compile(NarrativeSampleStory.SOURCE));
        NarrativeRequest? request = executor.Start();
        while (request is not null)
        {
            context.Step();
            request = request.kind == NarrativeRequestKind.Menu ? executor.ChooseDefault() : executor.Advance();
        }
        context.assert.True(executor.state == NarrativeExecutionState.Finished, "The story did not finish during play.");
        context.assert.True(executor.variables.Get("affection").AsNumber() == 4, "The default route must score 4.");
    }
}
