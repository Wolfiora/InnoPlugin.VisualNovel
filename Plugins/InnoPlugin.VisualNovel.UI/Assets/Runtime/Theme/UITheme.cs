using System;
using InnoEditor.Annotations;
using InnoEngine.Assets;
using InnoEngine.Audio;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// Describes the colors, typography, frames, spacing and sounds shared by every screen of a canvas.
/// </summary>
[StableTypeID("5b0d0c5e-2c4b-4a53-9f0e-6f3a5c1f7a01")]
public sealed class UITheme : AssetObject
{
    /// <summary>
    /// Gets or sets <see cref="backdrop"/> in #RRGGBBAA notation; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [Header("Colors", "Shared palette applied to every screen.")]
    [InspectorName("Backdrop")]
    public string backdropHex
    {
        get => UIColorCode.Format(backdrop);
        set
        {
            if (UIColorCode.TryParse(value, out Color parsed))
            {
                backdrop = parsed;
            }
        }
    }

    /// <summary>
    /// Gets or sets the color of full-screen backdrops behind menus.
    /// </summary>
    public Color backdrop { get; set; } = new(0.03f, 0.04f, 0.09f, 0.95f);

    /// <summary>
    /// Gets or sets <see cref="surface"/> in #RRGGBBAA notation; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Surface")]
    public string surfaceHex
    {
        get => UIColorCode.Format(surface);
        set
        {
            if (UIColorCode.TryParse(value, out Color parsed))
            {
                surface = parsed;
            }
        }
    }

    /// <summary>
    /// Gets or sets the fill color of windows and panels.
    /// </summary>
    public Color surface { get; set; } = new(0.07f, 0.09f, 0.17f, 0.86f);

    /// <summary>
    /// Gets or sets <see cref="control"/> in #RRGGBBAA notation; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Control")]
    public string controlHex
    {
        get => UIColorCode.Format(control);
        set
        {
            if (UIColorCode.TryParse(value, out Color parsed))
            {
                control = parsed;
            }
        }
    }

    /// <summary>
    /// Gets or sets the fill color of raised controls such as buttons and slots.
    /// </summary>
    public Color control { get; set; } = new(0.13f, 0.16f, 0.28f, 0.92f);

    /// <summary>
    /// Gets or sets <see cref="controlHighlight"/> in #RRGGBBAA notation; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Control Highlight")]
    public string controlHighlightHex
    {
        get => UIColorCode.Format(controlHighlight);
        set
        {
            if (UIColorCode.TryParse(value, out Color parsed))
            {
                controlHighlight = parsed;
            }
        }
    }

    /// <summary>
    /// Gets or sets the fill color of hovered or focused controls.
    /// </summary>
    public Color controlHighlight { get; set; } = new(0.36f, 0.56f, 0.98f, 0.96f);

    /// <summary>
    /// Gets or sets <see cref="border"/> in #RRGGBBAA notation; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Border")]
    public string borderHex
    {
        get => UIColorCode.Format(border);
        set
        {
            if (UIColorCode.TryParse(value, out Color parsed))
            {
                border = parsed;
            }
        }
    }

    /// <summary>
    /// Gets or sets the border color of windows and controls.
    /// </summary>
    public Color border { get; set; } = new(0.55f, 0.68f, 1f, 0.38f);

    /// <summary>
    /// Gets or sets <see cref="accent"/> in #RRGGBBAA notation; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Accent")]
    public string accentHex
    {
        get => UIColorCode.Format(accent);
        set
        {
            if (UIColorCode.TryParse(value, out Color parsed))
            {
                accent = parsed;
            }
        }
    }

    /// <summary>
    /// Gets or sets the accent color used by name plates, indicators and progress fills.
    /// </summary>
    public Color accent { get; set; } = new(0.49f, 0.72f, 1f, 1f);

    /// <summary>
    /// Gets or sets <see cref="text"/> in #RRGGBBAA notation; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Text")]
    public string textHex
    {
        get => UIColorCode.Format(text);
        set
        {
            if (UIColorCode.TryParse(value, out Color parsed))
            {
                text = parsed;
            }
        }
    }

    /// <summary>
    /// Gets or sets the main text color.
    /// </summary>
    public Color text { get; set; } = new(0.94f, 0.96f, 1f, 1f);

    /// <summary>
    /// Gets or sets <see cref="textMuted"/> in #RRGGBBAA notation; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Muted Text")]
    public string textMutedHex
    {
        get => UIColorCode.Format(textMuted);
        set
        {
            if (UIColorCode.TryParse(value, out Color parsed))
            {
                textMuted = parsed;
            }
        }
    }

    /// <summary>
    /// Gets or sets the secondary text color.
    /// </summary>
    public Color textMuted { get; set; } = new(0.66f, 0.72f, 0.86f, 1f);

    /// <summary>
    /// Gets or sets <see cref="textOnHighlight"/> in #RRGGBBAA notation; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Highlight Text")]
    public string textOnHighlightHex
    {
        get => UIColorCode.Format(textOnHighlight);
        set
        {
            if (UIColorCode.TryParse(value, out Color parsed))
            {
                textOnHighlight = parsed;
            }
        }
    }

    /// <summary>
    /// Gets or sets the text color drawn on highlighted controls.
    /// </summary>
    public Color textOnHighlight { get; set; } = new(1f, 1f, 1f, 1f);

