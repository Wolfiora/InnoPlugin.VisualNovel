using System;
using System.Collections.Generic;
using System.Text;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Processes displayed text: <c>{variable}</c> interpolation and inline tags such as <c>[color=#ff4060]..[/color]</c>.
/// </summary>
public static class NarrativeText
{
    /// <summary>
    /// Lists the variables interpolated by a text.
    /// </summary>
    /// <param name="text">The source text.</param>
    /// <returns>The variable names in order of appearance.</returns>
    public static IReadOnlyList<string> FindVariables(string text)
    {
        var names = new List<string>();
        Interpolate(text, name =>
        {
            names.Add(name);
            return string.Empty;
        });
        return names;
    }

    /// <summary>
    /// Replaces every <c>{variable}</c> with a value; <c>{{</c> and <c>}}</c> write literal braces.
    /// </summary>
    /// <param name="text">The source text.</param>
    /// <param name="resolve">Returns the displayed value of a variable.</param>
    /// <returns>The interpolated text.</returns>
    public static string Interpolate(
        string text,
        Func<string, string> resolve
    ) {
        ArgumentNullException.ThrowIfNull(resolve);
        if (string.IsNullOrEmpty(text) || (text.IndexOf('{', StringComparison.Ordinal) < 0 && text.IndexOf('}', StringComparison.Ordinal) < 0))
        {
            return text ?? string.Empty;
        }
        var builder = new StringBuilder();
        for (int i = 0; i < text.Length; i++)
        {
            char current = text[i];
            if ((current == '{' || current == '}') && i + 1 < text.Length && text[i + 1] == current)
            {
                builder.Append(current);
                i++;
            }
            else if (current == '{')
            {
                int close = text.IndexOf('}', i + 1);
                string name = close < 0 ? string.Empty : text[(i + 1)..close].Trim();
                if (close < 0 || !NarrativeParser.IsName(name))
                {
                    builder.Append(current);
                    continue;
                }
                builder.Append(resolve(name));
                i = close;
            }
            else
            {
                builder.Append(current);
            }
        }
        return builder.ToString();
    }

    /// <summary>
    /// Splits tagged text into runs; unknown or unbalanced brackets stay literal.
    /// </summary>
    /// <param name="text">The text with inline tags.</param>
    /// <returns>The runs in display order.</returns>
    public static NarrativeTextRun[] Parse(string text)
    {
        var runs = new List<NarrativeTextRun>();
        var stack = new List<string>();
        var builder = new StringBuilder();
        string value = text ?? string.Empty;
        void Flush()
        {
            if (builder.Length > 0)
            {
                runs.Add(new NarrativeTextRun { text = builder.ToString(), tags = stack.ToArray() });
                builder.Clear();
            }
        }
        for (int i = 0; i < value.Length; i++)
        {
            char current = value[i];
            if (current == '[' && i + 1 < value.Length && value[i + 1] == '[')
            {
                builder.Append('[');
                i++;
                continue;
            }
            int close = current == '[' ? value.IndexOf(']', i + 1) : -1;
            if (close < 0)
            {
                builder.Append(current);
                continue;
            }
            string tag = value[(i + 1)..close].Trim();
            if (tag.StartsWith('/'))
            {
                string name = tag[1..].Trim();
                int open = stack.FindLastIndex(entry => TagName(entry) == name);
                if (open < 0)
                {
                    builder.Append(current);
                    continue;
                }
                Flush();
                stack.RemoveRange(open, stack.Count - open);
            }
            else if (tag.Length > 0 && char.IsLetter(tag[0]) && NarrativeParser.IsName(TagName(tag)))
            {
                Flush();
                stack.Add(tag);
            }
            else
            {
                builder.Append(current);
                continue;
            }
            i = close;
        }
        Flush();
        return runs.ToArray();
    }

    /// <summary>
    /// Removes inline tags.
    /// </summary>
    /// <param name="text">The text with inline tags.</param>
    /// <returns>The displayed characters only.</returns>
    public static string Strip(string text)
    {
        var builder = new StringBuilder();
        foreach (NarrativeTextRun run in Parse(text))
        {
            builder.Append(run.text);
        }
        return builder.ToString();
    }

    private static string TagName(string tag)
    {
        int split = tag.IndexOf('=', StringComparison.Ordinal);
        return split < 0 ? tag : tag[..split].Trim();
    }
}
