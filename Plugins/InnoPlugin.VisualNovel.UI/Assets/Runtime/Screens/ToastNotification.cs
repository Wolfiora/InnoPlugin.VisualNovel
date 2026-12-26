using System;
using InnoEditor.Annotations;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// A short message that fades in, stays for a moment and fades out without capturing input.
/// </summary>
[StableTypeID("93a4b5c6-d7e8-4f90-8ab1-c2d3e4f5a612")]
[Icon(IconIDs.UI_DOCUMENT)]
public sealed class ToastNotification : UIElement
{
    private string m_message = "Saved.";
    private float m_remaining;

    /// <summary>
    /// Creates a hidden toast docked near the top right corner.
    /// </summary>
    public ToastNotification()
    {
        size = new Vector2(560f, 76f);
        horizontalAnchor = UIHorizontalAnchor.Right;
        verticalAnchor = UIVerticalAnchor.Top;
        visible = false;
    }

    /// <summary>
    /// Gets or sets the message.
    /// </summary>
    [SerializableProperty]
    [Header("Toast", "Initial content; drive it at runtime with Notify().")]
    [InspectorName("Message")]
    public string message
    {
        get => m_message;
        set
        {
            m_message = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets how long a notification stays visible in seconds.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Duration")]
    [Range(0.2f, 20f)]
    public float duration { get; set; } = 2.5f;

    /// <summary>
    /// Shows a message for the configured duration.
    /// </summary>
    /// <param name="message">
    /// The message.
    /// </param>
    public void Notify(string message)
    {
        this.message = message;
        m_remaining = MathF.Max(0.2f, duration);
        visible = true;
    }

    internal override void Build(
        UIBuildContext context,
        UINode root
    ) {
        UITheme theme = context.theme;
        root.style = context.Frame(theme.surface, true, -1f);
        root.classes += " pn";
        root.Add(context.Fill(new UIBox(UIAxis.Start(0f, 8f), UIAxis.Stretch()), theme.accent));
        root.Add(
            context.Text(
                new UIBox(UIAxis.Stretch(32f, 20f), UIAxis.Start(0f, size.y - theme.borderWidth * 2f)),
                UIRichText.Escape(m_message),
                theme.controlSize,
                theme.text,
                middle: true
            )
        );
    }

    internal override void Tick(float deltaTime)
    {
        if (m_remaining <= 0f)
        {
            return;
        }
        m_remaining -= deltaTime;
        if (m_remaining <= 0f)
        {
            visible = false;
        }
    }
}
