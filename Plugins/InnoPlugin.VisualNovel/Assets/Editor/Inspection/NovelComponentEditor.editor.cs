using System;

using InnoEditor.Assets;

using InnoEngine.Assets;
using InnoEngine.Audio;

namespace InnoPlugin.VisualNovel.Editor;

/// <summary>
/// Draws the Inspector sections of the director and the name library components, with asset pickers.
/// </summary>
[ElementEditor(typeof(NovelDirector))]
[ElementEditor(typeof(NovelBackground))]
[ElementEditor(typeof(NovelActor))]
[ElementEditor(typeof(NovelPortrait))]
[ElementEditor(typeof(NovelSound))]
public sealed class NovelComponentEditor : IElementEditor
{
    private const string NAME_HINT = "Leave Script Name empty to use the name of this game object.";

    /// <inheritdoc/>
    public AssetEditorPage Edit(
        AssetEditorFrame frame,
        object element
    ) {
        ArgumentNullException.ThrowIfNull(frame);
        var form = new NovelForm(frame);
        switch (element)
        {
            case NovelDirector director:
                DrawDirector(form, director);
                break;
            case NovelBackground background:
                form.Heading("Background");
                form.Text("Script Name", background.scriptName, value => background.scriptName = value);
                form.Texture("Texture", background.texture, value => background.texture = value);
                form.Hint($"The script shows it with: scene {Name(background.scriptName)}. {NAME_HINT}");
                break;
            case NovelActor actor:
                form.Heading("Character");
                form.Text("Script Name", actor.scriptName, value => actor.scriptName = value);
                form.Text("Display Name", actor.displayName, value => actor.displayName = value);
                form.Text("Default Expression", actor.defaultExpression, value => actor.defaultExpression = value);
                form.Float("Pixels Per Unit", actor.pixelsPerUnit, value => actor.pixelsPerUnit = value, 0f);
                form.Asset<AssetObject>("Character Asset", actor.character, value => actor.character = value);
                form.Hint(
                    $"The script shows it with: show {Name(actor.scriptName)} <expression>. Add one child game object with "
                    + "a Novel Portrait per expression, or assign a Stage Character asset. Pixels Per Unit 0 uses the "
                    + "Stage project setting."
                );
                break;
            case NovelPortrait portrait:
                form.Heading("Expression");
                form.Text("Script Name", portrait.scriptName, value => portrait.scriptName = value);
                form.Texture("Texture", portrait.texture, value => portrait.texture = value);
                form.Hint($"The script selects it with: show <actor> {Name(portrait.scriptName)}. {NAME_HINT}");
                break;
            case NovelSound sound:
                form.Heading("Sound");
                form.Text("Script Name", sound.scriptName, value => sound.scriptName = value);
                form.Asset<AudioClipAsset>("Clip", sound.clip, value => sound.clip = value);
                form.Hint($"The script plays it with: play music {Name(sound.scriptName)}. {NAME_HINT}");
                break;
            default:
                throw new ArgumentException("The component has no Visual Novel inspector.", nameof(element));
        }

        byte[]? replacement = form.changed && !frame.readOnly ? frame.EncodeElement(element) : null;
        return new AssetEditorPage(form.items.ToArray(), replacement);
    }

    // The edited element is a detached copy, so the owning game object's name is not readable here.
    private static string Name(string scriptName) => string.IsNullOrWhiteSpace(scriptName) ? "<object name>" : scriptName;

    private static void DrawDirector(
        NovelForm form,
        NovelDirector director
    ) {
        form.Heading("Story");
        form.Text("Story Path", director.storyPath, value => director.storyPath = value);
        form.Text("Start Label", director.startLabel, value => director.startLabel = value);
        form.Toggle("Play On Start", director.playOnStart, value => director.playOnStart = value);
        form.Hint("Story Path is the project path of the story asset, for example Stories/Chapter One.vnstory.");
        form.Heading("Title Screen");
        form.Toggle("Show Title Screen", director.showTitleScreen, value => director.showTitleScreen = value);
        form.Text("Title", director.title, value => director.title = value);
        form.Text("Subtitle", director.subtitle, value => director.subtitle = value);
        form.Texture("Title Background", director.titleBackground, value => director.titleBackground = value);
        form.Asset<AudioClipAsset>("Title Music", director.titleMusic, value => director.titleMusic = value);
    }
}
