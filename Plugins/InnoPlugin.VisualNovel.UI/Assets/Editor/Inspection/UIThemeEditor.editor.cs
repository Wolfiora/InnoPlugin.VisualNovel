using System;
using InnoEditor.Assets;

namespace InnoPlugin.VisualNovel.UI.Editor;

/// <summary>
/// Edits a theme asset in the Inspector and offers the built-in palettes as starting points.
/// </summary>
[AssetEditor(typeof(UITheme))]
public sealed class UIThemeEditor : IAssetEditor
{
    /// <inheritdoc/>
    public AssetEditorPage Edit(AssetEditorFrame context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var theme = (UITheme)context.asset;
        var form = new UIForm(context);
        form.Heading("Start From");
        form.Hint("Copy a built-in palette into this theme, then adjust it below. Colors use #RRGGBBAA.");
        bool changed = false;
        foreach (UIBuiltInTheme preset in Enum.GetValues<UIBuiltInTheme>())
        {
            if (form.Button("Use " + UIForm.Words(preset.ToString())))
            {
                UIForm.Copy(UITheme.CreateBuiltIn(preset), theme);
                changed = true;
            }
        }
        form.Properties(theme);
        byte[]? replacement = (changed || form.changed) && !context.readOnly ? context.Encode(theme) : null;
        return new AssetEditorPage(form.items.ToArray(), replacement);
    }
}