    /// <summary>
    /// Gets or sets <see cref="bodyFont"/> by name; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [Header("Typography", "Font families and sizes in reference pixels at 1080p.")]
    [InspectorName("Body Font")]
    public string bodyFontName
    {
        get => bodyFont.ToString();
        set
        {
            if (Enum.TryParse(value, true, out UIFontFamily parsed))
            {
                bodyFont = parsed;
            }
        }
    }

    /// <summary>
    /// Gets or sets the typeface used by body text.
    /// </summary>
    public UIFontFamily bodyFont { get; set; } = UIFontFamily.Sans;

    /// <summary>
    /// Gets or sets <see cref="titleFont"/> by name; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Title Font")]
    public string titleFontName
    {
        get => titleFont.ToString();
        set
        {
            if (Enum.TryParse(value, true, out UIFontFamily parsed))
            {
                titleFont = parsed;
            }
        }
    }

    /// <summary>
    /// Gets or sets the typeface used by titles and name plates.
    /// </summary>
    public UIFontFamily titleFont { get; set; } = UIFontFamily.Sans;

    /// <summary>
    /// Gets or sets the dialogue text size.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Dialogue Size")]
    [Range(12, 96)]
    public float dialogueSize { get; set; } = 34f;

    /// <summary>
    /// Gets or sets the speaker name size.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Name Size")]
    [Range(12, 96)]
    public float nameSize { get; set; } = 30f;

    /// <summary>
    /// Gets or sets the size of button and list text.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Control Size")]
    [Range(10, 96)]
    public float controlSize { get; set; } = 28f;

    /// <summary>
    /// Gets or sets the size of screen headings.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Heading Size")]
    [Range(16, 160)]
    public float headingSize { get; set; } = 54f;

    /// <summary>
    /// Gets or sets the size of the game title on the title screen.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Title Size")]
    [Range(24, 240)]
    public float titleSize { get; set; } = 112f;

    /// <summary>
    /// Gets or sets the corner radius of windows and controls.
    /// </summary>
    [SerializableProperty]
    [Header("Frames", "Window and control frame geometry in reference pixels.")]
    [InspectorName("Corner Radius")]
    [Range(0, 64)]
    public float cornerRadius { get; set; } = 14f;

    /// <summary>
    /// Gets or sets the border thickness of windows and controls.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Border Width")]
    [Range(0, 12)]
    public float borderWidth { get; set; } = 2f;

    /// <summary>
    /// Gets or sets the gap between neighboring controls.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Spacing")]
    [Range(0, 96)]
    public float spacing { get; set; } = 18f;

    /// <summary>
    /// Gets or sets the inner padding of windows.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Padding")]
    [Range(0, 160)]
    public float padding { get; set; } = 40f;

    /// <summary>
    /// Gets or sets the clip announced when a control gains hover or focus.
    /// </summary>
    [SerializableProperty]
    [Header("Sounds", "Clips announced through UISoundEvent; the host decides how to play them.")]
    [InspectorName("Hover")]
    public AudioClipAsset? hoverSound { get; set; }

    /// <summary>
    /// Gets or sets the clip announced when a control is activated.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Click")]
    public AudioClipAsset? clickSound { get; set; }

    /// <summary>
    /// Gets or sets the clip announced when a screen opens.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Open")]
    public AudioClipAsset? openSound { get; set; }

    /// <summary>
    /// Gets or sets the clip announced when a screen closes or an action is cancelled.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Cancel")]
    public AudioClipAsset? cancelSound { get; set; }

    /// <summary>
    /// Creates one of the built-in themes.
    /// </summary>
    /// <param name="preset">
    /// The built-in palette to create.
    /// </param>
    /// <returns>
    /// A new theme instance that is not stored in the project.
    /// </returns>
    public static UITheme CreateBuiltIn(UIBuiltInTheme preset)
    {
        var theme = new UITheme();
        if (preset == UIBuiltInTheme.Sakura)
        {
            theme.backdrop = new Color(0.99f, 0.95f, 0.95f, 0.96f);
            theme.surface = new Color(1f, 0.985f, 0.975f, 0.93f);
            theme.control = new Color(1f, 0.93f, 0.935f, 0.96f);
            theme.controlHighlight = new Color(0.93f, 0.42f, 0.55f, 0.98f);
            theme.border = new Color(0.90f, 0.52f, 0.62f, 0.55f);
            theme.accent = new Color(0.88f, 0.36f, 0.50f, 1f);
            theme.text = new Color(0.27f, 0.17f, 0.21f, 1f);
            theme.textMuted = new Color(0.56f, 0.42f, 0.47f, 1f);
            theme.textOnHighlight = new Color(1f, 1f, 1f, 1f);
            theme.bodyFont = UIFontFamily.Serif;
            theme.titleFont = UIFontFamily.Serif;
            theme.cornerRadius = 26f;
            theme.borderWidth = 3f;
        }
        return theme;
    }
}

/// <summary>
/// Identifies the font families shipped with the UI kit.
/// </summary>
public enum UIFontFamily
{
    /// <summary>
    /// A clean humanist sans-serif face.
    /// </summary>
    Sans,

    /// <summary>
    /// A literary serif face.
    /// </summary>
    Serif
}

/// <summary>
/// Identifies the themes built into the UI kit.
/// </summary>
public enum UIBuiltInTheme
{
    /// <summary>
    /// A dark translucent glass theme with cool blue accents.
    /// </summary>
    Midnight,

    /// <summary>
    /// A light paper theme with warm rose accents.
    /// </summary>
    Sakura
}
