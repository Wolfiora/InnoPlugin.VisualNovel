using System;
using System.Collections.Generic;
using System.Linq;
using InnoEditor.Assets;
using InnoPlugin.VisualNovel.Narrative;

namespace InnoPlugin.VisualNovel.Narrative.Editor;

/// <summary>
/// Edits story assets: a tabbed workspace page for authors and text commands for the Editor CLI.
/// </summary>
[AssetEditor(typeof(NarrativeStoryAsset))]
public sealed partial class NarrativeStoryEditor : IAssetCommandProvider
{
    private static readonly string[] TABS = ["Script", "Map", "Variables", "Localization", "Debugger"];

    private readonly Dictionary<Guid, View> m_views = [];

    /// <inheritdoc/>
    public AssetEditorPage Edit(AssetEditorFrame context)
    {
        NarrativeStoryAsset story = (NarrativeStoryAsset)context.asset;
        story.chapters ??= [];
        story.locales ??= [];
        story.voices ??= [];
        if (!m_views.TryGetValue(context.assetID, out View? view))
        {
            m_views[context.assetID] = view = new View();
        }
        var form = new NarrativeForm(context);
        NarrativeProgram program = story.Compile();
        NarrativeDiagnostic[] diagnostics = NarrativeValidator.Validate(program);
        view.chapter = Math.Clamp(view.chapter, 0, Math.Max(0, story.chapters.Length - 1));
        bool changed = DrawHeader(form, view, story, diagnostics);
        changed |= view.tab switch
        {
            1 => DrawMap(form, view, program),
            2 => DrawVariables(form, view, story, program),
            3 => DrawLocalization(form, view, story, program),
            4 => DrawDebugger(form, view, story, program),
            _ => DrawScript(form, view, story, program, diagnostics)
        };
        byte[]? replacement = changed && !context.readOnly ? context.Encode(story) : null;
        return new AssetEditorPage(form.items.ToArray(), replacement);
    }

    private static bool DrawHeader(
        NarrativeForm form,
        View view,
        NarrativeStoryAsset story,
        NarrativeDiagnostic[] diagnostics
    ) {
        form.Heading("Story");
        string title = story.title ?? string.Empty;
        bool changed = false;
        if (form.Text("Title", ref title))
        {
            story.title = title;
            changed = true;
        }
        int errors = diagnostics.Count(static value => value.isError);
        int warnings = diagnostics.Length - errors;
        float tab = Math.Min(112, (form.width - 8) / TABS.Length);
        form.Canvas(54);
        form.Fill(0, 0, form.width, 54, NarrativeForm.BACKGROUND);
        for (int i = 0; i < TABS.Length; i++)
        {
            float x = 4 + i * tab;
            bool active = i == view.tab;
            form.Fill(x, 4, tab - 4, 24, active ? NarrativeForm.SURFACE : NarrativeForm.BACKGROUND);
            form.Caption(TABS[i], x + Math.Max(4, (tab - 4 - TABS[i].Length * 6.4f) / 2), 4, tab - 8, 24, active ? NarrativeForm.TEXT : NarrativeForm.MUTED);
            if (form.Hit("tab/" + TABS[i], x, 2, tab - 4, 28))
            {
                view.tab = i;
            }
        }
        form.Fill(0, 30, form.width, 1, NarrativeForm.BORDER);
        form.Fill(4 + view.tab * tab, 28, tab - 4, 2, NarrativeForm.ACCENT);
        form.Caption(
            errors + warnings == 0 ? "No problems" : $"{errors} error(s), {warnings} warning(s)",
            6,
            34,
            form.width - 12,
            18,
            errors > 0 ? NarrativeForm.ERROR : warnings > 0 ? NarrativeForm.WARNING : NarrativeForm.STRING
        );
        form.EndCanvas();
        return changed;
    }

    private static string Shorten(
        string text,
        float width
    ) {
        int limit = Math.Max(4, (int)(width / 6.6f));
        return text.Length <= limit ? text : text[..(limit - 1)] + "…";
    }

    private sealed class View
    {
        internal int tab;
        internal int chapter;
        internal int line = 1;
        internal int template;
        internal int scope;
        internal string node = string.Empty;
        internal string variable = string.Empty;
        internal int locale;
        internal string newLocale = string.Empty;
        internal string lineID = string.Empty;
        internal NarrativeExecutor? executor;
        internal NarrativeDebugger? debugger;
        internal string hash = string.Empty;
    }
}
