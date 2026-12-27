using System;
using System.Globalization;
using InnoEditor.Assets;
using InnoEngine.Mathematics;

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
    private const float MINIMUM_SIZE = 8f;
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
        bool changed = element is UIElement dragged && !frame.readOnly && ApplyGesture(frame.input, dragged);
        form.Properties(
            element,
            name => {
                if (name == nameof(UIElement.horizontalAnchorName) && element is UIElement widget)
                {
                    changed |= DrawAnchorPreset(form, widget);
                }
            }
        );
        byte[]? replacement = (changed || form.changed) && !frame.readOnly ? frame.EncodeElement(element) : null;
        return new AssetEditorPage(form.items.ToArray(), replacement);
    }

    // Scene View tools report the stroke in reference pixels; one completed stroke is one History step.
    private static bool ApplyGesture(
        AssetEditorInput input,
        UIElement widget
    ) {
        if (input.path.Length < 2)
        {
            return false;
        }
        float deltaX = input.path[^1].x - input.path[0].x;
        float deltaY = input.path[^1].y - input.path[0].y;
        if (MathF.Abs(deltaX) < 0.5f && MathF.Abs(deltaY) < 0.5f)
        {
            return false;
        }
        if (input.control == UISceneViewportContributor.MOVE_TOOL)
        {
            widget.offset = new Vector2(MathF.Round(widget.offset.x + deltaX), MathF.Round(widget.offset.y + deltaY));
            return true;
        }
        string[] parts = input.control.Split('/');
        if (parts.Length != 4 || !input.control.StartsWith(UISceneViewportContributor.RESIZE_TOOL + "/", StringComparison.Ordinal)
            || !int.TryParse(parts[2], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int signX)
            || !int.TryParse(parts[3], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int signY)
        ) {
            return false;
        }
        Vector2 size = widget.size;
        var resized = new Vector2(
            MathF.Round(MathF.Max(MINIMUM_SIZE, size.x + signX * deltaX)),
            MathF.Round(MathF.Max(MINIMUM_SIZE, size.y + signY * deltaY))
        );
        // The opposite edge stays in place, so the center follows half of the applied change.
        widget.offset = new Vector2(
            widget.offset.x + signX * (resized.x - size.x) * 0.5f,
            widget.offset.y + signY * (resized.y - size.y) * 0.5f
        );
        widget.size = resized;
        return true;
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
