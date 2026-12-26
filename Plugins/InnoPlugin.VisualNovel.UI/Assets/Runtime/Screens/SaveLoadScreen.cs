using System;
using System.Collections.Generic;
using System.Globalization;
using InnoEditor.Annotations;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// A paged grid of save slots with thumbnail, chapter and date. Choosing a slot announces
/// <see cref="UIItemSelectedEvent"/> whose label is <c>save</c> or <c>load</c>.
/// </summary>
[StableTypeID("4e5f6071-8293-4a4b-b5c6-d7e8f9a0b10d")]
[Icon(IconIDs.UI_DOCUMENT)]
public sealed class SaveLoadScreen : UIScreen
{
    private const int COLUMNS = 3;
    private const int ROWS = 2;
    private const float GAP = 28f;

    private UISaveSlot?[] m_slots = new UISaveSlot?[18];
    private UISaveLoadMode m_mode;
    private int m_page;

    /// <summary>
    /// Creates a hidden save screen with eighteen empty slots.
    /// </summary>
    public SaveLoadScreen() : base("Save") {}

    /// <summary>
    /// Gets or sets <see cref="mode"/> by name; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [Header("Slots", "Bind slot data at runtime with SetSlots().")]
    [InspectorName("Mode")]
    public string modeName
    {
        get => mode.ToString();
        set
        {
            if (Enum.TryParse(value, true, out UISaveLoadMode parsed))
            {
                mode = parsed;
            }
        }
    }

    /// <summary>
    /// Gets or sets whether slots are written or read; this also selects the default heading.
    /// </summary>
    public UISaveLoadMode mode
    {
        get => m_mode;
        set
        {
            m_mode = value;
            heading = value == UISaveLoadMode.Save ? "Save" : "Load";
        }
    }

    /// <summary>
    /// Gets or sets the zero-based page being shown.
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
    /// Gets the number of pages.
    /// </summary>
    public int pageCount => Math.Max(1, (m_slots.Length + COLUMNS * ROWS - 1) / (COLUMNS * ROWS));

    /// <summary>
    /// Replaces the slot data; null entries are drawn as empty slots.
    /// </summary>
    /// <param name="slots">
    /// One entry per slot in slot order.
    /// </param>
    public void SetSlots(IReadOnlyList<UISaveSlot?> slots)
    {
        ArgumentNullException.ThrowIfNull(slots);
        m_slots = [.. slots];
        m_page = Math.Clamp(m_page, 0, pageCount - 1);
        Invalidate();
    }

    private protected override void BuildContent(
        UIBuildContext context,
        UINode content,
        UINode root
    ) {
        UITheme theme = context.theme;
        float width = (UICanvas.REFERENCE_WIDTH - MARGIN * 2f - GAP * (COLUMNS - 1)) / COLUMNS;
        float height = (UICanvas.REFERENCE_HEIGHT - CONTENT_TOP - CONTENT_BOTTOM - GAP * (ROWS - 1)) / ROWS;
        for (int slot = 0; slot < COLUMNS * ROWS; slot++)
        {
            int index = m_page * COLUMNS * ROWS + slot;
            if (index >= m_slots.Length)
            {
                break;
            }
            UISaveSlot? data = m_slots[index];
            bool empty = data is null;
            UINode card = content.Add(
                context.Button(
                    this,
                    "slot:" + index.ToString(CultureInfo.InvariantCulture),
                    UIBox.TopLeft(slot % COLUMNS * (width + GAP), slot / COLUMNS * (height + GAP), width, height),
                    string.Empty,
                    enabled: !empty || m_mode == UISaveLoadMode.Save
                )
            );
            float pictureHeight = height - 138f;
            UINode thumbnail = card.Add(
                context.Panel(new UIBox(UIAxis.Stretch(16f, 16f), UIAxis.Start(16f, pictureHeight)), theme.surface, radius: theme.cornerRadius * 0.6f)
            );
            if (data is not null && context.canvas.HasImage(data.imageKey))
            {
                thumbnail.content = UIImage.Markup(data.imageKey, Color.WHITE);
            }
            float top = pictureHeight + 26f;
            card.Add(
                context.Text(
                    new UIBox(UIAxis.Start(22f, 120f), UIAxis.Start(top, 34f)),
                    "No. " + (index + 1).ToString("00", CultureInfo.InvariantCulture),
                    theme.controlSize * 0.8f,
                    theme.accent,
                    bold: true,
                    singleLine: true
                )
            );
            card.Add(
                context.Text(
                    new UIBox(UIAxis.Stretch(150f, 22f), UIAxis.Start(top, 34f)),
                    empty ? string.Empty : UIRichText.Escape(data!.date),
                    theme.controlSize * 0.72f,
                    theme.textMuted,
                    UITextAlignment.Right,
                    singleLine: true
                )
            );
            card.Add(
                context.Text(
                    new UIBox(UIAxis.Stretch(22f, 22f), UIAxis.Start(top + 34f, 38f)),
                    empty ? "Empty" : UIRichText.Escape(data!.title),
                    theme.controlSize * 0.9f,
                    empty ? theme.textMuted : theme.text,
                    bold: !empty,
                    singleLine: true
                )
            );
            card.Add(
                context.Text(
                    new UIBox(UIAxis.Stretch(22f, 22f), UIAxis.Start(top + 72f, 32f)),
                    empty ? string.Empty : UIRichText.Escape(data!.chapter),
                    theme.controlSize * 0.75f,
                    theme.textMuted,
                    singleLine: true
                )
            );
        }
        BuildPager(context, root, m_page, pageCount);
    }

    private protected override void OnContentAction(string key)
    {
        if (key.StartsWith("slot:", StringComparison.Ordinal)
            && int.TryParse(key.AsSpan(5), NumberStyles.None, CultureInfo.InvariantCulture, out int index)
        ) {
            Announce(new UIItemSelectedEvent(this, index, m_mode == UISaveLoadMode.Save ? "save" : "load"));
        }
    }

    private protected override void Turn(int direction) => page += direction;
}

/// <summary>
/// Selects whether a slot screen writes or reads saves.
/// </summary>
public enum UISaveLoadMode
{
    /// <summary>
    /// Slots are written; empty slots can be chosen.
    /// </summary>
    Save,

    /// <summary>
    /// Slots are read; empty slots are disabled.
    /// </summary>
    Load
}

/// <summary>
/// Display data of one occupied save slot.
/// </summary>
/// <param name="title">
/// The main caption, usually the last line of dialogue.
/// </param>
/// <param name="chapter">
/// The chapter or scene name.
/// </param>
/// <param name="date">
/// The formatted save time.
/// </param>
/// <param name="imageKey">
/// The key of a registered canvas image used as thumbnail; empty for none.
/// </param>
public sealed record UISaveSlot(
    string title,
    string chapter,
    string date,
    string imageKey = ""
);
