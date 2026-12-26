using System;
using InnoEditor.Annotations;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// A themed on/off switch that announces <see cref="UIValueChangedEvent"/> when toggled.
/// </summary>
[StableTypeID("b4c5d6e7-f809-4a1b-9c2d-3e4f5a6b7c07")]
[Icon(IconIDs.BUTTON)]
public sealed class UIToggle : UIElement
{
    private bool m_isOn;
    private string m_text = "Toggle";

    /// <summary>
    /// Creates a toggle with a row-sized default.
    /// </summary>
    public UIToggle()
    {
        size = new Vector2(480f, 64f);
    }

    /// <summary>
    /// Gets or sets the caption.
    /// </summary>
    [SerializableProperty]
    [Header("Toggle", "Announces UIValueChangedEvent with 0 or 1 when toggled.")]
    [InspectorName("Text")]
    public string text
    {
        get => m_text;
        set
        {
            m_text = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the switch is on.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Is On")]
    public bool isOn
    {
        get => m_isOn;
        set
        {
            if (m_isOn == value) return;
            m_isOn = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets the identifier announced with value changes.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Action ID")]
    public string actionID { get; set; } = string.Empty;

    internal override void Build(
        UIBuildContext context,
        UINode root
    ) {
        root.style = "overflow:visible;";
        BuildRow(context, root, this, "toggle", UIBox.fill with { vertical = UIAxis.Start(0f, size.y) }, m_text, m_isOn);
    }

    internal override void OnAction(string key)
    {
        isOn = !m_isOn;
        Announce(new UIValueChangedEvent(this, actionID, m_isOn ? 1f : 0f));
    }

    internal static void BuildRow(
        UIBuildContext context,
        UINode parent,
        UIElement owner,
        string key,
        UIBox box,
        string label,
        bool isOn
    ) {
        UITheme theme = context.theme;
        UINode row = parent.Add(context.Button(owner, key, box, label, alignment: UITextAlignment.Left));
        float height = MathF.Min(34f, box.vertical.size - 16f);
        float width = height * 1.9f;
        UINode track = row.Add(
            context.Fill(
                new UIBox(UIAxis.End(theme.spacing, width), UIAxis.Center(0f, height)),
                isOn ? theme.accent : new Color(theme.textMuted.r, theme.textMuted.g, theme.textMuted.b, 0.35f),
                height * 0.5f
            )
        );
        float knob = height - 8f;
        track.Add(
            context.Fill(
                new UIBox(isOn ? UIAxis.End(4f, knob) : UIAxis.Start(4f, knob), UIAxis.Center(0f, knob)),
                Color.WHITE,
                knob * 0.5f
            )
        );
    }
}
