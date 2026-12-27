using System;
using InnoEditor.Annotations;
using InnoEngine.Input;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// The message window: name plate, typewriter text, avatar slot, continue indicator and quick menu.
/// </summary>
/// <remarks>
/// Quick menu commands announce <see cref="UIActionEvent"/> with identifiers such as <c>quick.auto</c>. Clicking the
/// window or pressing Enter or Space first completes the reveal, then announces <see cref="UIDialogueAdvanceEvent"/>.
/// </remarks>
[StableTypeID("1b2c3d4e-5f60-4718-8293-a4b5c6d7e80a")]
[Icon(IconIDs.UI_DOCUMENT)]
public sealed class DialogueBox : UIElement
{
    /// <summary>
    /// Quick menu action identifiers in display order.
    /// </summary>
    public static readonly string[] QUICK_ACTIONS =
    [
        "quick.auto", "quick.skip", "quick.log", "quick.save", "quick.load", "quick.settings", "quick.hide"
    ];

    private static readonly string[] QUICK_LABELS = ["Auto", "Skip", "Log", "Save", "Load", "Settings", "Hide"];
    private const float PLATE_HEIGHT = 64f;
    private const float PLATE_OVERLAP = 20f;

    private readonly UITypewriter m_typewriter = new();
    private string m_speaker = "Speaker";
    private string m_text = "Dialogue text appears here with a [b]typewriter[/b] reveal.";
    private UIRichText m_parsed;
    private string m_avatarKey = string.Empty;
    private bool m_autoActive;
    private bool m_skipActive;
    private bool m_pending = true;
    private bool m_cueShown;

    /// <summary>
    /// Creates a dialogue box docked at the bottom of the reference layout.
    /// </summary>
    public DialogueBox()
    {
        m_parsed = UIRichText.Parse(m_text);
        size = new Vector2(1680f, 320f);
        verticalAnchor = UIVerticalAnchor.Bottom;
    }

