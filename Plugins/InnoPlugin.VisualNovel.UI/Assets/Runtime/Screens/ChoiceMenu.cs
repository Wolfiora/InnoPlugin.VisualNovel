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
/// A modal list of choices. The chosen entry is announced as <see cref="UIItemSelectedEvent"/>.
/// </summary>
[StableTypeID("2c3d4e5f-6071-4829-93a4-b5c6d7e8f90b")]
[Icon(IconIDs.UI_DOCUMENT)]
public sealed class ChoiceMenu : UIElement
{
    private float m_optionHeight = 84f;
    private float m_optionSpacing = 20f;

    private string[] m_options = ["First choice", "Second choice", "Third choice"];
    private string m_prompt = string.Empty;

    /// <summary>
    /// Creates a hidden choice menu centered in the reference layout.
    /// </summary>
    public ChoiceMenu()
    {
        size = new Vector2(960f, 600f);
        visible = false;
    }

    /// <summary>
    /// Gets or sets <see cref="options"/> as one line with entries separated by |; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [Header("Choices", "Initial content; drive it at runtime with Show().")]
    [InspectorName("Options")]
    public string optionsText
    {
        get => string.Join(" | ", options);
        set => options = (value ?? string.Empty).Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    /// <summary>
    /// Gets or sets the choice captions.
    /// </summary>
    public string[] options
    {
        get => m_options;
        set
        {
            m_options = value ?? [];
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets an optional question drawn above the choices.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Prompt")]
    public string prompt
    {
        get => m_prompt;
        set
        {
            m_prompt = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets the height of each choice in reference pixels.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Option Height")]
    [Range(32, 4000)]
    public float optionHeight
    {
        get => m_optionHeight;
        set => m_optionHeight = Math.Clamp(value, 32f, 4000f);
    }

    /// <summary>
    /// Gets or sets the gap between choices in reference pixels.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Option Spacing")]
    [Range(0, 400)]
    public float optionSpacing
    {
        get => m_optionSpacing;
        set => m_optionSpacing = Math.Clamp(value, 0f, 400f);
    }

    /// <summary>
    /// Gets or sets whether the pointer still reaches controls outside the menu while it is open, such as
    /// the quick menu of a dialogue box; keyboard input always stays with the choices.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Share Pointer")]
    [Tooltip("Lets the pointer use controls outside the menu, such as Save and Load, while a choice is pending.")]
    public bool sharePointer { get; set; }

    internal override bool sharesPointer => sharePointer;

    /// <summary>
    /// Shows the menu with new choices and captures input until one is chosen.
    /// </summary>
    /// <param name="options">
    /// The choice captions in display order.
    /// </param>
    /// <param name="prompt">
    /// An optional question drawn above the choices.
    /// </param>
    public void Show(
        IReadOnlyList<string> options,
        string prompt = ""
    ) {
        ArgumentNullException.ThrowIfNull(options);
        m_options = [.. options];
        m_prompt = prompt ?? string.Empty;
        Invalidate();
        canvas?.Push(this);
    }

    /// <summary>
    /// Chooses an entry as if the player had activated it.
    /// </summary>
    /// <param name="index">
    /// The zero-based choice index.
    /// </param>
    public void Select(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, m_options.Length);
        UICanvas? owner = canvas;
        if (owner?.Pop(this) != true)
        {
            visible = false;
        }
        owner?.Announce(new UIItemSelectedEvent(this, index, m_options[index]));
    }

    internal override void Build(
        UIBuildContext context,
        UINode root
    ) {
        UITheme theme = context.theme;
        root.style = "overflow:visible;";
        float total = m_options.Length * m_optionHeight + Math.Max(0, m_options.Length - 1) * m_optionSpacing;
        float top = (size.y - total) * 0.5f;
        if (m_prompt.Length > 0)
        {
            // The plate keeps the question readable over bright artwork.
            root.Add(
                context.Panel(
                    new UIBox(UIAxis.Stretch(), UIAxis.Start(top - 90f, 64f)),
                    new Color(theme.backdrop.r, theme.backdrop.g, theme.backdrop.b, 0.6f),
                    border: false
                )
            );
            root.Add(
                context.Text(
                    new UIBox(UIAxis.Stretch(), UIAxis.Start(top - 90f, 64f)),
                    UIRichText.Escape(m_prompt),
                    theme.dialogueSize,
                    theme.text,
                    UITextAlignment.Center,
                    bold: true,
                    title: true,
                    middle: true
                )
            );
        }
        for (int index = 0; index < m_options.Length; index++)
        {
            root.Add(
                context.Button(
                    this,
                    "option:" + index.ToString(CultureInfo.InvariantCulture),
                    new UIBox(UIAxis.Stretch(), UIAxis.Start(top + index * (m_optionHeight + m_optionSpacing), m_optionHeight)),
                    m_options[index],
                    size: theme.dialogueSize * 0.92f
                )
            );
        }
    }

    internal override void OnAction(string key)
    {
        if (int.TryParse(key.AsSpan(7), NumberStyles.None, CultureInfo.InvariantCulture, out int index) && index < m_options.Length)
        {
            Select(index);
        }
    }

    internal override bool OnKey(KeyCode key)
    {
        int index = key - KeyCode.D1;
        if (index < 0 || index > 8 || index >= m_options.Length)
        {
            return false;
        }
        Play(UISoundCue.Click);
        Select(index);
        return true;
    }
}
