using System;
using System.Reflection;
using System.Text;

using InnoEditor.Authoring;

using InnoEngine.Reflection;

namespace InnoPlugin.VisualNovel.Editor;

/// <summary>
/// Lists the director and library component type IDs, the director's script commands and the authoring steps
/// for command-line clients.
/// </summary>
public sealed class NovelCatalogQuery : IAuthoringTextQuery
{
    private static readonly Type[] COMPONENTS =
    [
        typeof(NovelDirector), typeof(NovelBackground), typeof(NovelActor), typeof(NovelPortrait), typeof(NovelSound)
    ];

    /// <inheritdoc/>
    public AuthoringTextQuery query => new(
        NovelIds.CATALOG_QUERY,
        "Lists the Visual Novel director and library component type IDs, the director script commands, and the "
        + "steps that build a playable scene. Add a component with inspector/add-component and its type ID."
    );

    /// <inheritdoc/>
    public string Capture()
    {
        var text = new StringBuilder();
        text.AppendLine("components:");
        foreach (Type component in COMPONENTS)
        {
            text.AppendLine($"  {component.FullName}: {component.GetCustomAttribute<StableTypeIDAttribute>()?.id}");
        }
        text.AppendLine("director phases: " + string.Join(", ", Enum.GetNames<NovelPhase>()));
        text.AppendLine("audio channels: " + string.Join(", ", Enum.GetNames<NovelAudioChannel>()));
        text.AppendLine("director script commands:");
        text.AppendLine($"  @{NovelCommands.SHAKE} strength=<number> duration=<seconds>");
        text.AppendLine($"  @{NovelCommands.ZOOM} scale=<number> duration=<seconds>");
        text.AppendLine($"  @{NovelCommands.RESET_CAMERA} duration=<seconds>");
        text.AppendLine($"  @{NovelCommands.NOTIFY} text=<text>");
        text.AppendLine("workflow:");
        text.AppendLine(
            "  1. assets/create-asset with the Visual Novel Story template, then assets/invoke set-script on the story."
        );
        text.AppendLine(
            "  2. scene/create-game-object, inspector/add-component NovelDirector, scene/set-property storyPath."
        );
        text.AppendLine(
            "  3. Add NovelBackground, NovelActor, NovelPortrait and NovelSound children and bind their assets."
        );
        text.AppendLine("  4. play-mode/enter, runtime/input and play-mode/capture drive and observe the story.");
        text.AppendLine("related catalogs: visual-novel-stage/catalog, visual-novel-ui/catalog");
        return text.ToString();
    }
}
