using System;
using System.Globalization;
using InnoEditor.Annotations;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// The main menu: game title, subtitle and a vertical command list announced as <see cref="UIItemSelectedEvent"/>.
/// </summary>
[StableTypeID("3d4e5f60-7182-493a-a4b5-c6d7e8f9a00c")]
[Icon(IconIDs.UI_DOCUMENT)]
public sealed class TitleScreen : UIElement
{
    private string m_title = "Visual Novel";
    private string m_subtitle = "A story told in light and ink";
    private string m_footer = "Version 1.0";
    private string[] m_items = ["New Game", "Continue", "Load", "Gallery", "Settings", "Quit"];

    /// <summary>
    /// Creates a title screen that fills the reference layout.
    /// </summary>
    public TitleScreen()
    {
        size = new Vector2(UICanvas.REFERENCE_WIDTH, UICanvas.REFERENCE_HEIGHT);
        horizontalAnchor = UIHorizontalAnchor.Stretch;
        verticalAnchor = UIVerticalAnchor.Stretch;
    }

    /// <summary>
    /// Gets or sets the game title.
    /// </summary>
    [SerializableProperty]
    [Header("Title", "Texts and commands of the main menu.")]
    [InspectorName("Title")]
    public string title
    {
        get => m_title;
        set
        {
            m_title = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets the line under the title.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Subtitle")]
    public string subtitle
    {
        get => m_subtitle;
        set
        {
            m_subtitle = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets the small text in the bottom corner.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Footer")]
    public string footer
    {
        get => m_footer;
        set
        {
            m_footer = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets <see cref="items"/> as one line with entries separated by |; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Commands")]
    public string itemsText
    {
        get => string.Join(" | ", items);
        set => items = (value ?? string.Empty).Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    /// <summary>
    /// Gets or sets the menu command captions.
    /// </summary>
    public string[] items
    {
        get => m_items;
        set
        {
            m_items = value ?? [];
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the theme backdrop covers the game behind the menu.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Draw Backdrop")]
    public bool drawBackdrop { get; set; } = true;

    internal override void Build(
        UIBuildContext context,
        UINode root
    ) {
        UITheme theme = context.theme;
        if (drawBackdrop)
        {
            root.Add(context.Fill(UIBox.fill, new Color(theme.backdrop.r, theme.backdrop.g, theme.backdrop.b, 1f)));
        }

        // The band keeps the menu readable over any artwork behind it.
        Color shade = drawBackdrop ? theme.surface : new Color(theme.backdrop.r, theme.backdrop.g, theme.backdrop.b, 0.82f);
        UINode band = root.Add(context.Fill(new UIBox(UIAxis.Start(0f, 1100f), UIAxis.Stretch()), shade));
        band.style = $"decorator:horizontal-gradient({UIMarkup.Color(shade)} {UIMarkup.Color(new Color(shade.r, shade.g, shade.b, 0f))});";
        root.Add(context.Fill(new UIBox(UIAxis.Start(140f, 96f), UIAxis.Start(196f, 6f)), theme.accent, 3f));
        root.Add(
            context.Text(
                new UIBox(UIAxis.Stretch(140f, 140f), UIAxis.Start(220f, theme.titleSize * 1.3f)),
                UIRichText.Escape(m_title),
                theme.titleSize,
                theme.text,
                bold: true,
                title: true
            )
        );
        root.Add(
            context.Text(
                new UIBox(UIAxis.Stretch(146f, 140f), UIAxis.Start(232f + theme.titleSize * 1.3f, 60f)),
                UIRichText.Escape(m_subtitle),
                theme.dialogueSize,
                theme.textMuted
            )
        );
        float top = 540f;
        for (int index = 0; index < m_items.Length; index++)
        {
            root.Add(
                context.Button(
                    this,
                    "item:" + index.ToString(CultureInfo.InvariantCulture),
                    new UIBox(UIAxis.Start(140f, 440f), UIAxis.Start(top + index * 80f, 66f)),
                    m_items[index],
                    size: theme.controlSize * 1.1f,
                    alignment: UITextAlignment.Left,
                    quiet: true
                )
            );
        }
        root.Add(
            context.Text(
                new UIBox(UIAxis.End(60f, 600f), UIAxis.End(36f, 40f)),
                UIRichText.Escape(m_footer),
                theme.controlSize * 0.75f,
                theme.textMuted,
                UITextAlignment.Right
            )
        );
    }

    internal override void OnAction(string key)
    {
        if (int.TryParse(key.AsSpan(5), NumberStyles.None, CultureInfo.InvariantCulture, out int index) && index < m_items.Length)
        {
            Announce(new UIItemSelectedEvent(this, index, m_items[index]));
        }
    }
}
