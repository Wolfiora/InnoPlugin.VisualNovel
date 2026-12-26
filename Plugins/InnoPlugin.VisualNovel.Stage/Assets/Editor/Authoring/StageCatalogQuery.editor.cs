using System;
using System.Linq;
using System.Reflection;
using System.Text;

using InnoEditor.Authoring;

using InnoEngine.Reflection;

namespace InnoPlugin.VisualNovel.Stage.Editor;

/// <summary>
/// Lists the stage component types, enumerations, asset commands and settings location for command-line clients.
/// </summary>
public sealed class StageCatalogQuery : IAuthoringTextQuery
{
    private static readonly Type[] COMPONENTS =
    [
        typeof(StageCamera), typeof(StageBackground), typeof(StageLayer), typeof(StageSprite), typeof(StageCharacter),
        typeof(StageVideo)
    ];

    /// <inheritdoc/>
    public AuthoringTextQuery query => new(
        "visual-novel-stage/catalog",
        "Lists Stage component type IDs, transition kinds, anchors, and the character asset commands. Add a component with inspector/add-component and its type ID."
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
        text.AppendLine("system: " + typeof(StageSystem).FullName);
        text.AppendLine("character asset: " + typeof(StageCharacterAsset).FullName);
        text.AppendLine(
            "character asset commands (assets/commands, assets/invoke): set-identity, set-expression, rename-expression, "
            + "remove-expression, set-default-expression, set-placement, set-avatar-crop"
        );
        text.AppendLine("transition kinds: " + string.Join(", ", Enum.GetNames<StageTransitionKind>()));
        text.AppendLine("directions: " + string.Join(", ", Enum.GetNames<StageDirection>()));
        text.AppendLine("easings: " + string.Join(", ", Enum.GetNames<StageEasing>()));
        text.AppendLine("anchors: " + string.Join(", ", Enum.GetNames<StageAnchor>()));
        text.AppendLine("background fit modes: " + string.Join(", ", Enum.GetNames<StageFitMode>()));
        text.AppendLine("camera fit modes: " + string.Join(", ", Enum.GetNames<StageCameraFit>()));
        text.AppendLine("project settings: Project/Visual Novel/Stage (reference frame, anchors, default transitions)");
        return text.ToString();
    }
}
