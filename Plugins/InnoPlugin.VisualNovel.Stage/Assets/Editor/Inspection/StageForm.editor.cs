using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using InnoEditor.Assets;
using InnoEngine.Assets;
using InnoEngine.Mathematics;
using InnoEngine.Rendering;

namespace InnoPlugin.VisualNovel.Stage.Editor;

/// <summary>
/// Builds host-rendered inspector rows for Stage components and assets and reports which row the user edited.
/// </summary>
internal sealed class StageForm(AssetEditorFrame frame)
{
    private const float THUMBNAIL_SIZE = 96f;
    private const float SWATCH_HEIGHT = 18f;
    private readonly Dictionary<string, int> m_fields = new(StringComparer.Ordinal);
    private string m_section = string.Empty;

    internal AssetEditorInput input => frame.input;

    internal float width => Math.Max(90f, input.width);

    internal List<AssetEditorItem> items { get; } = [];

    internal bool changed { get; set; }

    internal void Heading(string label)
    {
        m_section = label;
        items.Add(new AssetEditorItem(Identify(label), "heading", label));
    }

    internal void Hint(string label) => items.Add(new AssetEditorItem(Identify("hint"), "label", label));

    internal bool Button(
        string label,
        bool enabled = true
    ) {
        string id = Identify(label);
        items.Add(new AssetEditorItem(id, "button", label, enabled: enabled));
        return enabled && input.control == id && input.value == "click";
    }

    internal void Text(
        string label,
        string value,
        Action<string> assign
    ) {
        string id = Identify(label);
        items.Add(new AssetEditorItem(id, "text", label, value ?? string.Empty));
        if (input.control == id)
        {
            assign(input.value);
            changed = true;
        }
    }

    internal void Toggle(
        string label,
        bool value,
        Action<bool> assign
    ) {
        string id = Identify(label);
        items.Add(new AssetEditorItem(id, "toggle", label, value ? "true" : "false"));
        if (input.control == id && bool.TryParse(input.value, out bool candidate))
        {
            assign(candidate);
            changed = true;
        }
    }

    internal void Integer(
        string label,
        int value,
        Action<int> assign,
        int minimum = int.MinValue,
        int maximum = int.MaxValue
    ) {
        string id = Identify(label);
        items.Add(new AssetEditorItem(id, "number", label, value.ToString(CultureInfo.InvariantCulture), [minimum, maximum]));
        if (input.control == id && int.TryParse(input.value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int candidate))
        {
            assign(Math.Clamp(candidate, minimum, maximum));
            changed = true;
        }
    }

    internal void Float(
        string label,
        float value,
        Action<float> assign,
        float minimum = float.MinValue,
        float maximum = float.MaxValue,
        bool slider = false
    ) {
        string id = Identify(label);
        items.Add(
            new AssetEditorItem(
                id,
                slider ? "slider" : "number",
                label,
                value.ToString("0.###", CultureInfo.InvariantCulture),
                [minimum, maximum]
            )
        );
        if (input.control == id
            && float.TryParse(input.value, NumberStyles.Float, CultureInfo.InvariantCulture, out float candidate)
            && float.IsFinite(candidate)
        ) {
            assign(Math.Clamp(candidate, minimum, maximum));
            changed = true;
        }
    }

    internal void Vector(
        string label,
        Vector2 value,
        Action<Vector2> assign,
        float minimum = float.MinValue,
        float maximum = float.MaxValue
    ) {
        Float(label + " X", value.x, x => assign(new Vector2(x, value.y)), minimum, maximum);
        Float(label + " Y", value.y, y => assign(new Vector2(value.x, y)), minimum, maximum);
    }

    internal void Choice<T>(
        string label,
        T value,
        Action<T> assign
    ) where T : struct, Enum
    {
        T[] values = Enum.GetValues<T>();
        int index = Array.IndexOf(values, value);
        if (Index(label, ref index, values.Select(static item => Spaced(item.ToString())).ToArray()))
        {
            assign(values[index]);
            changed = true;
        }
    }

    internal bool Index(
        string label,
        ref int index,
        string[] options
    ) {
        string id = Identify(label);
        items.Add(new AssetEditorItem(id, "choice", label, index.ToString(CultureInfo.InvariantCulture), options: options));
        if (input.control != id || !int.TryParse(input.value, out int selected) || (uint)selected >= (uint)options.Length)
        {
            return false;
        }
        index = selected;
        return true;
    }

    internal void Asset<T>(
        string label,
        T? value,
        Action<T?> assign
    ) where T : AssetObject
    {
        IReadOnlyList<AssetEditorChoice> choices = frame.Choices<T>();
        string id = Identify(label);
        items.Add(
            new AssetEditorItem(
                id,
                "asset",
                label,
                options: ["None", .. choices.Select(static choice => choice.path)],
                assetID: value?.identity.persistentID ?? Guid.Empty,
                choices: [Guid.Empty, .. choices.Select(static choice => choice.id)]
            )
        );
        if (input.control == id)
        {
            assign(frame.Find<T>(input.reference));
            changed = true;
        }
    }

