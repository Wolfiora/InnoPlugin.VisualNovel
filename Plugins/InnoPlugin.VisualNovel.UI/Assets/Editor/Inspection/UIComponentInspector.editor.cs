using System;
using InnoEditor.Assets;

namespace InnoPlugin.VisualNovel.UI.Editor;

/// <summary>
/// Presents UI kit components in the Inspector; the Editor owns identity, validation and History.
/// </summary>
[ElementEditor(typeof(UICanvas))]
[ElementEditor(typeof(UIPanel))]
[ElementEditor(typeof(UIImage))]
[ElementEditor(typeof(UILabel))]
[ElementEditor(typeof(UIButton))]
[ElementEditor(typeof(UIToggle))]
[ElementEditor(typeof(UISlider))]
[ElementEditor(typeof(UIList))]
[ElementEditor(typeof(DialogueBox))]
[ElementEditor(typeof(ChoiceMenu))]
[ElementEditor(typeof(TitleScreen))]
[ElementEditor(typeof(SaveLoadScreen))]
[ElementEditor(typeof(BacklogScreen))]
[ElementEditor(typeof(SettingsScreen))]
[ElementEditor(typeof(GalleryScreen))]
[ElementEditor(typeof(ConfirmDialog))]
[ElementEditor(typeof(ToastNotification))]
[ElementEditor(typeof(LoadingScreen))]
public sealed class UIComponentInspector : IElementEditor
{
    private static readonly (string label, UIHorizontalAnchor horizontal, UIVerticalAnchor vertical)[] PRESETS =
    [
        ("Custom", default, default),
        ("Top Left", UIHorizontalAnchor.Left, UIVerticalAnchor.Top),
        ("Top", UIHorizontalAnchor.Center, UIVerticalAnchor.Top),
        ("Top Right", UIHorizontalAnchor.Right, UIVerticalAnchor.Top),
        ("Left", UIHorizontalAnchor.Left, UIVerticalAnchor.Middle),
        ("Center", UIHorizontalAnchor.Center, UIVerticalAnchor.Middle),
        ("Right", UIHorizontalAnchor.Right, UIVerticalAnchor.Middle),
        ("Bottom Left", UIHorizontalAnchor.Left, UIVerticalAnchor.Bottom),
        ("Bottom", UIHorizontalAnchor.Center, UIVerticalAnchor.Bottom),
        ("Bottom Right", UIHorizontalAnchor.Right, UIVerticalAnchor.Bottom),
        ("Stretch Horizontal", UIHorizontalAnchor.Stretch, UIVerticalAnchor.Middle),
        ("Stretch Vertical", UIHorizontalAnchor.Center, UIVerticalAnchor.Stretch),
        ("Stretch", UIHorizontalAnchor.Stretch, UIVerticalAnchor.Stretch)
    ];

    /// <inheritdoc/>
    public AssetEditorPage Edit(
        AssetEditorFrame frame,
        object element
    ) {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(element);
        var form = new UIForm(frame);
        bool changed = false;
        form.Properties(
            element,
            name => {
                if (name == nameof(UIElement.horizontalAnchorName) && element is UIElement widget)
                {
                    changed = DrawAnchorPreset(form, widget);
                }
            }
        );
        byte[]? replacement = (changed || form.changed) && !frame.readOnly ? frame.EncodeElement(element) : null;
        return new AssetEditorPage(form.items.ToArray(), replacement);
    }

    private static bool DrawAnchorPreset(
        UIForm form,
        UIElement widget
    ) {
        int index = Array.FindIndex(
            PRESETS,
            1,
            preset => preset.horizontal == widget.horizontalAnchor && preset.vertical == widget.verticalAnchor
        );
        index = Math.Max(index, 0);
        string[] labels = Array.ConvertAll(PRESETS, preset => preset.label);
        if (!form.Index("Anchor Preset", ref index, labels) || index == 0)
        {
            return false;
        }
        widget.horizontalAnchor = PRESETS[index].horizontal;
        widget.verticalAnchor = PRESETS[index].vertical;
        return true;
    }
}
