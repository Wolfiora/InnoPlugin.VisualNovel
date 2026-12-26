using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using InnoEditor.Annotations;
using InnoEditor.Assets;
using InnoEngine.Assets;
using InnoEngine.Audio;
using InnoEngine.Mathematics;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.UI.Editor;

/// <summary>
/// Builds one Inspector page from the serialized properties of a UI kit object, in declaration order.
/// </summary>
internal sealed class UIForm(AssetEditorFrame frame)
{
    private readonly Dictionary<string, int> m_fields = new(StringComparer.Ordinal);
    private static readonly string[] SUFFIXES = ["Name", "Hex", "Text"];
    private string m_section = string.Empty;

    internal List<AssetEditorItem> items { get; } = [];

    internal bool changed { get; private set; }

    private AssetEditorInput input => frame.input;

    internal void Heading(string label)
    {
        m_section = label;
        items.Add(new AssetEditorItem(Identify(label), "heading", label));
    }

    internal void Hint(string label) => items.Add(new AssetEditorItem(Identify("hint"), "label", label));

    internal bool Button(string label)
    {
        string id = Identify(label);
        items.Add(new AssetEditorItem(id, "button", label, enabled: !frame.readOnly));
        return !frame.readOnly && input.control == id && input.value == "click";
    }

    internal void Properties(
        object target,
        Action<string>? before = null
    ) {
        ArgumentNullException.ThrowIfNull(target);
        foreach (PropertyInfo property in Describe(target.GetType()))
        {
            if (property.GetCustomAttribute<HeaderAttribute>() is { } header)
            {
                Heading(header.title);
            }
            before?.Invoke(property.Name);
            Draw(target, property);
        }
    }

    internal bool Index(
        string label,
        ref int index,
        string[] options
    ) {
        string id = Identify(label);
        items.Add(
            new AssetEditorItem(id, "choice", label, index.ToString(CultureInfo.InvariantCulture), options: options, enabled: !frame.readOnly)
        );
        if (input.control != id || !int.TryParse(input.value, out int selected) || (uint)selected >= (uint)options.Length)
        {
            return false;
        }
        index = selected;
        return true;
    }

    internal static void Copy(
        object source,
        object target
    ) {
        foreach (PropertyInfo property in Describe(target.GetType()))
        {
            property.SetValue(target, property.GetValue(source));
        }
    }

    internal static string Words(string name)
    {
        var text = new StringBuilder(name.Length + 4);
        for (int index = 0; index < name.Length; index++)
        {
            char letter = name[index];
            if (index == 0)
            {
                text.Append(char.ToUpperInvariant(letter));
                continue;
            }
            if (char.IsUpper(letter) && !char.IsUpper(name[index - 1]))
            {
                text.Append(' ');
            }
            text.Append(letter);
        }
        return text.ToString();
    }

    private static IEnumerable<PropertyInfo> Describe(Type type)
    {
        var chain = new List<Type>();
        for (Type? current = type; current is not null && current != typeof(object); current = current.BaseType)
        {
            if (current.Namespace == typeof(UIElement).Namespace)
            {
                chain.Insert(0, current);
            }
        }
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly;
        return chain.SelectMany(
            owner => owner.GetProperties(FLAGS)
                .Where(property => property.CanRead && property.CanWrite && property.IsDefined(typeof(SerializablePropertyAttribute), true))
                .OrderBy(property => property.MetadataToken)
        );
    }

