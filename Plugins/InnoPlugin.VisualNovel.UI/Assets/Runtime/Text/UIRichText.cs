using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace InnoPlugin.VisualNovel.UI;

/// <summary>
/// Parses the bracket rich-text tags understood by labels and dialogue boxes.
/// </summary>
/// <remarks>
/// Supported tags are <c>[b]</c>, <c>[i]</c>, <c>[color=#RRGGBB]</c>, <c>[size=N]</c> and <c>[ruby=reading]</c>,
/// each closed by its matching <c>[/tag]</c>. Unknown tags are kept as literal text.
/// </remarks>
public sealed class UIRichText
{
    private readonly List<Run> m_runs = [];
    private readonly string m_plain;

    private UIRichText(string plain)
    {
        m_plain = plain;
    }

    /// <summary>
    /// Gets the text without tags; reveal counts index into this string.
    /// </summary>
    public string plainText => m_plain;

    /// <summary>
    /// Gets the number of revealable characters.
    /// </summary>
    public int length => m_plain.Length;

    /// <summary>
    /// Parses tagged source text.
    /// </summary>
    /// <param name="source">
    /// The tagged text; null is treated as empty.
    /// </param>
    /// <returns>
    /// The parsed text.
    /// </returns>
    public static UIRichText Parse(string? source)
    {
        source ??= string.Empty;
        var plain = new StringBuilder(source.Length);
        var runs = new List<Run>();
        var stack = new List<(string tag, Style style)>();
        var style = new Style(false, false, null, 0f, null);
        int runStart = 0;
        int index = 0;
        while (index < source.Length)
        {
            char current = source[index];
            int close = current == '[' ? source.IndexOf(']', index + 1) : -1;
            if (close > index && TryApply(source.Substring(index + 1, close - index - 1), stack, ref style, out Style next))
            {
                Flush();
                style = next;
                index = close + 1;
                continue;
            }
            plain.Append(current);
            index++;
        }
        Flush();
        var result = new UIRichText(plain.ToString());
        result.m_runs.AddRange(runs);
        return result;

        void Flush()
        {
            if (plain.Length > runStart)
            {
                runs.Add(new Run(runStart, plain.Length - runStart, style));
                runStart = plain.Length;
            }
        }
    }

    /// <summary>
    /// Builds document markup that shows the leading characters and keeps the rest invisible in place.
    /// </summary>
    /// <param name="visibleCount">
    /// The number of revealed characters; values beyond the length reveal everything.
    /// </param>
    /// <returns>
    /// Escaped markup whose layout does not change while characters are revealed.
    /// </returns>
    public string ToMarkup(int visibleCount = int.MaxValue)
    {
        var builder = new StringBuilder(m_plain.Length + 64);
        foreach (Run run in m_runs)
        {
            int visible = Math.Clamp(visibleCount - run.start, 0, run.length);
            if (visible > 0)
            {
                Append(builder, run, run.start, visible, hidden: false);
            }
            if (visible < run.length)
            {
                Append(builder, run, run.start + visible, run.length - visible, hidden: true);
            }
        }
        return builder.ToString();
    }

    /// <summary>
    /// Escapes text for use inside document markup.
    /// </summary>
    /// <param name="text">
    /// The literal text.
    /// </param>
    /// <returns>
    /// The escaped text with line breaks converted to markup.
    /// </returns>
    public static string Escape(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }
        var builder = new StringBuilder(text.Length + 8);
        foreach (char value in text)
        {
            switch (value)
            {
                case '&':
                    builder.Append("&amp;");
                    break;
                case '<':
                    builder.Append("&lt;");
                    break;
                case '>':
                    builder.Append("&gt;");
                    break;
                case '"':
                    builder.Append("&quot;");
                    break;
                case '\n':
                    builder.Append("<br/>");
                    break;
                case '\r':
                    break;
                default:
                    builder.Append(value);
                    break;
            }
        }
        return builder.ToString();
    }

    private void Append(
        StringBuilder builder,
        Run run,
        int start,
        int count,
        bool hidden
    ) {
        Style style = run.style;
        var css = new StringBuilder();
        if (style.bold)
        {
            css.Append("font-weight:bold;");
        }
        if (style.italic)
        {
            css.Append("font-style:italic;");
        }
        if (style.size > 0f)
        {
            css.Append("font-size:").Append(UIMarkup.Length(style.size)).Append(';');
        }
        if (hidden)
        {
            css.Append("color:#00000000;");
        }
        else if (style.color is not null)
        {
            css.Append("color:").Append(style.color).Append(';');
        }
        string text = Escape(m_plain.Substring(start, count));
        if (css.Length == 0)
        {
            builder.Append(text);
        }
        else
        {
            builder.Append("<span style=\"").Append(css).Append("\">").Append(text).Append("</span>");
        }
        if (style.ruby is not null && start + count == run.start + run.length)
        {
            builder.Append("<span style=\"font-size:60%;")
                .Append(hidden ? "color:#00000000;" : string.Empty)
                .Append("\">(")
                .Append(Escape(style.ruby))
                .Append(")</span>");
        }
    }

    private static bool TryApply(
        string tag,
        List<(string tag, Style style)> stack,
        ref Style style,
        out Style next
    ) {
        next = style;
        if (tag.Length == 0)
        {
            return false;
        }
        if (tag[0] == '/')
        {
            string name = tag[1..].Trim().ToLowerInvariant();
            if (stack.Count == 0 || stack[^1].tag != name)
            {
                return false;
            }
            next = stack[^1].style;
            stack.RemoveAt(stack.Count - 1);
            return true;
        }
        int separator = tag.IndexOf('=');
        string key = (separator < 0 ? tag : tag[..separator]).Trim().ToLowerInvariant();
        string value = separator < 0 ? string.Empty : tag[(separator + 1)..].Trim();
        switch (key)
        {
            case "b" when separator < 0:
                next = style with { bold = true };
                break;
            case "i" when separator < 0:
                next = style with { italic = true };
                break;
            case "color" when IsColor(value):
                next = style with { color = value };
                break;
            case "size" when float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float size)
                             && size is > 0f and <= 400f:
                next = style with { size = size };
                break;
            case "ruby" when value.Length > 0:
                next = style with { ruby = value };
                break;
            default:
                return false;
        }
        stack.Add((key, style));
        return true;
    }

    private static bool IsColor(string value)
    {
        if (value.Length is not (7 or 9) || value[0] != '#')
        {
            return false;
        }
        for (int index = 1; index < value.Length; index++)
        {
            if (!Uri.IsHexDigit(value[index]))
            {
                return false;
            }
        }
        return true;
    }

    private readonly record struct Style(
        bool bold,
        bool italic,
        string? color,
        float size,
        string? ruby
    );

    private readonly record struct Run(
        int start,
        int length,
        Style style
    );
}
