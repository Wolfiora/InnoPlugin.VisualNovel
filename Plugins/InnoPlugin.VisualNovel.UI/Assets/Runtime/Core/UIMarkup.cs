using System.Collections.Generic;
using System.Globalization;
using System.Text;
using InnoEngine.Mathematics;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// Places one axis of a node inside its parent using reference pixels.
/// </summary>
internal readonly record struct UIAxis(
    UIAxisMode mode,
    float first,
    float second
) {
    internal static UIAxis Start(
        float offset,
        float size
    ) => new(UIAxisMode.Start, offset, size);

    internal static UIAxis End(
        float offset,
        float size
    ) => new(UIAxisMode.End, offset, size);

    internal static UIAxis Center(
        float offset,
        float size
    ) => new(UIAxisMode.Center, offset, size);

    internal static UIAxis Stretch(
        float start = 0f,
        float end = 0f
    ) => new(UIAxisMode.Stretch, start, end);

    internal float size => mode == UIAxisMode.Stretch ? 0f : second;
}

internal enum UIAxisMode
{
    Start,
    End,
    Center,
    Stretch
}

/// <summary>
/// Places a node inside its parent.
/// </summary>
internal readonly record struct UIBox(
    UIAxis horizontal,
    UIAxis vertical
) {
    internal static UIBox fill => new(UIAxis.Stretch(), UIAxis.Stretch());

    internal static UIBox Inset(float margin) => new(UIAxis.Stretch(margin, margin), UIAxis.Stretch(margin, margin));

    internal static UIBox TopLeft(
        float x,
        float y,
        float width,
        float height
    ) => new(UIAxis.Start(x, width), UIAxis.Start(y, height));
}

/// <summary>
/// One retained node of a canvas document.
/// </summary>
internal sealed class UINode
{
    internal string id = string.Empty;
    internal string classes = string.Empty;
    internal UIBox box = UIBox.fill;
    internal string style = string.Empty;
    internal string? hoverStyle;
    internal string content = string.Empty;
    internal UIElement? owner;
    internal string? action;
    internal bool focusable = true;
    internal readonly List<UINode> children = [];

    internal UINode Add(UINode child)
    {
        children.Add(child);
        return child;
    }

    internal string BaseStyle() => UIMarkup.BoxStyle(box) + style;

    internal string HoverStyle() => UIMarkup.BoxStyle(box) + (hoverStyle ?? style);
}

/// <summary>
/// Converts nodes and values into document markup.
/// </summary>
internal static class UIMarkup
{
    internal const float REFERENCE_WIDTH = 1920f;
    internal const float REFERENCE_HEIGHT = 1080f;

    internal static string Length(float pixels)
        => (pixels * 100f / REFERENCE_HEIGHT).ToString("0.###", CultureInfo.InvariantCulture) + "vh";

    internal static string Color(Color color)
    {
        (byte r, byte g, byte b, byte a) = color.ToBytes();
        return $"#{r:x2}{g:x2}{b:x2}{a:x2}";
    }

    internal static string BoxStyle(UIBox box)
    {
        var builder = new StringBuilder(96);
        Axis(builder, box.horizontal, "left", "right", "width", "margin-left");
        Axis(builder, box.vertical, "top", "bottom", "height", "margin-top");
        return builder.ToString();
    }

    internal static void Write(
        StringBuilder builder,
        UINode node
    ) {
        builder.Append("<div");
        if (node.id.Length > 0)
        {
            builder.Append(" id=\"").Append(node.id).Append('"');
        }
        if (node.classes.Length > 0)
        {
            builder.Append(" class=\"").Append(node.classes).Append('"');
        }
        builder.Append(" style=\"").Append(node.BaseStyle()).Append("\">");
        WriteInner(builder, node);
        builder.Append("</div>");
    }

    internal static void WriteInner(
        StringBuilder builder,
        UINode node
    ) {
        builder.Append(node.content);
        foreach (UINode child in node.children)
        {
            Write(builder, child);
        }
    }

    private static void Axis(
        StringBuilder builder,
        UIAxis axis,
        string start,
        string end,
        string size,
        string margin
    ) {
        switch (axis.mode)
        {
            case UIAxisMode.Start:
                builder.Append(start).Append(':').Append(Length(axis.first)).Append(';');
                builder.Append(size).Append(':').Append(Length(axis.second)).Append(';');
                break;
            case UIAxisMode.End:
                builder.Append(end).Append(':').Append(Length(axis.first)).Append(';');
                builder.Append(size).Append(':').Append(Length(axis.second)).Append(';');
                break;
            case UIAxisMode.Center:
                builder.Append(start).Append(":50%;");
                builder.Append(margin).Append(':').Append(Length(axis.first - axis.second * 0.5f)).Append(';');
                builder.Append(size).Append(':').Append(Length(axis.second)).Append(';');
                break;
            default:
                builder.Append(start).Append(':').Append(Length(axis.first)).Append(';');
                builder.Append(end).Append(':').Append(Length(axis.second)).Append(';');
                break;
        }
    }
}