    private void Draw(
        object target,
        PropertyInfo property
    ) {
        string label = property.GetCustomAttribute<InspectorNameAttribute>()?.name ?? Words(property.Name);
        RangeAttribute? range = property.GetCustomAttribute<RangeAttribute>();
        property = Typed(property);
        object? current = property.GetValue(target);
        Type type = property.PropertyType;
        switch (current)
        {
            case bool flag:
                if (Toggle(label, ref flag)) Apply(flag);
                break;
            case int integer:
                if (Number(label, ref integer, range)) Apply(integer);
                break;
            case float scalar:
                if (Number(label, ref scalar, range)) Apply(scalar);
                break;
            case string text:
                if (Text(label, ref text)) Apply(text);
                break;
            case Vector2 vector:
                if (Number(label + " X", ref vector.x, null) | Number(label + " Y", ref vector.y, null)) Apply(vector);
                break;
            case Color color:
                if (Tint(label, ref color)) Apply(color);
                break;
            case Enum option:
                Array values = Enum.GetValues(type);
                int index = Array.IndexOf(values, option);
                if (Index(label, ref index, Enum.GetNames(type).Select(Words).ToArray())) Apply(values.GetValue(index));
                break;
            case string[] lines:
                string joined = string.Join(" | ", lines);
                if (Text(label, ref joined))
                {
                    Apply(joined.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
                }
                break;
            default:
                if (typeof(UITheme).IsAssignableFrom(type))
                {
                    UITheme? theme = current as UITheme;
                    if (Asset(label, ref theme)) Apply(theme);
                }
                else if (typeof(AudioClipAsset).IsAssignableFrom(type))
                {
                    AudioClipAsset? clip = current as AudioClipAsset;
                    if (Asset(label, ref clip)) Apply(clip);
                }
                break;
        }

        void Apply(object? replacement)
        {
            if (frame.readOnly) return;
            property.SetValue(target, replacement);
            changed = true;
        }
    }

    // Enum, color and list values are serialized as text so command-line clients can edit them;
    // the Inspector edits the typed property that the text form mirrors.
    private static PropertyInfo Typed(PropertyInfo property)
    {
        if (property.PropertyType != typeof(string))
        {
            return property;
        }
        foreach (string suffix in SUFFIXES)
        {
            if (property.Name.EndsWith(suffix, StringComparison.Ordinal)
                && property.DeclaringType!.GetProperty(property.Name[..^suffix.Length]) is { CanWrite: true } typed
                && typed.PropertyType != typeof(string)
            ) {
                return typed;
            }
        }
        return property;
    }

    private bool Toggle(
        string label,
        ref bool value
    ) {
        string id = Identify(label);
        items.Add(new AssetEditorItem(id, "toggle", label, value ? "true" : "false", enabled: !frame.readOnly));
        if (input.control != id || !bool.TryParse(input.value, out bool candidate))
        {
            return false;
        }
        value = candidate;
        return true;
    }

    private bool Number(
        string label,
        ref int value,
        RangeAttribute? range
    ) {
        float scalar = value;
        if (!Number(label, ref scalar, range))
        {
            return false;
        }
        value = (int)MathF.Round(scalar);
        return true;
    }

    private bool Number(
        string label,
        ref float value,
        RangeAttribute? range
    ) {
        float minimum = range is null ? float.MinValue : (float)range.minimum;
        float maximum = range is null ? float.MaxValue : (float)range.maximum;
        string id = Identify(label);
        items.Add(
            new AssetEditorItem(
                id,
                range is not null && maximum - minimum <= 10f ? "slider" : "number",
                label,
                value.ToString(CultureInfo.InvariantCulture),
                [minimum, maximum],
                enabled: !frame.readOnly
            )
        );
        if (input.control != id
            || !float.TryParse(input.value, CultureInfo.InvariantCulture, out float candidate)
            || !float.IsFinite(candidate)
        ) {
            return false;
        }
        value = Math.Clamp(candidate, minimum, maximum);
        return true;
    }

    private bool Text(
        string label,
        ref string value
    ) {
        string id = Identify(label);
        items.Add(new AssetEditorItem(id, "text", label, value ?? string.Empty, enabled: !frame.readOnly));
        if (input.control != id)
        {
            return false;
        }
        value = input.value;
        return true;
    }

    // Colors are edited as #RRGGBBAA text because the host page has no color field.
    private bool Tint(
        string label,
        ref Color value
    ) {
        string hex = UIColorCode.Format(value);
        if (!Text(label, ref hex) || !UIColorCode.TryParse(hex, out Color parsed))
        {
            return false;
        }
        value = parsed;
        return true;
    }

    private bool Asset<T>(
        string label,
        ref T? value
    ) where T : AssetObject
    {
        IReadOnlyList<AssetEditorChoice> choices = frame.Choices<T>();
        string id = Identify(label);
        items.Add(
            new AssetEditorItem(
                id,
                "asset",
                label,
                options: ["None", .. choices.Select(choice => choice.path)],
                enabled: !frame.readOnly,
                assetID: value?.identity.persistentID ?? Guid.Empty,
                choices: [Guid.Empty, .. choices.Select(choice => choice.id)]
            )
        );
        if (input.control != id)
        {
            return false;
        }
        value = frame.Find<T>(input.reference);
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