    /// <summary>
    /// Gets or sets the speaker name; empty hides the name plate.
    /// </summary>
    [SerializableProperty]
    [Header("Content", "Initial content; drive it at runtime with Present().")]
    [InspectorName("Speaker")]
    public string speaker
    {
        get => m_speaker;
        set
        {
            m_speaker = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets the rich dialogue text.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Text")]
    public string text
    {
        get => m_text;
        set
        {
            m_text = value ?? string.Empty;
            m_parsed = UIRichText.Parse(m_text);
            m_pending = true;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets the key of a registered canvas image shown in the avatar slot; empty hides the slot.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Avatar Image Key")]
    public string avatarKey
    {
        get => m_avatarKey;
        set
        {
            m_avatarKey = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets the reveal speed in characters per second; zero shows text at once.
    /// </summary>
    [SerializableProperty]
    [Header("Typewriter", "Reveal timing.")]
    [InspectorName("Characters Per Second")]
    [Range(0, 240)]
    public float charactersPerSecond { get; set; } = 40f;

    /// <summary>
    /// Gets or sets the pause after sentence punctuation in seconds.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Punctuation Pause")]
    [Range(0, 2)]
    public float punctuationPause { get; set; } = 0.18f;

    /// <summary>
    /// Gets or sets a value indicating whether the quick menu is shown.
    /// </summary>
    [SerializableProperty]
    [Header("Quick Menu", "Auto / Skip / Log / Save / Load / Settings / Hide.")]
    [InspectorName("Show Quick Menu")]
    public bool showQuickMenu { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the Auto command is drawn as active.
    /// </summary>
    public bool autoActive
    {
        get => m_autoActive;
        set
        {
            if (m_autoActive == value) return;
            m_autoActive = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the Skip command is drawn as active.
    /// </summary>
    public bool skipActive
    {
        get => m_skipActive;
        set
        {
            if (m_skipActive == value) return;
            m_skipActive = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets a value indicating whether characters are still being revealed.
    /// </summary>
    public bool isRevealing => m_pending ? m_parsed.length > 0 && charactersPerSecond > 0f : !m_typewriter.isComplete;

    /// <summary>
    /// Gets the number of revealed characters.
    /// </summary>
    public int visibleCharacters => m_pending ? 0 : m_typewriter.visibleCount;

    /// <summary>
    /// Shows a new line and starts revealing it.
    /// </summary>
    /// <param name="speaker">
    /// The speaker name; empty hides the name plate.
    /// </param>
    /// <param name="richText">
    /// The dialogue text with optional rich text tags.
    /// </param>
    public void Present(
        string speaker,
        string richText
    ) {
        m_speaker = speaker ?? string.Empty;
        text = richText;
        visible = true;
    }

    /// <summary>
    /// Reveals the remaining characters immediately.
    /// </summary>
    public void Skip()
    {
        if (!isRevealing)
        {
            return;
        }
        Begin();
        m_typewriter.Skip();
        Publish();
        Announce(new UITextRevealedEvent(this, true));
    }

    /// <summary>
    /// Completes the reveal when text is still appearing, otherwise asks the host for the next line.
    /// </summary>
    public void Advance()
    {
        if (isRevealing)
        {
            Skip();
        }
        else
        {
            Announce(new UIDialogueAdvanceEvent(this));
        }
    }

    internal override void Build(
        UIBuildContext context,
        UINode root
    ) {
        UITheme theme = context.theme;
        root.style = "overflow:visible;";
        float top = PLATE_HEIGHT - PLATE_OVERLAP;
        UINode window = root.Add(context.Hit(this, "advance", new UIBox(UIAxis.Stretch(), UIAxis.Stretch(top, 0f)), focusable: false));
        window.style = context.Frame(theme.surface, true, -1f);
        float left = theme.padding;
        if (context.canvas.HasImage(m_avatarKey))
        {
            float avatar = size.y - top - theme.padding * 1.2f;
            UINode slot = window.Add(context.Panel(new UIBox(UIAxis.Start(left, avatar), UIAxis.Center(0f, avatar)), theme.control));
            slot.content = UIImage.Markup(m_avatarKey, Color.WHITE);
            left += avatar + theme.padding * 0.75f;
        }
        UINode textNode = window.Add(
            context.Text(
                new UIBox(UIAxis.Stretch(left, theme.padding), UIAxis.Stretch(theme.padding * 0.9f, showQuickMenu ? 64f : theme.padding * 0.5f)),
                m_parsed.ToMarkup(visibleCharacters),
                theme.dialogueSize,
                theme.text
            )
        );
        textNode.id = nodeID + "-text";
        textNode.style += $"line-height:{UIMarkup.Length(theme.dialogueSize * 1.5f)};";
        UINode cue = window.Add(
            new UINode
            {
                id = nodeID + "-cue",
                classes = m_cueShown ? "pn" : "pn hid",
                box = new UIBox(UIAxis.End(theme.padding * 0.8f, 22f), UIAxis.End(showQuickMenu ? 70f : 26f, 22f)),
                style = "overflow:visible;"
            }
        );
        cue.Add(
            new UINode
            {
                classes = "pn cue",
                box = UIBox.Inset(3f),
                style = $"background-color:{UIMarkup.Color(theme.accent)};transform:rotate(45deg);"
            }
        );
        if (m_speaker.Length > 0)
        {
            UINode plate = root.Add(
                context.Panel(new UIBox(UIAxis.Start(theme.padding, MathF.Max(260f, 60f + m_speaker.Length * theme.nameSize * 0.62f)), UIAxis.Start(0f, PLATE_HEIGHT)), theme.control)
            );
            plate.Add(
                context.Text(
                    new UIBox(UIAxis.Stretch(), UIAxis.Start(0f, PLATE_HEIGHT - theme.borderWidth * 2f)),
                    UIRichText.Escape(m_speaker),
                    theme.nameSize,
                    theme.accent,
                    UITextAlignment.Center,
                    bold: true,
                    title: true,
                    middle: true
                )
            );
        }
        if (showQuickMenu)
        {
            float width = 124f;
            for (int index = 0; index < QUICK_ACTIONS.Length; index++)
            {
                UINode button = window.Add(
                    context.Button(
                        this,
                        QUICK_ACTIONS[index],
                        new UIBox(UIAxis.End(theme.padding + 40f + (QUICK_ACTIONS.Length - 1 - index) * (width + 6f), width), UIAxis.End(10f, 44f)),
                        QUICK_LABELS[index],
                        size: theme.controlSize * 0.78f,
                        quiet: true
                    )
                );
                if ((index == 0 && m_autoActive) || (index == 1 && m_skipActive))
                {
                    button.style += $"color:{UIMarkup.Color(theme.accent)};font-weight:bold;";
                }
            }
        }
    }

    internal override void OnAction(string key)
    {
        if (key == "advance")
        {
            Advance();
        }
        else
        {
            Announce(new UIActionEvent(this, key));
        }
    }

    internal override bool OnKey(KeyCode key)
    {
        if (key is not (KeyCode.Enter or KeyCode.Space) || ReferenceEquals(canvas?.focusedElement, this))
        {
            return false;
        }
        Advance();
        return true;
    }

    internal override void Tick(float deltaTime)
    {
        if (m_pending)
        {
            Begin();
            Publish();
            if (m_typewriter.isComplete && m_parsed.length > 0)
            {
                Announce(new UITextRevealedEvent(this, false));
            }
            return;
        }
        if (m_typewriter.Advance(deltaTime))
        {
            Publish();
            if (m_typewriter.isComplete)
            {
                Announce(new UITextRevealedEvent(this, false));
            }
        }
    }

    private void Begin()
    {
        if (!m_pending)
        {
            return;
        }
        m_pending = false;
        m_typewriter.charactersPerSecond = charactersPerSecond;
        m_typewriter.punctuationPause = punctuationPause;
        m_typewriter.Begin(m_parsed);
    }

    private void Publish()
    {
        UICanvas? owner = canvas;
        owner?.SetContent(nodeID + "-text", m_parsed.ToMarkup(m_typewriter.visibleCount));
        bool cue = m_typewriter.isComplete && m_parsed.length > 0;
        if (cue != m_cueShown)
        {
            m_cueShown = cue;
            owner?.SetClass(nodeID + "-cue", "hid", !cue);
        }
    }
}
