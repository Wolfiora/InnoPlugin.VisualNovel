using System.Globalization;
using InnoEngine.Mathematics;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// Themed node factory handed to elements while a canvas rebuilds its document.
/// </summary>
internal sealed class UIBuildContext
{
    internal UIBuildContext(
        UICanvas canvas,
        UITheme theme
    ) {
        this.canvas = canvas;
        this.theme = theme;
    }

    internal UICanvas canvas { get; }

    internal UITheme theme { get; }

    internal UINode Panel(
        UIBox box,
        Color fill,
        bool border = true,
        float radius = -1f
    ) => new()
    {
        classes = "pn",
        box = box,
        style = Frame(fill, border, radius)
    };

    internal UINode Fill(
        UIBox box,
        Color fill,
        float radius = 0f
    ) => new()
    {
        classes = "pn",
        box = box,
        style = $"background-color:{UIMarkup.Color(fill)};border-radius:{UIMarkup.Length(radius)};"
    };

    internal UINode Text(
        UIBox box,
        string markup,
        float size,
        Color color,
        UITextAlignment alignment = UITextAlignment.Left,
        bool bold = false,
        bool title = false,
        bool middle = false,
        bool singleLine = false
    ) => new()
    {
        classes = "pn " + FontClass(title) + (singleLine ? " line" : string.Empty),
        box = box,
        content = markup,
        style = TextStyle(size, color, alignment, bold, title, middle ? box.vertical.size : 0f) + (singleLine ? string.Empty : "overflow:visible;")
    };

    internal UINode Button(
        UIElement owner,
        string key,
        UIBox box,
        string label,
        float size = 0f,
        UITextAlignment alignment = UITextAlignment.Center,
        bool quiet = false,
        bool enabled = true
    ) {
        float textSize = size > 0f ? size : theme.controlSize;
        Color fill = quiet ? new Color(theme.control.r, theme.control.g, theme.control.b, 0f) : theme.control;
        Color text = enabled ? theme.text : new Color(theme.textMuted.r, theme.textMuted.g, theme.textMuted.b, 0.45f);
        string padding = alignment == UITextAlignment.Center
                         ? string.Empty
                         : $"padding-left:{UIMarkup.Length(theme.spacing * 1.4f)};padding-right:{UIMarkup.Length(theme.spacing * 1.4f)};";
        string typography = TextStyle(textSize, text, alignment, false, false, box.vertical.size - theme.borderWidth * 2f) + padding;
        var node = new UINode
        {
            id = owner.nodeID + "-" + key,
            classes = "hit " + FontClass(false),
            box = box,
            owner = owner,
            action = enabled ? key : null,
            content = UIRichText.Escape(label),
            style = Frame(fill, !quiet, -1f) + typography
        };
        if (enabled)
        {
            node.hoverStyle = Frame(theme.controlHighlight, !quiet, -1f, theme.accent)
                              + TextStyle(textSize, theme.textOnHighlight, alignment, false, false, box.vertical.size - theme.borderWidth * 2f)
                              + padding;
        }
        return node;
    }

    internal UINode Hit(
        UIElement owner,
        string key,
        UIBox box,
        bool focusable = true
    ) => new()
    {
        id = owner.nodeID + "-" + key,
        box = box,
        owner = owner,
        action = key,
        focusable = focusable
    };

    internal string FontClass(bool title)
        => (title ? theme.titleFont : theme.bodyFont) == UIFontFamily.Serif ? "f-serif" : "f-sans";

    internal string Frame(
        Color fill,
        bool border,
        float radius,
        Color? borderColor = null
    ) {
        float actualRadius = radius < 0f ? theme.cornerRadius : radius;
        Color top = new(fill.r + (1f - fill.r) * 0.08f, fill.g + (1f - fill.g) * 0.08f, fill.b + (1f - fill.b) * 0.08f, fill.a);
        string result = fill.a <= 0f
                        ? $"decorator:none;border-radius:{UIMarkup.Length(actualRadius)};"
                        : $"decorator:vertical-gradient({UIMarkup.Color(top)} {UIMarkup.Color(fill)});border-radius:{UIMarkup.Length(actualRadius)};";
        if (border && theme.borderWidth > 0f)
        {
            result += $"border:{UIMarkup.Length(theme.borderWidth)} {UIMarkup.Color(borderColor ?? theme.border)};";
        }
        return result;
    }

    internal string TextStyle(
        float size,
        Color color,
        UITextAlignment alignment,
        bool bold,
        bool title,
        float lineHeight
    ) {
        _ = title;
        string result = $"font-size:{UIMarkup.Length(size)};color:{UIMarkup.Color(color)};"
                        + $"text-align:{alignment.ToString().ToLower(CultureInfo.InvariantCulture)};";
        if (bold)
        {
            result += "font-weight:bold;";
        }
        // Line height is inherited, so text nested in a tall control must state its own.
        result += $"line-height:{UIMarkup.Length(lineHeight > 0f ? lineHeight : size * 1.35f)};";
        return result;
    }
}

/// <summary>
/// Horizontal placement of text inside its box.
/// </summary>
public enum UITextAlignment
{
    /// <summary>
    /// Text starts at the left edge.
    /// </summary>
    Left,

    /// <summary>
    /// Text is centered.
    /// </summary>
    Center,

    /// <summary>
    /// Text ends at the right edge.
    /// </summary>
    Right
}