    /// <summary>
    /// Adds a texture picker followed by a centered thumbnail of the assigned image.
    /// </summary>
    internal void Texture(
        string label,
        TextureAsset? value,
        Action<TextureAsset?> assign
    ) {
        Asset(label, value, assign);
        Thumbnail(value, THUMBNAIL_SIZE);
    }

    /// <summary>
    /// Adds a color swatch with a hexadecimal RGBA field and an alpha slider.
    /// </summary>
    internal void Tint(
        string label,
        Color value,
        Action<Color> assign
    ) {
        (byte r, byte g, byte b, byte a) = value.ToBytes();
        string hex = $"#{r:X2}{g:X2}{b:X2}";
        Canvas(SWATCH_HEIGHT);
        items.Add(new AssetEditorItem(Identify("swatch"), "fill", string.Empty, $"#{a:X2}{r:X2}{g:X2}{b:X2}", [0f, 2f, width, SWATCH_HEIGHT - 4f]));
        items.Add(new AssetEditorItem(Identify("swatch-border"), "rect", string.Empty, "#FF5A5D63", [0f, 2f, width, SWATCH_HEIGHT - 4f]));
        EndCanvas();
        string id = Identify(label);
        items.Add(new AssetEditorItem(id, "text", label, hex));
        if (input.control == id && TryParseHex(input.value, value.a, out Color parsed))
        {
            assign(parsed);
            changed = true;
        }
        Float(label + " Alpha", value.a, alpha => assign(new Color(value.r, value.g, value.b, alpha)), 0f, 1f, slider: true);
    }

    internal void Thumbnail(
        TextureAsset? texture,
        float size
    ) {
        if (texture is null || texture.isMissing)
        {
            return;
        }
        size = Math.Min(width, size);
        Canvas(size);
        Image(texture, (width - size) / 2f, 0f, size, size);
        EndCanvas();
    }

    internal void Canvas(float height)
        => items.Add(new AssetEditorItem(Identify("canvas"), "canvas", string.Empty, bounds: [width, height]));

    internal void EndCanvas() => items.Add(new AssetEditorItem(Identify("end"), "end", string.Empty));

    /// <summary>
    /// Draws a texture letterboxed inside a canvas rectangle and returns the rectangle the image covers.
    /// </summary>
    internal Rect Image(
        TextureAsset texture,
        float x,
        float y,
        float boxWidth,
        float boxHeight
    ) {
        float w = Math.Max(1, texture.width);
        float h = Math.Max(1, texture.height);
        float scale = Math.Min(boxWidth / w, boxHeight / h);
        var area = new Rect(x + (boxWidth - w * scale) / 2f, y + (boxHeight - h * scale) / 2f, w * scale, h * scale);
        items.Add(
            new AssetEditorItem(
                Identify("image"),
                "image",
                string.Empty,
                bounds: [area.x, area.y, area.width, area.height],
                assetID: texture.identity.persistentID
            )
        );
        return area;
    }

    internal void Outline(
        Rect area,
        string color
    ) => items.Add(new AssetEditorItem(Identify("outline"), "rect", string.Empty, color, [area.x, area.y, area.width, area.height]));

    internal void Caption(
        string label,
        float x,
        float y,
        float captionWidth
    ) => items.Add(new AssetEditorItem(Identify("caption"), "caption", label, "#FFBBBDC0", [x, y, captionWidth, 16f]));

    internal static string Spaced(string name)
    {
        var builder = new System.Text.StringBuilder(name.Length + 4);
        for (int index = 0; index < name.Length; index++)
        {
            if (index > 0 && char.IsUpper(name[index]) && !char.IsUpper(name[index - 1]))
            {
                builder.Append(' ');
            }
            builder.Append(name[index]);
        }
        return builder.ToString();
    }

    internal static bool TryParseHex(
        string text,
        float alpha,
        out Color color
    ) {
        color = default;
        string digits = (text ?? string.Empty).Trim().TrimStart('#');
        if (digits.Length is not (6 or 8)
            || !uint.TryParse(digits, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint packed)
        ) {
            return false;
        }
        if (digits.Length == 8)
        {
            alpha = (packed & 0xFF) / 255f;
            packed >>= 8;
        }
        color = new Color((packed >> 16 & 0xFF) / 255f, (packed >> 8 & 0xFF) / 255f, (packed & 0xFF) / 255f, alpha);
        return true;
    }

    private string Identify(string label)
    {
        string path = m_section + "/" + label;
        int index = m_fields.GetValueOrDefault(path);
        m_fields[path] = index + 1;
        return index == 0 ? path : path + "/" + index;
    }
}
