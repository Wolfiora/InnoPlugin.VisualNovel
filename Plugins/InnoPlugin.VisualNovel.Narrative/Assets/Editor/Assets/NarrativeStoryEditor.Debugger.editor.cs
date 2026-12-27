using System;
using System.Linq;
using InnoPlugin.VisualNovel.Narrative;

namespace InnoPlugin.VisualNovel.Narrative.Editor;

public sealed partial class NarrativeStoryEditor
{
    private static bool DrawDebugger(
        NarrativeForm form,
        View view,
        NarrativeStoryAsset story,
        NarrativeProgram program
    ) {
        form.Heading("Debugger");
        if (program.hasErrors)
        {
            view.executor = null;
            form.Label("Fix the script errors to run the story.");
            return false;
        }
        if (view.executor is null || view.hash != program.hash)
        {
            view.debugger?.Dispose();
            view.executor = new NarrativeExecutor(program, story.CreateLocalization());
            view.debugger = new NarrativeDebugger(view.executor);
            view.hash = program.hash;
            view.executor.Start();
        }
        NarrativeExecutor executor = view.executor;
        NarrativeDebugger debugger = view.debugger!;
        string[] locales = ["Source", .. executor.localization.locales];
        int locale = Math.Max(0, Array.IndexOf(locales, executor.locale));
        if (form.Index("Locale", ref locale, locales))
        {
            executor.locale = locale == 0 ? string.Empty : locales[locale];
        }

        NarrativeRequest? pending = executor.pending;
        float width = form.width;
        int choices = pending?.kind == NarrativeRequestKind.Menu ? pending.choices.Count : 0;
        float height = 150 + choices * 30;
        form.Canvas(height);
        form.Fill(0, 0, width, height, NarrativeForm.SURFACE);
        string[] actions = ["Restart", "Advance", "Step", "Rollback"];
        bool[] enabled =
        [
            true,
            executor.state == NarrativeExecutionState.WaitingForAdvance,
            executor.state is NarrativeExecutionState.WaitingForAdvance or NarrativeExecutionState.Running,
            executor.canRollback
        ];
        int action = -1;
        for (int i = 0; i < actions.Length; i++)
        {
            if (form.CanvasButton("debug/" + actions[i], actions[i], 6 + i * 88, 6, 82, 24, enabled[i] ? NarrativeForm.ACCENT : NarrativeForm.BORDER, enabled[i]))
            {
                action = i;
            }
        }
        string scene = executor.stage.Where(static entry => entry.kind == NarrativeRequestKind.Scene).Select(static entry => entry.target).LastOrDefault() ?? "none";
        string shown = string.Join(", ", executor.stage.Where(static entry => entry.kind == NarrativeRequestKind.Show).Select(static entry => $"{entry.target} ({entry.variant})"));
        string audio = string.Join(", ", executor.stage.Where(static entry => entry.kind == NarrativeRequestKind.PlayAudio).Select(static entry => $"{entry.target}: {entry.variant}"));
        form.Caption($"Scene: {scene}", 8, 36, width - 16, 18, NarrativeForm.MUTED);
        form.Caption($"On stage: {(shown.Length == 0 ? "nobody" : shown)}", 8, 54, width - 16, 18, NarrativeForm.MUTED);
        form.Caption($"Audio: {(audio.Length == 0 ? "silent" : audio)}", 8, 72, width - 16, 18, NarrativeForm.MUTED);
        form.Fill(6, 94, width - 12, 50 + choices * 30, NarrativeForm.BACKGROUND);
        form.Outline(6, 94, width - 12, 50 + choices * 30, NarrativeForm.BORDER);
        int chosen = -1;
        if (pending is null)
        {
            form.Caption(executor.state == NarrativeExecutionState.Finished ? "The story finished." : "Running.", 14, 100, width - 28, 18, NarrativeForm.TEXT);
        }
        else if (pending.kind == NarrativeRequestKind.Menu)
        {
            form.Caption(pending.text.Length == 0 ? "Choose:" : NarrativeText.Strip(pending.text), 14, 100, width - 28, 18, NarrativeForm.WARNING);
            foreach (NarrativeRequestChoice choice in pending.choices)
            {
                if (form.CanvasButton(
                    "debug/choice/" + choice.index,
                    NarrativeText.Strip(choice.text) + (choice.isDefault ? "  (default)" : string.Empty),
                    14,
                    124 + choice.index * 30,
                    width - 28,
                    26,
                    NarrativeForm.WARNING,
                    choice.isEnabled
                )) {
                    chosen = choice.index;
                }
            }
        }
        else
        {
            form.Caption(
                pending.kind == NarrativeRequestKind.Dialogue ? (pending.speakerName.Length == 0 ? "Narration" : pending.speakerName) : pending.kind.ToString(),
                14,
                100,
                width - 28,
                18,
                NarrativeForm.TYPE
            );
            form.Caption(
                pending.kind == NarrativeRequestKind.Dialogue ? Shorten(NarrativeText.Strip(pending.text), width - 30) : $"{pending.target} {pending.variant}",
                14,
                120,
                width - 28,
                18,
                NarrativeForm.TEXT
            );
        }
        form.EndCanvas();

        form.Heading("Execution");
        NarrativeInstruction? current = debugger.currentInstruction;
        form.Label($"State: {executor.state}");
        form.Label(current is null ? "Current: none" : $"Current: #{current.index} {current.fragment}, chapter {current.chapter + 1} line {current.line} · {current.summary}");
        string[] frames = debugger.DescribeCallStack();
        form.Label("Call stack: " + (frames.Length == 0 ? "empty" : string.Join("  >  ", frames)));
        form.Heading("Watch");
        foreach (NarrativeVariableValue value in debugger.Watch())
        {
            form.Label($"{value.name} = {Literal(value.value)}");
        }
        form.Heading("Trace");
        foreach (NarrativeTraceEntry entry in debugger.trace.Skip(Math.Max(0, debugger.trace.Count - 10)))
        {
            form.Label($"#{entry.instruction} {entry.fragment}:{entry.line}  {entry.summary}");
        }

        if (chosen >= 0)
        {
            executor.Choose(chosen);
        }
        switch (action)
        {
            case 0:
                debugger.Clear();
                executor.Start();
                break;
            case 1:
                executor.Advance();
                break;
            case 2:
                executor.Step();
                break;
            case 3:
                executor.Rollback();
                break;
        }
        return false;
    }
}
