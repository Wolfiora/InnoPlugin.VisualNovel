using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

using InnoEditor.Assets;

using InnoEngine.Assets;
using InnoEngine.Rendering;

namespace InnoPlugin.VisualNovel.Editor;

/// <summary>
/// Builds host-rendered Inspector rows for the suite components and reports which row the user edited.
/// </summary>
internal sealed class NovelForm(AssetEditorFrame frame)
{
    private const float THUMBNAIL_SIZE = 96f;
    private readonly Dictionary<string, int> m_fields = new(StringComparer.Ordinal);
    private string m_section = string.Empty;

    internal List<AssetEditorItem> items { get; } = [];

    internal bool changed { get; private set; }

    private AssetEditorInput input => frame.input;

    private float width => Math.Max(90f, input.width);

    internal void Heading(string label)
    {
        m_section = label;
        items.Add(new AssetEditorItem(Identify(label), "heading", label));
    }

    internal void Hint(string label) => items.Add(new AssetEditorItem(Identify("hint"), "label", label));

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

    internal void Float(
        string label,
        float value,
        Action<float> assign,
        float minimum
    ) {
        string id = Identify(label);
        items.Add(
            new AssetEditorItem(
                id,
                "number",
                label,
                value.ToString("0.###", CultureInfo.InvariantCulture),
                [minimum, float.MaxValue]
            )
        );
        if (input.control == id
            && float.TryParse(input.value, NumberStyles.Float, CultureInfo.InvariantCulture, out float candidate)
            && float.IsFinite(candidate)
        ) {
            assign(Math.Max(candidate, minimum));
            changed = true;
        }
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
        if (value is null || value.isMissing)
        {
            return;
        }

        float size = Math.Min(width, THUMBNAIL_SIZE);
        float w = Math.Max(1, value.width);
        float h = Math.Max(1, value.height);
        float scale = Math.Min(size / w, size / h);
        items.Add(new AssetEditorItem(Identify("canvas"), "canvas", string.Empty, bounds: [width, size]));
        items.Add(
            new AssetEditorItem(
                Identify("image"),
                "image",
                string.Empty,
                bounds: [(width - w * scale) / 2f, (size - h * scale) / 2f, w * scale, h * scale],
                assetID: value.identity.persistentID
            )
        );
        items.Add(new AssetEditorItem(Identify("end"), "end", string.Empty));
    }

    private string Identify(string label)
    {
        string path = m_section + "/" + label;
        int index = m_fields.GetValueOrDefault(path);
        m_fields[path] = index + 1;
        return index == 0 ? path : path + "/" + index;
    }
}
