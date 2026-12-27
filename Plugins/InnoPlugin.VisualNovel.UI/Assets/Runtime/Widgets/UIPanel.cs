using System;
using InnoEditor.Annotations;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// A themed rectangle that frames and groups child elements.
/// </summary>
[StableTypeID("0f6f4c6e-5b1e-4d0e-9d5c-7f0b8b2a1c03")]
[Icon(IconIDs.CANVAS)]
public sealed class UIPanel : UIElement
{
    /// <summary>
    /// Creates a panel with a window-sized default.
    /// </summary>
    public UIPanel()
    {
        size = new Vector2(640f, 360f);
    }

    /// <summary>
    /// Gets or sets <see cref="fill"/> by name; this is the serialized form the Editor command line can edit.
    /// </summary>
    [SerializableProperty]
    [Header("Panel", "Theme-driven frame.")]
    [InspectorName("Fill")]
    public string fillName
    {
        get => fill.ToString();
        set
        {
            if (Enum.TryParse(value, true, out UIPanelFill parsed))
            {
                fill = parsed;
            }
        }
    }

    /// <summary>
    /// Gets or sets which theme color fills the panel.
    /// </summary>
    public UIPanelFill fill { get; set; } = UIPanelFill.Surface;

    /// <summary>
    /// Gets or sets a value indicating whether the theme border is drawn.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Border")]
    public bool bordered { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the theme corner radius is applied.
    /// </summary>
    [SerializableProperty]
    [InspectorName("Rounded")]
    public bool rounded { get; set; } = true;

    internal override void Build(
        UIBuildContext context,
        UINode root
    ) {
        UITheme theme = context.theme;
        Color color = fill switch
        {
            UIPanelFill.Control => theme.control,
            UIPanelFill.Backdrop => theme.backdrop,
            UIPanelFill.Accent => theme.accent,
            UIPanelFill.None => Color.TRANSPARENT,
            _ => theme.surface
        };
        root.style = context.Frame(color, bordered, rounded ? -1f : 0f);
    }
}

/// <summary>
/// Theme colors a panel can be filled with.
/// </summary>
public enum UIPanelFill
{
    /// <summary>
    /// The window surface color.
    /// </summary>
    Surface,

    /// <summary>
    /// The raised control color.
    /// </summary>
    Control,

    /// <summary>
    /// The full-screen backdrop color.
    /// </summary>
    Backdrop,

    /// <summary>
    /// The accent color.
    /// </summary>
    Accent,

    /// <summary>
    /// No fill; only the border is drawn.
    /// </summary>
    None
}
