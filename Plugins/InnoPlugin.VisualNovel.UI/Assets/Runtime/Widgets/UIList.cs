using System;
using System.Collections.Generic;
using System.Globalization;
using InnoEditor.Annotations;
using InnoEngine.Input;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// A paged list or grid of selectable text entries that announces <see cref="UIItemSelectedEvent"/>.
/// </summary>
[StableTypeID("e8f9a0b1-2c3d-4e4f-b051-6c7d8e9fa009")]
[Icon(IconIDs.GRID)]
public sealed class UIList : UIElement
{
    private string[] m_items = ["Item 1", "Item 2", "Item 3"];
    private int m_columns = 1;
    private float m_rowHeight = 64f;
    private int m_page;

    /// <summary>
    /// Creates a list with a column-sized default.
    /// </summary>
    public UIList()
    {
        size = new Vector2(480f, 360f);
    }

    /// <summary>
    /// Gets or sets <see cref="items"/> as one line with entries separated by |; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [Header("List", "Paged list or grid. Announces UIItemSelectedEvent when an entry is chosen.")]
    [InspectorName("Items")]
    public string itemsText
    {
        get => string.Join(" | ", items);
        set => items = (value ?? string.Empty).Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    /// <summary>
    /// Gets or sets the entry captions.
    /// </summary>
    public string[] items
    {
        get => m_items;
        set
        {
            m_items = value ?? [];
            m_page = Math.Clamp(m_page, 0, pageCount - 1);
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets the number of columns; one makes a vertical list.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Columns")]
    [Range(1, 12)]
    public int columns
    {
        get => m_columns;
        set => m_columns = Math.Clamp(value, 1, 12);
    }

    /// <summary>
    /// Gets or sets the height of each entry in reference pixels.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Row Height")]
    [Range(24, 400)]
    public float rowHeight
    {
        get => m_rowHeight;
        set => m_rowHeight = Math.Clamp(value, 24f, 400f);
    }

    /// <summary>
    /// Gets the number of pages needed to show every entry.
    /// </summary>
    public int pageCount => Math.Max(1, (int)MathF.Ceiling(m_items.Length / (float)Math.Max(1, pageSize)));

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

    private int pageSize => Math.Max(1, (int)MathF.Floor((size.y + 12f) / (m_rowHeight + 12f))) * m_columns;

    /// <summary>
    /// Replaces the entries.
    /// </summary>
    /// <param name="values">
    /// The new captions.
    /// </param>
    public void SetItems(IReadOnlyList<string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        items = [.. values];
    }

    internal override void Build(
        UIBuildContext context,
        UINode root
    ) {
        root.style = "overflow:visible;";
        float gap = 12f;
        float cellWidth = (size.x - gap * (m_columns - 1)) / m_columns;
        int start = m_page * pageSize;
        for (int slot = 0; slot < pageSize && start + slot < m_items.Length; slot++)
        {
            int column = slot % m_columns;
            int row = slot / m_columns;
            root.Add(
                context.Button(
                    this,
                    "item:" + (start + slot).ToString(CultureInfo.InvariantCulture),
                    UIBox.TopLeft(column * (cellWidth + gap), row * (m_rowHeight + gap), cellWidth, m_rowHeight),
                    m_items[start + slot],
                    alignment: m_columns == 1 ? UITextAlignment.Left : UITextAlignment.Center
                )
            );
        }
    }

    internal override void OnAction(string key)
    {
        if (int.TryParse(key.AsSpan(5), NumberStyles.None, CultureInfo.InvariantCulture, out int index) && index < m_items.Length)
        {
            Announce(new UIItemSelectedEvent(this, index, m_items[index]));
        }
    }

    internal override bool OnKey(KeyCode key)
    {
        if (key is not (KeyCode.PageDown or KeyCode.PageUp) || pageCount <= 1)
        {
            return false;
        }
        page += key == KeyCode.PageDown ? 1 : -1;
        return true;
    }
}
