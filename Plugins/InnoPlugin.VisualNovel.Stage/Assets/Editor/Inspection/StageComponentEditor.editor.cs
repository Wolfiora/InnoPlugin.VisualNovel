using System;
using System.Linq;
using InnoEditor.Assets;

using InnoEngine.Mathematics;

namespace InnoPlugin.VisualNovel.Stage.Editor;

/// <summary>
/// Draws the Inspector sections of every Stage component.
/// </summary>
[ElementEditor(typeof(StageCamera))]
[ElementEditor(typeof(StageLayer))]
[ElementEditor(typeof(StageBackground))]
[ElementEditor(typeof(StageSprite))]
[ElementEditor(typeof(StageCharacter))]
[ElementEditor(typeof(StageVideo))]
public sealed class StageComponentEditor : IElementEditor
{
    /// <inheritdoc/>
    public AssetEditorPage Edit(
        AssetEditorFrame frame,
        object element
    ) {
        ArgumentNullException.ThrowIfNull(frame);
        var form = new StageForm(frame);
        switch (element)
        {
            case StageCamera camera:
                DrawCamera(form, camera);
                break;
            case StageLayer layer:
                DrawLayer(form, layer);
                break;
            case StageBackground background:
                form.Heading("Image");
                form.Texture("Texture", background.texture, value => background.texture = value);
                form.Choice("Fit Mode", background.fitMode, value => background.fitMode = value);
                if (background.texture is null)
                {
                    form.Hint("Assign a texture, or drag an image from the File Browser into the Scene View.");
                }
                DrawAppearance(form, background);
                break;
            case StageSprite sprite:
                form.Heading("Image");
                form.Texture("Texture", sprite.texture, value => sprite.texture = value);
                form.Vector("Pivot", sprite.pivot, value => sprite.pivot = value, 0f, 1f);
                form.Float("Pixels Per Unit", sprite.pixelsPerUnit, value => sprite.pixelsPerUnit = value, 0f);
                form.Hint("Pixels Per Unit 0 uses the Stage project setting.");
                DrawAppearance(form, sprite);
                break;
            case StageCharacter character:
                DrawCharacter(form, character);
                DrawAppearance(form, character);
                break;
            case StageVideo video:
                form.Heading("Frame Sheet");
                form.Texture("Sheet", video.sheet, value => video.sheet = value);
                form.Integer("Columns", video.columns, value => video.columns = value);
                form.Integer("Rows", video.rows, value => video.rows = value);
                form.Integer("Frame Count", video.frameCount, value => video.frameCount = value);
                form.Hint(
                    video.sheet is null
                    ? "Assign a frame sheet extracted from a video file. Frames run left to right, then top to bottom."
                    : $"Plays {video.totalFrames} frames in {video.duration:0.##} seconds. Frame Count 0 plays every cell."
                );
                form.Heading("Playback");
                form.Float("Frame Rate", video.frameRate, value => video.frameRate = value, 1f, 120f);
                form.Choice("Fit Mode", video.fitMode, value => video.fitMode = value);
                form.Toggle("Loop", video.loop, value => video.loop = value);
                form.Toggle("Play On Start", video.playOnStart, value => video.playOnStart = value);
                form.Toggle("Hide When Finished", video.hideWhenFinished, value => video.hideWhenFinished = value);
                DrawAppearance(form, video);
                break;
            default:
                throw new ArgumentException("The component has no Stage inspector.", nameof(element));
        }
        bool moved = element is StageVisual dragged && !frame.readOnly && ApplyGesture(frame.input, dragged);
        byte[]? replacement = (moved || form.changed) && !frame.readOnly ? frame.EncodeElement(element) : null;
        return new AssetEditorPage(form.items.ToArray(), replacement);
    }

