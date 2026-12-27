using System;
using System.Collections.Generic;
using System.Globalization;
using InnoEditor.Annotations;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// An unlock grid for CG, scenes or music with category tabs. Choosing an unlocked entry announces
/// <see cref="UIItemSelectedEvent"/>; choosing a tab announces <see cref="UIActionEvent"/> with <c>tab:N</c>.
/// </summary>
[StableTypeID("718293a4-b5c6-4d7e-a8f9-a0b1c2d3e410")]
[Icon(IconIDs.UI_DOCUMENT)]
public sealed class GalleryScreen : UIScreen
{
    private const int COLUMNS = 4;
    private const int ROWS = 3;
    private const float GAP = 22f;
    private const float TAB_HEIGHT = 56f;

    private UIGalleryItem[] m_items = [];
    private string[] m_tabs = ["CG", "Music"];
    private int m_activeTab;
    private int m_page;

    /// <summary>
    /// Creates a hidden, empty gallery screen.
    /// </summary>
    public GalleryScreen() : base("Gallery") {}

    /// <summary>
    /// Gets or sets <see cref="tabs"/> as one line with entries separated by |; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [Header("Gallery", "Bind entries at runtime with SetItems().")]
    [InspectorName("Tabs")]
    public string tabsText
    {
        get => string.Join(" | ", tabs);
        set => tabs = (value ?? string.Empty).Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    /// <summary>
    /// Gets or sets the category tab captions; fewer than two hides the tab bar.
    /// </summary>
    public string[] tabs
    {
        get => m_tabs;
        set
        {
            m_tabs = value ?? [];
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets the zero-based highlighted tab.
    /// </summary>
    public int activeTab
    {
        get => m_activeTab;
        set
        {
            if (m_activeTab == value) return;
            m_activeTab = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets the number of pages.
    /// </summary>
    public int pageCount => Math.Max(1, (m_items.Length + COLUMNS * ROWS - 1) / (COLUMNS * ROWS));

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
    /// Replaces the entries of the active tab and returns to the first page.
    /// </summary>
    /// <param name="items">
    /// The entries in display order.
    /// </param>
    public void SetItems(IReadOnlyList<UIGalleryItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        m_items = [.. items];
        m_page = 0;
        Invalidate();
    }

    private protected override void BuildContent(
        UIBuildContext context,
        UINode content,
        UINode root
    ) {
        UITheme theme = context.theme;
        float top = 0f;
        if (m_tabs.Length > 1)
        {
            for (int index = 0; index < m_tabs.Length; index++)
            {
                UINode tab = content.Add(
                    context.Button(
                        this,
                        "tab:" + index.ToString(CultureInfo.InvariantCulture),
                        UIBox.TopLeft(index * 212f, 0f, 200f, TAB_HEIGHT),
                        m_tabs[index],
                        quiet: index != m_activeTab
                    )
                );
                if (index == m_activeTab)
                {
                    tab.style += $"color:{UIMarkup.Color(theme.accent)};font-weight:bold;";
                }
            }
            top = TAB_HEIGHT + GAP;
        }
        float width = (UICanvas.REFERENCE_WIDTH - MARGIN * 2f - GAP * (COLUMNS - 1)) / COLUMNS;
        float height = (UICanvas.REFERENCE_HEIGHT - CONTENT_TOP - CONTENT_BOTTOM - top - GAP * (ROWS - 1)) / ROWS;
        for (int slot = 0; slot < COLUMNS * ROWS; slot++)
        {
            int index = m_page * COLUMNS * ROWS + slot;
            if (index >= m_items.Length)
            {
                break;
            }
            UIGalleryItem item = m_items[index];
            UINode card = content.Add(
                context.Button(
                    this,
                    "item:" + index.ToString(CultureInfo.InvariantCulture),
                    UIBox.TopLeft(slot % COLUMNS * (width + GAP), top + slot / COLUMNS * (height + GAP), width, height),
                    string.Empty,
                    enabled: item.unlocked
                )
            );
            UINode picture = card.Add(
                context.Panel(new UIBox(UIAxis.Stretch(12f, 12f), UIAxis.Stretch(12f, 54f)), theme.surface, radius: theme.cornerRadius * 0.6f)
            );
            if (item.unlocked && context.canvas.HasImage(item.imageKey))
            {
                picture.content = UIImage.Markup(item.imageKey, Color.WHITE);
            }
            else if (!item.unlocked)
            {
                picture.Add(
                    context.Text(
                        new UIBox(UIAxis.Stretch(), UIAxis.Center(0f, 40f)),
                        "Locked",
                        theme.controlSize * 0.8f,
                        theme.textMuted,
                        UITextAlignment.Center,
                        middle: true
                    )
                );
            }
            card.Add(
                context.Text(
                    new UIBox(UIAxis.Stretch(12f, 12f), UIAxis.End(8f, 40f)),
                    item.unlocked ? UIRichText.Escape(item.title) : "???",
                    theme.controlSize * 0.8f,
                    item.unlocked ? theme.text : theme.textMuted,
                    UITextAlignment.Center,
                    middle: true
                )
            );
        }
        BuildPager(context, root, m_page, pageCount);
    }

    private protected override void OnContentAction(string key)
    {
        if (!int.TryParse(key.AsSpan(key.IndexOf(':') + 1), NumberStyles.None, CultureInfo.InvariantCulture, out int index))
        {
            return;
        }
        if (key.StartsWith("tab:", StringComparison.Ordinal))
        {
            activeTab = index;
            Announce(new UIActionEvent(this, key));
        }
        else if (key.StartsWith("item:", StringComparison.Ordinal) && index < m_items.Length)
        {
            Announce(new UIItemSelectedEvent(this, index, m_items[index].title));
        }
    }

    private protected override void Turn(int direction) => page += direction;
}

/// <summary>
/// One gallery entry.
/// </summary>
/// <param name="title">
/// The caption shown when unlocked.
/// </param>
/// <param name="unlocked">
/// True when the player may open the entry.
/// </param>
/// <param name="imageKey">
/// The key of a registered canvas image used as thumbnail; empty for none.
/// </param>
public sealed record UIGalleryItem(
    string title,
    bool unlocked,
    string imageKey = ""
);
