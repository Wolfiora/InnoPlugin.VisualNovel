using System;
using System.Collections.Generic;
using System.Globalization;
using InnoEditor.Annotations;
using InnoEngine.Reflection;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// The message history. Choosing an entry announces <see cref="UIItemSelectedEvent"/> so the host can replay voice
/// or jump back.
/// </summary>
[StableTypeID("5f607182-93a4-4b5c-86d7-e8f9a0b1c20e")]
[Icon(IconIDs.UI_DOCUMENT)]
public sealed class BacklogScreen : UIScreen
{
    private const int PAGE_SIZE = 5;
    private const float GAP = 14f;

    private UIBacklogEntry[] m_entries = [];
    private int m_page;

    /// <summary>
    /// Creates a hidden, empty backlog screen.
    /// </summary>
    public BacklogScreen() : base("History") {}

    /// <summary>
    /// Gets the number of pages.
    /// </summary>
    public int pageCount => Math.Max(1, (m_entries.Length + PAGE_SIZE - 1) / PAGE_SIZE);

    /// <summary>
    /// Gets or sets the zero-based page being shown; the last page holds the newest lines.
    /// </summary>
    public int page
    {
        get => m_page;
        set
        {
            int clamped = Math.Clamp(value, 0, pageCount - 1);
            if (clamped == m_page) return;
            m_page = clamped;
            Invalidate();
        }
    }

    /// <summary>
    /// Replaces the history and jumps to the newest page.
    /// </summary>
    /// <param name="entries">
    /// The lines from oldest to newest.
    /// </param>
    public void SetEntries(IReadOnlyList<UIBacklogEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        m_entries = [.. entries];
        m_page = pageCount - 1;
        Invalidate();
    }

    private protected override void BuildContent(
        UIBuildContext context,
        UINode content,
        UINode root
    ) {
        UITheme theme = context.theme;
        float height = (UICanvas.REFERENCE_HEIGHT - CONTENT_TOP - CONTENT_BOTTOM - GAP * (PAGE_SIZE - 1)) / PAGE_SIZE;
        if (m_entries.Length == 0)
        {
            content.Add(
                context.Text(
                    new UIBox(UIAxis.Stretch(), UIAxis.Start(40f, 60f)),
                    "No messages yet.",
                    theme.dialogueSize,
                    theme.textMuted,
                    UITextAlignment.Center
                )
            );
        }
        for (int slot = 0; slot < PAGE_SIZE; slot++)
        {
            int index = m_page * PAGE_SIZE + slot;
            if (index >= m_entries.Length)
            {
                break;
            }
            UIBacklogEntry entry = m_entries[index];
            UINode row = content.Add(
                context.Button(
                    this,
                    "entry:" + index.ToString(CultureInfo.InvariantCulture),
                    new UIBox(UIAxis.Stretch(), UIAxis.Start(slot * (height + GAP), height)),
                    string.Empty
                )
            );
            row.Add(
                context.Text(
                    new UIBox(UIAxis.Start(28f, 280f), UIAxis.Start(18f, 44f)),
                    UIRichText.Escape(entry.speaker),
                    theme.nameSize * 0.9f,
                    theme.accent,
                    bold: true,
                    title: true
                )
            );
            row.Add(
                context.Text(
                    new UIBox(UIAxis.Stretch(320f, 28f), UIAxis.Stretch(18f, 12f)),
                    UIRichText.Parse(entry.text).ToMarkup(),
                    theme.dialogueSize * 0.85f,
                    theme.text
                )
            );
        }
        BuildPager(context, root, m_page, pageCount);
    }

    private protected override void OnContentAction(string key)
    {
        if (key.StartsWith("entry:", StringComparison.Ordinal)
            && int.TryParse(key.AsSpan(6), NumberStyles.None, CultureInfo.InvariantCulture, out int index)
            && index < m_entries.Length
        ) {
            Announce(new UIItemSelectedEvent(this, index, m_entries[index].text));
        }
    }

    private protected override void Turn(int direction) => page += direction;
}

/// <summary>
/// One line of message history.
/// </summary>
/// <param name="speaker">
/// The speaker name; empty for narration.
/// </param>
/// <param name="text">
/// The rich dialogue text.
/// </param>
public sealed record UIBacklogEntry(
    string speaker,
    string text
);
