using System;
using System.Collections.Generic;
using System.Globalization;
using InnoEditor.Assets;
using InnoPlugin.VisualNovel.Narrative;

namespace InnoPlugin.VisualNovel.Narrative.Editor;

/// <summary>
/// Builds one asset editor page from Inspector rows and canvas primitives and reports which control the author used.
/// </summary>
internal sealed class NarrativeForm(AssetEditorFrame frame)
{
    internal const string BACKGROUND = "#2B2D30";
    internal const string SURFACE = "#1E1F22";
    internal const string SELECTION = "#2E436E";
    internal const string BORDER = "#43454A";
    internal const string TEXT = "#DFE1E5";
    internal const string MUTED = "#868A91";
    internal const string ACCENT = "#548AF7";
    internal const string KEYWORD = "#CF8E6D";
    internal const string STRING = "#6AAB73";
    internal const string NUMBER = "#2AACB8";
    internal const string TYPE = "#C77DBB";
    internal const string METHOD = "#56A8F5";
    internal const string ERROR = "#F75464";
    internal const string WARNING = "#F2C55C";

    private readonly Dictionary<string, int> m_fields = new(StringComparer.Ordinal);
    private string m_section = string.Empty;

    internal AssetEditorInput input => frame.input;

    internal bool readOnly => frame.readOnly;

    internal float width => Math.Max(240, input.width);

    internal List<AssetEditorItem> items { get; } = [];

    internal void Heading(string label)
    {
        m_section = label;
        items.Add(new AssetEditorItem(Identify(label), "heading", label));
    }

    internal void Label(string text) => items.Add(new AssetEditorItem(Identify("label"), "label", text));

    internal bool Button(
        string label,
        bool enabled = true
    ) {
        string id = Identify(label);
        items.Add(new AssetEditorItem(id, "button", label, enabled: enabled));
        return enabled && input.control == id && input.value == "click";
    }

    internal bool Text(
        string label,
        ref string value
    ) {
        string id = Identify(label);
        items.Add(new AssetEditorItem(id, "text", label, value ?? string.Empty));
        if (input.control != id || input.value == value)
        {
            return false;
        }
        value = input.value;
        return true;
    }

    internal bool Index(
        string label,
        ref int index,
        string[] options
    ) {
        string id = Identify(label);
        items.Add(new AssetEditorItem(id, "choice", label, index.ToString(CultureInfo.InvariantCulture), options: options));
        if (input.control != id || !int.TryParse(input.value, out int selected) || (selected < 0 || selected >= options.Length) || selected == index)
        {
            return false;
        }
        index = selected;
        return true;
    }

    internal void Canvas(float height) => items.Add(new AssetEditorItem(Identify("canvas"), "canvas", string.Empty, bounds: [width, height]));

    internal void EndCanvas() => items.Add(new AssetEditorItem(Identify("end"), "end", string.Empty));

    internal void Fill(
        float x,
        float y,
        float w,
        float h,
        string color
    ) => items.Add(new AssetEditorItem(Identify("fill"), "fill", string.Empty, color, [x, y, w, h]));

    internal void Outline(
        float x,
        float y,
        float w,
        float h,
        string color
    ) => items.Add(new AssetEditorItem(Identify("rect"), "rect", string.Empty, color, [x, y, w, h]));

    internal void Line(
        float x,
        float y,
        float x2,
        float y2,
        string color
    ) => items.Add(new AssetEditorItem(Identify("line"), "line", string.Empty, color, [x, y, x2, y2]));

    internal void Caption(
        string text,
        float x,
        float y,
        float w,
        float h,
        string color
    ) => items.Add(new AssetEditorItem(Identify("caption"), "caption", text, color, [x, y, w, h]));

    internal bool Hit(
        string id,
        float x,
        float y,
        float w,
        float h
    ) {
        items.Add(new AssetEditorItem(id, "hit", string.Empty, bounds: [x, y, w, h]));
        return input.control == id && input.phase == "press";
    }

    internal bool CanvasButton(
        string id,
        string label,
        float x,
        float y,
        float w,
        float h,
        string color,
        bool enabled = true
    ) {
        items.Add(new AssetEditorItem(id, "button", label, color, [x, y, w, h], enabled: enabled));
        return enabled && input.control == id && input.phase == "press";
    }

    private string Identify(string label)
    {
        string path = m_section + "/" + label;
        int index = m_fields.GetValueOrDefault(path);
        m_fields[path] = index + 1;
        return index == 0 ? path : path + "/" + index;
    }
}
