using System;
using System.Collections.Generic;
using System.Linq;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Holds translation and voice tables keyed by stable line identity and resolves them for a locale.
/// </summary>
public sealed class NarrativeLocalization
{
    private readonly Dictionary<string, Dictionary<string, string>> m_tables = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Dictionary<string, string>> m_voices = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets the locales that have a translation table, in stable order.
    /// </summary>
    public IReadOnlyList<string> locales => m_tables.Keys.OrderBy(static value => value, StringComparer.OrdinalIgnoreCase).ToArray();

    /// <summary>
    /// Adds or replaces the translations of a locale.
    /// </summary>
    /// <param name="table">The locale table.</param>
    public void SetTable(NarrativeLocaleTable table)
    {
        var entries = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (NarrativeTranslation entry in table.entries ?? [])
        {
            if (!string.IsNullOrEmpty(entry.lineID))
            {
                entries[entry.lineID] = entry.text ?? string.Empty;
            }
        }
        m_tables[table.locale ?? string.Empty] = entries;
    }

    /// <summary>
    /// Sets one translation, creating the locale table when needed.
    /// </summary>
    /// <param name="locale">The locale code.</param>
    /// <param name="lineID">The stable line identity.</param>
    /// <param name="text">The translated text; empty text removes the translation.</param>
    public void SetTranslation(
        string locale,
        string lineID,
        string text
    ) {
        if (!m_tables.TryGetValue(locale, out Dictionary<string, string>? entries))
        {
            entries = new Dictionary<string, string>(StringComparer.Ordinal);
            m_tables.Add(locale, entries);
        }
        if (string.IsNullOrEmpty(text))
        {
            entries.Remove(lineID);
        }
        else
        {
            entries[lineID] = text;
        }
    }

    /// <summary>
    /// Captures the translations of a locale in stable order.
    /// </summary>
    /// <param name="locale">The locale code.</param>
    /// <returns>The locale table; empty when the locale is unknown.</returns>
    public NarrativeLocaleTable GetTable(string locale)
        => new()
        {
            locale = locale,
            entries = m_tables.TryGetValue(locale ?? string.Empty, out Dictionary<string, string>? entries)
                ? entries.OrderBy(static pair => pair.Key, StringComparer.Ordinal)
                    .Select(static pair => new NarrativeTranslation { lineID = pair.Key, text = pair.Value })
                    .ToArray()
                : []
        };

    /// <summary>
    /// Resolves the displayed text of a line.
    /// </summary>
    /// <param name="locale">The locale code; empty text selects the source language.</param>
    /// <param name="lineID">The stable line identity.</param>
    /// <param name="source">The source text used when no translation exists.</param>
    /// <returns>The translation, or the source text.</returns>
    public string Translate(
        string locale,
        string lineID,
        string source
    ) => !string.IsNullOrEmpty(locale)
         && m_tables.TryGetValue(locale, out Dictionary<string, string>? entries)
         && entries.TryGetValue(lineID, out string? text)
         && text.Length > 0
        ? text
        : source;

    /// <summary>
    /// Binds a voice clip to a line.
    /// </summary>
    /// <param name="binding">The binding; an empty clip removes it.</param>
    public void SetVoice(NarrativeVoiceBinding binding)
    {
        string locale = binding.locale ?? string.Empty;
        if (!m_voices.TryGetValue(locale, out Dictionary<string, string>? entries))
        {
            entries = new Dictionary<string, string>(StringComparer.Ordinal);
            m_voices.Add(locale, entries);
        }
        if (string.IsNullOrEmpty(binding.clip))
        {
            entries.Remove(binding.lineID ?? string.Empty);
        }
        else
        {
            entries[binding.lineID ?? string.Empty] = binding.clip;
        }
    }

    /// <summary>
    /// Resolves the voice clip of a line, falling back to the default voice.
    /// </summary>
    /// <param name="locale">The voice locale; empty text selects the default voice.</param>
    /// <param name="lineID">The stable line identity.</param>
    /// <returns>The clip reference, or empty text when the line has no voice.</returns>
    public string ResolveVoice(
        string locale,
        string lineID
    ) {
        if (m_voices.TryGetValue(locale ?? string.Empty, out Dictionary<string, string>? entries) && entries.TryGetValue(lineID, out string? clip))
        {
            return clip;
        }
        return m_voices.TryGetValue(string.Empty, out entries) && entries.TryGetValue(lineID, out clip) ? clip : string.Empty;
    }

    /// <summary>
    /// Captures every voice binding in stable order.
    /// </summary>
    /// <returns>The bindings.</returns>
    public NarrativeVoiceBinding[] GetVoices()
        => m_voices
            .SelectMany(static table => table.Value.Select(pair => new NarrativeVoiceBinding { locale = table.Key, lineID = pair.Key, clip = pair.Value }))
            .OrderBy(static value => value.locale, StringComparer.OrdinalIgnoreCase)
            .ThenBy(static value => value.lineID, StringComparer.Ordinal)
            .ToArray();

    /// <summary>
    /// Measures how complete a locale is for a program.
    /// </summary>
    /// <param name="program">The compiled story.</param>
    /// <param name="locale">The locale code.</param>
    /// <returns>The completion statistics.</returns>
    public NarrativeLocaleStatistics GetStatistics(
        NarrativeProgram program,
        string locale
    ) {
        ArgumentNullException.ThrowIfNull(program);
        m_tables.TryGetValue(locale ?? string.Empty, out Dictionary<string, string>? entries);
        var known = new HashSet<string>(program.lines.Select(static line => line.lineID), StringComparer.Ordinal);
        return new NarrativeLocaleStatistics
        {
            locale = locale ?? string.Empty,
            total = known.Count,
            translated = entries is null ? 0 : known.Count(id => entries.TryGetValue(id, out string? text) && text.Length > 0),
            stale = entries is null ? 0 : entries.Keys.Count(id => !known.Contains(id))
        };
    }
}
