using System;
using InnoEditor.Annotations;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// Displays rich text, optionally revealed by a typewriter.
/// </summary>
[StableTypeID("3e5b7f10-6a2d-4c8f-b1a9-5d4c3b2a1f05")]
[Icon(IconIDs.FONT)]
public sealed class UILabel : UIElement
{
    private readonly UITypewriter m_typewriter = new();
    private string m_text = "Label";
    private UIRichText m_parsed = UIRichText.Parse("Label");
    private bool m_started;

    /// <summary>
    /// Creates a label with a single-line default size.
    /// </summary>
    public UILabel()
    {
        size = new Vector2(480f, 56f);
    }

    /// <summary>
    /// Gets or sets the rich text. Tags: [b], [i], [color=#RRGGBB], [size=N], [ruby=reading].
    /// </summary>
    [SerializableProperty]
    [Header("Text", "Rich text tags: [b] [i] [color=#RRGGBB] [size=N] [ruby=reading].")]
    [InspectorName("Text")]
    public string text
    {
        get => m_text;
        set
        {
            m_text = value ?? string.Empty;
            m_parsed = UIRichText.Parse(m_text);
            m_started = false;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets <see cref="role"/> by name; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Role")]
    public string roleName
    {
        get => role.ToString();
        set
        {
            if (Enum.TryParse(value, true, out UITextRole parsed))
            {
                role = parsed;
            }
        }
    }

    /// <summary>
    /// Gets or sets the theme text role that selects font, size and color.
    /// </summary>
    public UITextRole role { get; set; } = UITextRole.Body;

    /// <summary>
    /// Gets or sets a size override in reference pixels; zero uses the theme size of the role.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Size Override")]
    [Range(0, 240)]
    public float fontSize { get; set; }

    /// <summary>
    /// Gets or sets <see cref="alignment"/> by name; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Alignment")]
    public string alignmentName
    {
        get => alignment.ToString();
        set
        {
            if (Enum.TryParse(value, true, out UITextAlignment parsed))
            {
                alignment = parsed;
            }
        }
    }

    /// <summary>
    /// Gets or sets the horizontal alignment.
    /// </summary>
    public UITextAlignment alignment { get; set; } = UITextAlignment.Left;

    /// <summary>
    /// Gets or sets a value indicating whether the text is revealed character by character when it changes.
    /// </summary>
    [SerializableProperty]
    [Header("Typewriter", "Reveal the text over time.")]
    [InspectorName("Enabled")]
    public bool typewriter { get; set; }

    /// <summary>
    /// Gets or sets the reveal speed in characters per second.
    /// </summary>
    [SerializableProperty]
    [ShowIf(nameof(typewriter), true)]
    [InspectorName("Characters Per Second")]
    [Range(1, 240)]
    public float charactersPerSecond { get; set; } = 40f;

    /// <summary>
    /// Gets or sets the pause after sentence punctuation in seconds.
    /// </summary>
    [SerializableProperty]
    [ShowIf(nameof(typewriter), true)]
    [InspectorName("Punctuation Pause")]
    [Range(0, 2)]
    public float punctuationPause { get; set; } = 0.18f;

    /// <summary>
    /// Gets a value indicating whether characters are still being revealed.
    /// </summary>
    public bool isRevealing => typewriter && m_started && !m_typewriter.isComplete;

    /// <summary>
    /// Gets the number of revealed characters.
    /// </summary>
    public int visibleCharacters => typewriter && m_started ? m_typewriter.visibleCount : m_parsed.length;

    /// <summary>
    /// Reveals the remaining characters immediately.
    /// </summary>
    public void Skip()
    {
        if (isRevealing)
        {
            m_typewriter.Skip();
            canvas?.SetContent(nodeID + "-text", m_parsed.ToMarkup());
            Announce(new UITextRevealedEvent(this, true));
        }
    }

    internal override void Build(
        UIBuildContext context,
        UINode root
    ) {
        UITheme theme = context.theme;
        (float themeSize, Color color, bool title, bool bold) = role switch
        {
            UITextRole.Heading => (theme.headingSize, theme.text, true, true),
            UITextRole.Title => (theme.titleSize, theme.text, true, true),
            UITextRole.Name => (theme.nameSize, theme.accent, true, true),
            UITextRole.Muted => (theme.controlSize, theme.textMuted, false, false),
            UITextRole.Control => (theme.controlSize, theme.text, false, false),
            _ => (theme.dialogueSize, theme.text, false, false)
        };
        UINode node = context.Text(
            UIBox.fill,
            m_parsed.ToMarkup(visibleCharacters),
            fontSize > 0f ? fontSize : themeSize,
            color,
            alignment,
            bold,
            title
        );
        node.id = nodeID + "-text";
        root.Add(node);
        root.style = "overflow:visible;";
    }

    internal override void Tick(float deltaTime)
    {
        if (!typewriter)
        {
            return;
        }
        if (!m_started)
        {
            m_started = true;
            m_typewriter.charactersPerSecond = charactersPerSecond;
            m_typewriter.punctuationPause = punctuationPause;
            m_typewriter.Begin(m_parsed);
            canvas?.SetContent(nodeID + "-text", m_parsed.ToMarkup(m_typewriter.visibleCount));
            return;
        }
        if (m_typewriter.Advance(deltaTime))
        {
            canvas?.SetContent(nodeID + "-text", m_parsed.ToMarkup(m_typewriter.visibleCount));
            if (m_typewriter.isComplete)
            {
                Announce(new UITextRevealedEvent(this, false));
            }
        }
    }
}

/// <summary>
/// Theme text roles that select font, size and color.
/// </summary>
public enum UITextRole
{
    /// <summary>
    /// Dialogue and paragraph text.
    /// </summary>
    Body,

    /// <summary>
    /// Screen headings.
    /// </summary>
    Heading,

    /// <summary>
    /// The game title.
    /// </summary>
    Title,

    /// <summary>
    /// Speaker names in the accent color.
    /// </summary>
    Name,

    /// <summary>
    /// Secondary captions.
    /// </summary>
    Muted,

    /// <summary>
    /// Control-sized text in the main color.
    /// </summary>
    Control
}
