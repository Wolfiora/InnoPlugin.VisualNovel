using System;
using InnoEditor.Annotations;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// Displays pixels registered on the canvas through <see cref="UICanvas.RegisterImage"/>.
/// </summary>
[StableTypeID("7c3a9a52-1c0f-47c2-8a3e-0e6b3f4d2a04")]
[Icon(IconIDs.IMAGE)]
public sealed class UIImage : UIElement
{
    private string m_imageKey = string.Empty;

    /// <summary>
    /// Creates an image with a square default size.
    /// </summary>
    public UIImage()
    {
        size = new Vector2(256f, 256f);
    }

    /// <summary>
    /// Gets or sets the key of a registered canvas image.
    /// </summary>
    [SerializableProperty]
    [Header("Image", "Pixels are supplied at runtime with UICanvas.RegisterImage.")]
    [InspectorName("Image Key")]
    public string imageKey
    {
        get => m_imageKey;
        set
        {
            m_imageKey = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets <see cref="tint"/> in #RRGGBBAA notation; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Tint")]
    public string tintHex
    {
        get => UIColorCode.Format(tint);
        set
        {
            if (UIColorCode.TryParse(value, out Color parsed))
            {
                tint = parsed;
            }
        }
    }

    /// <summary>
    /// Gets or sets the color multiplied with the image.
    /// </summary>
    public Color tint { get; set; } = Color.WHITE;

    /// <summary>
    /// Gets or sets a value indicating whether a themed placeholder frame is drawn while no image is available.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Placeholder Frame")]
    public bool placeholder { get; set; } = true;

    internal override void Build(
        UIBuildContext context,
        UINode root
    ) {
        if (context.canvas.HasImage(m_imageKey))
        {
            root.style = $"border-radius:{UIMarkup.Length(context.theme.cornerRadius)};";
            root.content = Markup(m_imageKey, tint);
        }
        else if (placeholder)
        {
            root.style = context.Frame(context.theme.control, true, -1f);
        }
    }

    internal static string Markup(
        string key,
        Color tint
    ) => $"<img class=\"pn\" src=\"{UIRichText.Escape(key)}\" style=\"display:block;width:100%;height:100%;image-color:{UIMarkup.Color(tint)};\"/>";
}
