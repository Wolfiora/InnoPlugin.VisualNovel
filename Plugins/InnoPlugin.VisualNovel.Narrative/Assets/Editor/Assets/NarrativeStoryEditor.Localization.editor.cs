using System;
using System.Linq;
using InnoPlugin.VisualNovel.Narrative;

namespace InnoPlugin.VisualNovel.Narrative.Editor;

public sealed partial class NarrativeStoryEditor
{
    private static bool DrawLocalization(
        NarrativeForm form,
        View view,
        NarrativeStoryAsset story,
        NarrativeProgram program
    ) {
        bool changed = false;
        NarrativeLocalization localization = story.CreateLocalization();
        string[] locales = localization.locales.ToArray();
        form.Heading("Localization");
        string source = story.sourceLocale ?? string.Empty;
        if (form.Text("Source Locale", ref source))
        {
            story.sourceLocale = source;
            changed = true;
        }
        form.Text("New Locale", ref view.newLocale);
        if (form.Button("Add Locale", !form.readOnly && view.newLocale.Trim().Length > 0 && !locales.Contains(view.newLocale.Trim())))
        {
            story.locales = [.. story.locales, new NarrativeLocaleTable { locale = view.newLocale.Trim(), entries = [] }];
            view.locale = Array.IndexOf(story.locales.Select(static table => table.locale).Order(StringComparer.OrdinalIgnoreCase).ToArray(), view.newLocale.Trim());
            view.newLocale = string.Empty;
            return true;
        }
        if (locales.Length == 0)
        {
            form.Label("Add a locale code such as ja or zh-Hant to start translating. Lines keep stable IDs, so translations survive script edits.");
            return changed;
        }
        view.locale = Math.Clamp(view.locale, 0, locales.Length - 1);
        form.Index("Locale", ref view.locale, locales);
        string locale = locales[view.locale];
        NarrativeLocaleStatistics statistics = localization.GetStatistics(program, locale);

        float width = form.width;
        float half = (width - 100) / 2;
        float height = (program.lines.Count + 1) * ROW_HEIGHT + 34;
        form.Canvas(height);
        form.Fill(0, 0, width, height, NarrativeForm.SURFACE);
        form.Caption($"{statistics.translated} / {statistics.total} translated · {statistics.percent:0.0}% · {statistics.stale} stale", 8, 2, width - 16, 18, NarrativeForm.TEXT);
        form.Fill(8, 22, width - 16, 4, NarrativeForm.BORDER);
        form.Fill(8, 22, (width - 16) * (float)(statistics.percent / 100), 4, NarrativeForm.STRING);
        form.Caption("Speaker", 8, 30, 90, ROW_HEIGHT, NarrativeForm.MUTED);
        form.Caption($"Source ({story.sourceLocale})", 100, 30, half, ROW_HEIGHT, NarrativeForm.MUTED);
        form.Caption($"Translation ({locale})", 100 + half, 30, half, ROW_HEIGHT, NarrativeForm.MUTED);
        for (int i = 0; i < program.lines.Count; i++)
        {
            NarrativeLine line = program.lines[i];
            float y = 30 + (i + 1) * ROW_HEIGHT;
            if (line.lineID == view.lineID)
            {
                form.Fill(0, y, width, ROW_HEIGHT, NarrativeForm.SELECTION);
            }
            string translation = localization.Translate(locale, line.lineID, string.Empty);
            form.Caption(
                Shorten(line.kind == NarrativeStatementKind.Say ? (line.speaker.Length == 0 ? "narration" : line.speaker) : line.kind.ToString().ToLowerInvariant(), 88),
                8,
                y,
                88,
                ROW_HEIGHT,
                NarrativeForm.TYPE
            );
            form.Caption(Shorten(line.text, half - 8), 100, y, half - 6, ROW_HEIGHT, NarrativeForm.TEXT);
            form.Caption(
                translation.Length == 0 ? "missing" : Shorten(translation, half - 8),
                100 + half,
                y,
                half - 6,
                ROW_HEIGHT,
                translation.Length == 0 ? NarrativeForm.WARNING : NarrativeForm.STRING
            );
            if (form.Hit("translation/" + line.lineID, 0, y, width, ROW_HEIGHT))
            {
                view.lineID = line.lineID;
            }
        }
        form.EndCanvas();

        int selected = -1;
        for (int i = 0; i < program.lines.Count; i++)
        {
            if (program.lines[i].lineID == view.lineID)
            {
                selected = i;
            }
        }
        if (selected < 0)
        {
            form.Label("Select a line to translate it or bind a voice clip.");
            return changed;
        }
        NarrativeLine current = program.lines[selected];
        form.Heading("Line");
        form.Label($"ID {current.lineID} · chapter {current.chapter + 1}, line {current.line}");
        form.Label("Source: " + current.text);
        string text = localization.Translate(locale, current.lineID, string.Empty);
        if (form.Text("Translation", ref text))
        {
            SetTranslation(story, locale, current.lineID, text);
            changed = true;
        }
        string voice = localization.ResolveVoice(string.Empty, current.lineID);
        if (form.Text("Voice Clip", ref voice))
        {
            SetVoice(story, current.lineID, string.Empty, voice);
            changed = true;
        }
        string localized = localization.GetVoices().FirstOrDefault(binding => binding.locale == locale && binding.lineID == current.lineID).clip ?? string.Empty;
        if (form.Text($"Voice Clip ({locale})", ref localized))
        {
            SetVoice(story, current.lineID, locale, localized);
            changed = true;
        }
        return changed;
    }
}
