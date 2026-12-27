using System;
using System.Linq;
using System.Text;
using InnoEditor.Authoring;

namespace InnoPlugin.VisualNovel.UI.Editor;

/// <summary>
/// Lists the widgets, preset screens, built-in themes and anchor presets of the UI kit for command-line clients.
/// </summary>
public sealed class UIKitCatalogQuery : IAuthoringTextQuery
{
    private static readonly Type[] WIDGETS =
    [
        typeof(UIPanel), typeof(UIImage), typeof(UILabel), typeof(UIButton),
        typeof(UIToggle), typeof(UISlider), typeof(UIList)
    ];

    private static readonly Type[] SCREENS =
    [
        typeof(DialogueBox), typeof(ChoiceMenu), typeof(TitleScreen), typeof(SaveLoadScreen),
        typeof(BacklogScreen), typeof(SettingsScreen), typeof(GalleryScreen), typeof(ConfirmDialog),
        typeof(ToastNotification), typeof(LoadingScreen)
    ];

    /// <inheritdoc/>
    public AuthoringTextQuery query => new(
        "visual-novel-ui/catalog",
        "Lists UI kit component types, built-in themes and anchor presets. Add a type to a child of a UI Canvas object with inspector/add-component."
    );

    /// <inheritdoc/>
    public string Capture()
    {
        var text = new StringBuilder();
        text.AppendLine("root: " + typeof(UICanvas).FullName);
        text.AppendLine("widgets: " + string.Join(", ", WIDGETS.Select(type => type.FullName)));
        text.AppendLine("screens: " + string.Join(", ", SCREENS.Select(type => type.FullName)));
        text.AppendLine("themes: " + string.Join(", ", Enum.GetNames<UIBuiltInTheme>()));
        text.AppendLine("anchor presets: " + "set horizontalAnchorName (Left, Center, Right, Stretch) and verticalAnchorName (Top, Middle, Bottom, Stretch)");
        text.AppendLine("reference size: " + UICanvas.REFERENCE_WIDTH + " x " + UICanvas.REFERENCE_HEIGHT);
        return text.ToString();
    }
}
