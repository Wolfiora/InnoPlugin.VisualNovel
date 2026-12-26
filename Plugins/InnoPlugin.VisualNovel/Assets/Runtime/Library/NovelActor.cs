using InnoEditor.Annotations;
using InnoEngine.Assets;
using InnoEngine.Audio;
using InnoEngine.Reflection;
using InnoEngine.Rendering;
using InnoEngine.Scene;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel;

/// <summary>
/// Binds a character name used by <c>show</c>, <c>hide</c> and dialogue lines to a stage character.
/// </summary>
/// <remarks>
/// Add it to any game object in the scene of the <see cref="NovelDirector"/>. The script-facing name defaults to
/// the name of the game object, so naming the object after the resource is usually all that is needed.
/// </remarks>
[StableTypeID("7c1e2a43-53b6-4d0f-8a67-1f2e3d4c5b13")]
public sealed class NovelActor : GameBehavior
{
    /// <summary>
    /// Gets or sets the name scripts use. Empty uses the name of the game object.
    /// </summary>
    [SerializableProperty]
    [Tooltip("Name written in the script. Leave empty to use the name of this game object.")]
    public string scriptName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the name shown in the dialogue box. Empty uses the script-facing name.
    /// </summary>
    [SerializableProperty]
    public string displayName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a Stage Character asset to use. When empty, the character is built from the
    /// <see cref="NovelPortrait"/> components on child game objects.
    /// </summary>
    [SerializableProperty]
    [Tooltip("Optional Stage Character asset. Leave empty to build the character from child Novel Portrait objects.")]
    public AssetObject? character { get; set; }

    /// <summary>
    /// Gets or sets the expression shown when the script names none. Empty uses the first portrait.
    /// </summary>
    [SerializableProperty]
    public string defaultExpression { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the portrait scale in pixels per world unit. Zero uses the Stage project setting.
    /// </summary>
    [SerializableProperty]
    [Tooltip("Portrait pixels per world unit. 0 uses the Stage project setting.")]
    public float pixelsPerUnit { get; set; }

    /// <summary>
    /// Gets the effective script-facing name.
    /// </summary>
    public string resolvedName => string.IsNullOrWhiteSpace(scriptName) ? gameObject.name : scriptName;
}
