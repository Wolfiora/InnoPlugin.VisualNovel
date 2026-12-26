using System;
using InnoEditor.Annotations;
using InnoEngine.Input;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// A themed stepped slider that announces <see cref="UIValueChangedEvent"/> when its value changes.
/// </summary>
[StableTypeID("d6e7f8a9-0b1c-4d2e-af30-4b5c6d7e8f08")]
[Icon(IconIDs.BUTTON)]
public sealed class UISlider : UIElement
{
    private float m_value = 0.5f;
    private float m_minimum;
    private float m_maximum = 1f;
    private int m_steps = 20;
    private string m_text = "Slider";

    /// <summary>
    /// Creates a slider with a row-sized default.
    /// </summary>
    public UISlider()
    {
        size = new Vector2(640f, 64f);
    }

    /// <summary>
    /// Gets or sets the caption drawn before the track.
    /// </summary>
    [SerializableProperty]
    [Header("Slider", "Announces UIValueChangedEvent when the value changes.")]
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
    /// Gets or sets the current value, clamped to the range.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Value")]
    public float value
    {
        get => m_value;
        set
        {
            float clamped = Math.Clamp(value, MathF.Min(m_minimum, m_maximum), MathF.Max(m_minimum, m_maximum));
            if (clamped == m_value) return;
            m_value = clamped;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets the value at the left end.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Minimum")]
    public float minimum
    {
        get => m_minimum;
        set => m_minimum = value;
    }

    /// <summary>
    /// Gets or sets the value at the right end.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Maximum")]
    public float maximum
    {
        get => m_maximum;
        set => m_maximum = value;
    }

    /// <summary>
    /// Gets or sets the number of discrete steps between the ends.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Steps")]
    [Range(1, 100)]
    public int steps
    {
        get => m_steps;
        set => m_steps = Math.Clamp(value, 1, 100);
    }

    /// <summary>
    /// Gets or sets the identifier announced with value changes.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Action ID")]
    public string actionID { get; set; } = string.Empty;

    /// <summary>
    /// Gets the value mapped to the zero-to-one range.
    /// </summary>
    public float normalizedValue => m_maximum == m_minimum ? 0f : (m_value - m_minimum) / (m_maximum - m_minimum);

    internal override void Build(
        UIBuildContext context,
        UINode root
    ) {
        root.style = "overflow:visible;";
        BuildRow(context, root, this, "track", UIBox.fill with { vertical = UIAxis.Start(0f, size.y) }, size.x, m_text, normalizedValue, m_steps);
    }

    internal override void OnAction(string key) => Apply(key);

    internal override void OnHover(
        string key,
        bool pressed
    ) {
        if (pressed)
        {
            Apply(key);
        }
    }

    internal override bool OnKey(KeyCode key)
    {
        if (canvas?.IsFocused(this, "track") != true || key is not (KeyCode.LeftArrow or KeyCode.RightArrow))
        {
            return false;
        }
        Change(normalizedValue + (key == KeyCode.RightArrow ? 1f : -1f) / m_steps);
        return true;
    }

    internal static void BuildRow(
        UIBuildContext context,
        UINode parent,
        UIElement owner,
        string key,
        UIBox box,
        float width,
        string label,
        float normalized,
        int steps
    ) {
        UITheme theme = context.theme;
        UINode row = parent.Add(context.Button(owner, key, box, label, alignment: UITextAlignment.Left));
        float trackWidth = MathF.Max(40f, width * 0.5f);
        float inset = theme.spacing * 1.4f;
        UINode track = row.Add(
            context.Fill(
                new UIBox(UIAxis.End(inset, trackWidth), UIAxis.Center(0f, 10f)),
                new Color(theme.textMuted.r, theme.textMuted.g, theme.textMuted.b, 0.35f),
                5f
            )
        );
        track.Add(context.Fill(new UIBox(UIAxis.Start(0f, trackWidth * normalized), UIAxis.Stretch()), theme.accent, 5f));
        row.Add(
            context.Fill(
                new UIBox(UIAxis.End(inset + trackWidth * (1f - normalized) - 11f, 22f), UIAxis.Center(0f, 22f)),
                Color.WHITE,
                11f
            )
        );
        float stepWidth = trackWidth / steps;
        for (int index = 0; index <= steps; index++)
        {
            row.Add(
                context.Hit(
                    owner,
                    key + ":" + index.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    new UIBox(UIAxis.End(inset + trackWidth - (index + 0.5f) * stepWidth, stepWidth), UIAxis.Stretch()),
                    focusable: false
                )
            );
        }
    }

    internal static bool TryStep(
        string key,
        int steps,
        out float normalized
    ) {
        normalized = 0f;
        int separator = key.LastIndexOf(':');
        if (separator < 0 || !int.TryParse(key.AsSpan(separator + 1), out int index))
        {
            return false;
        }
        normalized = Math.Clamp(index / (float)steps, 0f, 1f);
        return true;
    }

    private void Apply(string key)
    {
        if (TryStep(key, m_steps, out float normalized))
        {
            Change(normalized);
        }
    }

    private void Change(float normalized)
    {
        float before = m_value;
        value = m_minimum + (m_maximum - m_minimum) * Math.Clamp(normalized, 0f, 1f);
        if (m_value != before)
        {
            Announce(new UIValueChangedEvent(this, actionID, m_value));
        }
    }
}
