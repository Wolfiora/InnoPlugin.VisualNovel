using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using InnoEditor.Assets;
using InnoEngine.Mathematics;
using InnoEngine.Rendering;

namespace InnoPlugin.VisualNovel.Stage.Editor;

/// <summary>
/// Edits Stage Character assets: identity, the expression list with thumbnails, stage placement and the avatar crop.
/// The same edits are available to the Editor CLI as asset commands.
/// </summary>
[AssetEditor(typeof(StageCharacterAsset))]
public sealed class StageCharacterAssetEditor : IAssetCommandProvider
{
    private const float ROW_HEIGHT = 72f;
    private const float CROP_PREVIEW_HEIGHT = 220f;
    private const string CROP_COLOR = "#FF4C9AFF";
    private const string FRAME_COLOR = "#FF5A5D63";

    /// <inheritdoc/>
    public IReadOnlyList<AssetCommand> GetCommands(Type assetType)
        => [
            new AssetCommand(
                "set-identity",
                "Set the display name and the name color (hexadecimal #RRGGBB or #RRGGBBAA).",
                new AssetCommandParameter("name", "text"),
                new AssetCommandParameter("color", "text")
            ),
            new AssetCommand(
                "set-expression",
                "Add an expression or reuse a texture this character already references (asset path or ID); empty adds it without a texture.",
                new AssetCommandParameter("expression", "text"),
                new AssetCommandParameter("texture", "text")
            ),
            new AssetCommand(
                "rename-expression",
                "Rename an existing expression.",
                new AssetCommandParameter("expression", "text"),
                new AssetCommandParameter("name", "text")
            ),
            new AssetCommand(
                "remove-expression",
                "Remove an expression by name.",
                new AssetCommandParameter("expression", "text")
            ),
            new AssetCommand(
                "set-default-expression",
                "Choose the expression shown when none is requested.",
                new AssetCommandParameter("expression", "text")
            ),
            new AssetCommand(
                "set-placement",
                "Set the portrait pivot (0-1), pixels per unit (0 uses the project setting) and the anchor offset in world units.",
                new AssetCommandParameter("pivotX", "number"),
                new AssetCommandParameter("pivotY", "number"),
                new AssetCommandParameter("pixelsPerUnit", "number"),
                new AssetCommandParameter("offsetX", "number"),
                new AssetCommandParameter("offsetY", "number")
            ),
            new AssetCommand(
                "set-avatar-crop",
                "Set the normalized avatar rectangle measured from the bottom-left corner of the portrait.",
                new AssetCommandParameter("x", "number"),
                new AssetCommandParameter("y", "number"),
                new AssetCommandParameter("width", "number"),
                new AssetCommandParameter("height", "number")
            )
        ];

    /// <inheritdoc/>
    public AssetCommandResult Execute(
        AssetEditorFrame context,
        string id,
        IReadOnlyDictionary<string, string> input
    ) {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(input);
        var character = (StageCharacterAsset)context.asset;

        float Number(string key)
        {
            float number = float.Parse(input[key], NumberStyles.Float, CultureInfo.InvariantCulture);
            return float.IsFinite(number) ? number : throw new ArgumentException($"Expected a finite number for {key}.");
        }

        switch (id)
        {
            case "set-identity":
                character.displayName = input["name"];
                if (!string.IsNullOrWhiteSpace(input["color"]))
                {
                    character.nameColor = StageForm.TryParseHex(input["color"], 1f, out Color color)
                                          ? color
                                          : throw new ArgumentException("Use a #RRGGBB or #RRGGBBAA color.");
                }
                break;
            case "set-expression":
                character.SetExpression(input["expression"], FindTexture(context, input["texture"]));
                break;
            case "rename-expression":
                Rename(character, input["expression"], input["name"]);
                break;
            case "remove-expression":
                if (!character.RemoveExpression(input["expression"]))
                {
                    throw new ArgumentException($"The character has no expression named '{input["expression"]}'.");
                }
                break;
            case "set-default-expression":
                if (!character.TryGetExpression(input["expression"], out StageExpression expression))
                {
                    throw new ArgumentException($"The character has no expression named '{input["expression"]}'.");
                }
                character.defaultExpression = expression.name;
                break;
            case "set-placement":
                character.pivot = new Vector2(Math.Clamp(Number("pivotX"), 0f, 1f), Math.Clamp(Number("pivotY"), 0f, 1f));
                character.pixelsPerUnit = Number("pixelsPerUnit");
                character.anchorOffset = new Vector2(Number("offsetX"), Number("offsetY"));
                break;
            case "set-avatar-crop":
                character.avatarCrop = new Rect(Number("x"), Number("y"), Number("width"), Number("height"));
                break;
            default:
                throw new ArgumentException("This command does not apply to a Stage Character.", nameof(id));
        }
        return new AssetCommandResult(id, context.Encode(character));
    }

