using System;
using InnoEditor.Annotations;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// A full-screen cover with a message, a spinner and a progress bar.
/// </summary>
[StableTypeID("a4b5c6d7-e8f9-4a01-9bc2-d3e4f5a6b713")]
[Icon(IconIDs.UI_DOCUMENT)]
public sealed class LoadingScreen : UIElement
{
    private string m_message = "Loading";
    private float m_progress;

    /// <summary>
    /// Creates a hidden loading screen that fills the reference layout.
    /// </summary>
    public LoadingScreen()
    {
        size = new Vector2(UICanvas.REFERENCE_WIDTH, UICanvas.REFERENCE_HEIGHT);
        horizontalAnchor = UIHorizontalAnchor.Stretch;
        verticalAnchor = UIVerticalAnchor.Stretch;
        visible = false;
    }

    /// <summary>
    /// Gets or sets the message drawn above the progress bar.
    /// </summary>
    [SerializableProperty]
    [Header("Loading", "Drive progress at runtime; Show() and Hide() fade the cover.")]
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
    /// Gets or sets the progress from zero to one.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Progress")]
    [Range(0, 1)]
    public float progress
    {
        get => m_progress;
        set
        {
            float clamped = Math.Clamp(value, 0f, 1f);
            if (clamped == m_progress) return;
            m_progress = clamped;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the progress bar is drawn.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Show Progress Bar")]
    public bool showProgress { get; set; } = true;

    internal override void Build(
        UIBuildContext context,
        UINode root
    ) {
        UITheme theme = context.theme;
        root.Add(context.Fill(UIBox.fill, new Color(theme.backdrop.r, theme.backdrop.g, theme.backdrop.b, 1f)));
        UINode spinner = root.Add(
            new UINode
            {
                classes = "pn spin",
                box = new UIBox(UIAxis.Center(0f, 72f), UIAxis.Center(-110f, 72f)),
                style = $"border:{UIMarkup.Length(6f)} {UIMarkup.Color(theme.border)};border-radius:{UIMarkup.Length(18f)};"
            }
        );
        spinner.Add(context.Fill(new UIBox(UIAxis.Center(0f, 20f), UIAxis.Start(4f, 20f)), theme.accent, 10f));
        root.Add(
            context.Text(
                new UIBox(UIAxis.Stretch(), UIAxis.Center(0f, 64f)),
                UIRichText.Escape(m_message),
                theme.dialogueSize,
                theme.text,
                UITextAlignment.Center,
                title: true,
                middle: true
            )
        );
        if (showProgress)
        {
            UINode track = root.Add(
                context.Fill(
                    new UIBox(UIAxis.Center(0f, 640f), UIAxis.Center(70f, 12f)),
                    new Color(theme.textMuted.r, theme.textMuted.g, theme.textMuted.b, 0.3f),
                    6f
                )
            );
            track.Add(context.Fill(new UIBox(UIAxis.Start(0f, 640f * m_progress), UIAxis.Stretch()), theme.accent, 6f));
        }
    }
}
