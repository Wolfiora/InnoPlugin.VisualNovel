using System;
using System.Collections.Generic;

using InnoEditor.Assets;

namespace InnoPlugin.VisualNovel.Stage.Editor;

/// <summary>
/// Draws the Stage pages of the Project Settings window.
/// </summary>
[ElementEditor(typeof(StageProjectSettings))]
public sealed class StageProjectSettingsEditor : IElementEditor
{
    private const string FRAME = "Project/Visual Novel/Stage/Reference Frame";
    private const string CHARACTERS = "Project/Visual Novel/Stage/Characters";
    private const string TRANSITIONS = "Project/Visual Novel/Stage/Default Transitions";

    /// <summary>
    /// Gets the Project Settings pages this editor contributes.
    /// </summary>
    public IReadOnlyList<string> sections { get; } = [FRAME, CHARACTERS, TRANSITIONS];

    /// <inheritdoc/>
    public AssetEditorPage Edit(
        AssetEditorFrame frame,
        object element
    ) {
        ArgumentNullException.ThrowIfNull(frame);
        var settings = (StageProjectSettings)element;
        var form = new StageForm(frame);
        switch (frame.section)
        {
            case FRAME:
                DrawFrame(form, settings);
                break;
            case CHARACTERS:
                DrawCharacters(form, settings);
                break;
            case TRANSITIONS:
                DrawTransitions(form, settings);
                break;
            default:
                throw new InvalidOperationException("Unknown Stage settings section.");
        }
        byte[]? replacement = form.changed && !frame.readOnly ? frame.EncodeElement(settings) : null;
        return new AssetEditorPage(form.items.ToArray(), replacement);
    }

    private static void DrawFrame(
        StageForm form,
        StageProjectSettings settings
    ) {
        form.Hint("The design resolution every Stage Camera frames. Scene View draws it with a title-safe inner frame.");
        form.Vector("Resolution", settings.referenceResolution, value => settings.referenceResolution = value, 1f, 16384f);
        form.Float("Pixels Per Unit", settings.pixelsPerUnit, value => settings.pixelsPerUnit = value, 0.001f, 100000f);
        form.Hint($"The frame measures {settings.referenceSize.x:0.##} x {settings.referenceSize.y:0.##} world units.");
    }

    private static void DrawCharacters(
        StageForm form,
        StageProjectSettings settings
    ) {
        form.Heading("Anchors");
        form.Hint("Normalized positions inside the reference frame. Zero is the left or bottom edge.");
        form.Float("Left", settings.leftAnchor, value => settings.leftAnchor = value, 0f, 1f, true);
        form.Float("Center", settings.centerAnchor, value => settings.centerAnchor = value, 0f, 1f, true);
        form.Float("Right", settings.rightAnchor, value => settings.rightAnchor = value, 0f, 1f, true);
        form.Float("Baseline", settings.baseline, value => settings.baseline = value, 0f, 1f, true);
        form.Heading("Speaker Dimming");
        form.Hint("Characters that are not speaking are multiplied by this brightness.");
        form.Float("Brightness", settings.dimBrightness, value => settings.dimBrightness = value, 0f, 1f, true);
        form.Float("Duration", settings.dimDuration, value => settings.dimDuration = MathF.Max(0f, value), 0f, 60f);
    }

    private static void DrawTransitions(
        StageForm form,
        StageProjectSettings settings
    ) {
        form.Hint("Used by the Stage System when a call does not pass its own transition.");
        DrawTransition(form, "Background", settings.backgroundTransition, value => settings.backgroundTransition = value);
        DrawTransition(form, "Show And Hide", settings.showTransition, value => settings.showTransition = value);
        DrawTransition(form, "Expression", settings.expressionTransition, value => settings.expressionTransition = value);
    }

    private static void DrawTransition(
        StageForm form,
        string label,
        StageTransition transition,
        Action<StageTransition> assign
    ) {
        form.Heading(label);
        form.Choice(label + " Kind", transition.kind, value => assign(transition with { kind = value }));
        form.Float(label + " Duration", transition.duration, value => assign(transition with { duration = MathF.Max(0f, value) }), 0f, 60f);
        form.Choice(label + " Easing", transition.easing, value => assign(transition with { easing = value }));
        if (transition.kind is StageTransitionKind.Slide or StageTransitionKind.Wipe)
        {
            form.Choice(label + " Direction", transition.direction, value => assign(transition with { direction = value }));
        }
        if (transition.kind is StageTransitionKind.Dissolve or StageTransitionKind.Wipe)
        {
            form.Float(label + " Softness", transition.softness, value => assign(transition with { softness = value }), 0f, 1f, true);
        }
        if (transition.kind == StageTransitionKind.Dissolve)
        {
            form.Texture(label + " Mask", transition.mask, value => assign(transition with { mask = value }));
        }
    }
}