    // The Scene View Move tool reports the stroke in local stage units; one completed stroke is one History step.
    private static bool ApplyGesture(
        AssetEditorInput input,
        StageVisual visual
    ) {
        if (input.control != StageSceneViewportContributor.MOVE_TOOL || input.path.Length < 2)
        {
            return false;
        }
        float deltaX = input.path[^1].x - input.path[0].x;
        float deltaY = input.path[^1].y - input.path[0].y;
        if (!float.IsFinite(deltaX) || !float.IsFinite(deltaY) || (deltaX == 0f && deltaY == 0f))
        {
            return false;
        }
        visual.offset = new Vector2(
            MathF.Round((visual.offset.x + deltaX) * 1000f) / 1000f,
            MathF.Round((visual.offset.y + deltaY) * 1000f) / 1000f
        );
        return true;
    }

    private static void DrawCamera(
        StageForm form,
        StageCamera camera
    ) {
        form.Heading("Output");
        form.Integer("Priority", camera.priority, value => camera.priority = value);
        form.Tint("Background", camera.clearColor, value => camera.clearColor = value);
        form.Heading("Framing");
        form.Choice("Fit", camera.fit, value => camera.fit = value);
        form.Float("Zoom", camera.zoom, value => camera.zoom = value, 0.05f, 20f);
        form.Hint("The camera frames the project's reference resolution. Move, rotate and zoom it in the Scene View.");
    }

    private static void DrawLayer(
        StageForm form,
        StageLayer layer
    ) {
        form.Heading("Layer");
        form.Integer("Order", layer.order, value => layer.order = value);
        form.Float("Distance", layer.distance, value => layer.distance = value, -0.9f, 1000f);
        form.Hint("Distance 0 moves with the camera plane. Larger values scroll slower; negative values scroll faster.");
        form.Heading("Appearance");
        form.Toggle("Visible", layer.visible, value => layer.visible = value);
        form.Tint("Tint", layer.tint, value => layer.tint = value);
        form.Float("Opacity", layer.opacity, value => layer.opacity = value, 0f, 1f, slider: true);
    }

    private static void DrawCharacter(
        StageForm form,
        StageCharacter character
    ) {
        form.Heading("Character");
        form.Asset("Character", character.character, value => character.character = value);
        if (character.character is { isMissing: false } asset)
        {
            string[] names = asset.expressionNames.ToArray();
            if (names.Length == 0)
            {
                form.Hint("This character has no expressions. Open the Character asset to add some.");
            }
            else
            {
                string[] options = ["Default", .. names];
                int index = Math.Max(0, Array.IndexOf(names, character.expression) + 1);
                if (form.Index("Expression", ref index, options))
                {
                    character.expression = index == 0 ? string.Empty : names[index - 1];
                    form.changed = true;
                }
                form.Thumbnail(asset.ResolveTexture(character.expression), 128f);
            }
        }
        else
        {
            form.Hint("Assign a Stage Character asset to display its portrait.");
        }
        form.Heading("Placement");
        form.Choice("Anchor", character.anchor, value => character.anchor = value);
        form.Hint("Left, Center and Right snap to the project's anchors. Custom keeps the Transform position.");
        form.Heading("Performance");
        form.Toggle("Dimmed", character.dimmed, value => character.dimmed = value);
        form.Toggle("Breathing", character.breathing, value => character.breathing = value);
        if (character.breathing)
        {
            form.Float("Breathing Amount", character.breathingAmount, value => character.breathingAmount = value, 0f, 0.1f);
            form.Float("Breathing Period", character.breathingPeriod, value => character.breathingPeriod = value, 0.1f, 60f);
        }
    }

    private static void DrawAppearance(
        StageForm form,
        StageVisual visual
    ) {
        form.Heading("Placement");
        form.Vector("Offset", visual.offset, value => visual.offset = value);
        form.Hint("Offset moves the image from the Transform position. Drag it with the Scene View Move tool.");
        form.Heading("Appearance");
        form.Toggle("Visible", visual.visible, value => visual.visible = value);
        form.Tint("Tint", visual.tint, value => visual.tint = value);
        form.Float("Opacity", visual.opacity, value => visual.opacity = value, 0f, 1f, slider: true);
        form.Toggle("Flip X", visual.flipX, value => visual.flipX = value);
        form.Toggle("Flip Y", visual.flipY, value => visual.flipY = value);
        form.Heading("Sorting");
        form.Integer("Order In Layer", visual.sortingOrder, value => visual.sortingOrder = value);
    }
}