    /// <inheritdoc/>
    public AssetEditorPage Edit(AssetEditorFrame context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var character = (StageCharacterAsset)context.asset;
        var form = new StageForm(context);

        form.Heading("Identity");
        form.Text("Display Name", character.displayName, value => character.displayName = value);
        form.Tint("Name Color", character.nameColor, value => character.nameColor = value);

        DrawExpressions(form, character);

        form.Heading("Stage Placement");
        form.Vector("Pivot", character.pivot, value => character.pivot = value, 0f, 1f);
        form.Float("Pixels Per Unit", character.pixelsPerUnit, value => character.pixelsPerUnit = value, 0f);
        form.Vector("Anchor Offset", character.anchorOffset, value => character.anchorOffset = value);
        form.Hint("Pivot (0.5, 0) stands the portrait on the stage baseline. Pixels Per Unit 0 uses the project setting.");

        DrawAvatar(form, character);

        byte[]? replacement = form.changed && !context.readOnly && context.input.control.Length != 0
                              ? context.Encode(character)
                              : null;
        return new AssetEditorPage(form.items.ToArray(), replacement);
    }

    private static void DrawExpressions(
        StageForm form,
        StageCharacterAsset character
    ) {
        form.Heading("Expressions");
        StageExpression[] expressions = character.expressions;
        if (expressions.Length == 0)
        {
            form.Hint("Add an expression and assign its portrait texture. Scripts select expressions by name.");
        }
        for (int index = 0; index < expressions.Length; index++)
        {
            int slot = index;
            StageExpression expression = expressions[index];
            bool isDefault = string.Equals(expression.name, character.defaultExpression, StringComparison.OrdinalIgnoreCase);
            if (expression.texture is { isMissing: false } texture)
            {
                form.Canvas(ROW_HEIGHT);
                form.Outline(form.Image(texture, 0f, 0f, ROW_HEIGHT, ROW_HEIGHT), FRAME_COLOR);
                form.Caption(expression.name + (isDefault ? "  (Default)" : string.Empty), ROW_HEIGHT + 10f, 12f, form.width - ROW_HEIGHT - 10f);
                form.Caption($"{texture.width} x {texture.height}", ROW_HEIGHT + 10f, 34f, form.width - ROW_HEIGHT - 10f);
                form.EndCanvas();
            }
            form.Text(
                $"Name {index + 1}",
                expression.name,
                value =>
                {
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        Rename(character, expression.name, value);
                    }
                }
            );
            form.Asset<TextureAsset>(
                $"Texture {index + 1}",
                expression.texture,
                value => Replace(character, slot, new StageExpression(expression.name, value))
            );
            if (form.Button($"Use '{expression.name}' As Default", !isDefault))
            {
                character.defaultExpression = expression.name;
                form.changed = true;
            }
            if (form.Button($"Remove '{expression.name}'"))
            {
                character.RemoveExpression(expression.name);
                form.changed = true;
                return;
            }
        }
        if (form.Button("Add Expression"))
        {
            character.SetExpression(UniqueName(character), null);
            form.changed = true;
        }
    }

    private static void DrawAvatar(
        StageForm form,
        StageCharacterAsset character
    ) {
        form.Heading("Avatar");
        Rect crop = character.avatarCrop;
        if (character.ResolveTexture(null) is { isMissing: false } texture)
        {
            form.Canvas(CROP_PREVIEW_HEIGHT);
            Rect area = form.Image(texture, 0f, 0f, form.width, CROP_PREVIEW_HEIGHT);
            form.Outline(area, FRAME_COLOR);
            form.Outline(
                new Rect(
                    area.x + crop.x * area.width,
                    area.y + (1f - crop.y - crop.height) * area.height,
                    crop.width * area.width,
                    crop.height * area.height
                ),
                CROP_COLOR
            );
            form.EndCanvas();
        }
        else
        {
            form.Hint("Assign a texture to the default expression to preview the avatar crop.");
        }
        form.Float("Left", crop.x, value => character.avatarCrop = new Rect(value, crop.y, crop.width, crop.height), 0f, 1f, slider: true);
        form.Float("Bottom", crop.y, value => character.avatarCrop = new Rect(crop.x, value, crop.width, crop.height), 0f, 1f, slider: true);
        form.Float("Width", crop.width, value => character.avatarCrop = new Rect(crop.x, crop.y, value, crop.height), 0.01f, 1f, slider: true);
        form.Float("Height", crop.height, value => character.avatarCrop = new Rect(crop.x, crop.y, crop.width, value), 0.01f, 1f, slider: true);
        form.Hint("The blue frame is the region used for dialogue avatars and thumbnails.");
    }

    private static void Rename(
        StageCharacterAsset character,
        string current,
        string replacement
    ) {
        ArgumentException.ThrowIfNullOrWhiteSpace(replacement);
        string trimmed = replacement.Trim();
        StageExpression[] expressions = character.expressions;
        int index = Array.FindIndex(expressions, item => string.Equals(item.name, current?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            throw new ArgumentException($"The character has no expression named '{current}'.");
        }
        if (expressions.Where((_, other) => other != index).Any(item => string.Equals(item.name, trimmed, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException($"The character already has an expression named '{trimmed}'.");
        }
        bool wasDefault = string.Equals(expressions[index].name, character.defaultExpression, StringComparison.OrdinalIgnoreCase);
        Replace(character, index, new StageExpression(trimmed, expressions[index].texture));
        if (wasDefault)
        {
            character.defaultExpression = trimmed;
        }
    }

    private static void Replace(
        StageCharacterAsset character,
        int index,
        StageExpression expression
    ) {
        StageExpression[] expressions = character.expressions;
        expressions[index] = expression;
        character.expressions = expressions;
    }

    private static string UniqueName(StageCharacterAsset character)
    {
        for (int number = character.expressions.Length + 1;; number++)
        {
            string candidate = "Expression " + number.ToString(CultureInfo.InvariantCulture);
            if (!character.TryGetExpression(candidate, out _))
            {
                return candidate;
            }
        }
    }

    private static TextureAsset? FindTexture(
        AssetEditorFrame context,
        string reference
    ) {
        if (string.IsNullOrWhiteSpace(reference))
        {
            return null;
        }
        string trimmed = reference.Trim();
        foreach (AssetEditorChoice choice in context.Choices<TextureAsset>())
        {
            if (string.Equals(choice.path, trimmed, StringComparison.OrdinalIgnoreCase)
                || Guid.TryParse(trimmed, out Guid id) && choice.id == id
            ) {
                // The host only loads assets this document already references, plus the one picked in the Inspector.
                return context.Find<TextureAsset>(choice.id)
                       ?? throw new InvalidOperationException(
                           $"'{choice.path}' is not referenced by this character yet. Pick it once in the Inspector; "
                           + "the Editor only loads textures a document already references for asset commands."
                       );
            }
        }
        throw new ArgumentException($"No texture asset matches '{reference}'.");
    }
}
