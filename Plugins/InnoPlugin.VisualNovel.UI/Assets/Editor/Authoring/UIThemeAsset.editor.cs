using InnoEditor.Assets;

namespace InnoPlugin.VisualNovel.UI.Editor;

/// <summary>
/// Imports authored theme sources as theme assets.
/// </summary>
[AssetImporter("innoplugin.visualnovel.ui.theme-importer")]
internal sealed class UIThemeImporter() : NativeAssetImporter<UITheme>(".iuitheme");

/// <summary>
/// Creates a theme source that starts from the default built-in palette.
/// </summary>
[AssetCreationMenu(
    "innoplugin.visualnovel.ui.theme",
    "Visual Novel/UI Theme",
    ".iuitheme",
    "New UI Theme",
    groupOrder: 320,
    itemOrder: 100,
    separatorBeforeGroup: true
)]
public sealed class UIThemeCreationTemplate : AssetCreationTemplate<UITheme>;
