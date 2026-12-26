using InnoEditor.Annotations;
using InnoEngine.Assets;
using InnoEngine.Audio;
using InnoEngine.Reflection;
using InnoEngine.Rendering;
using InnoEngine.Scene;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel;

/// <summary>
/// Adds one expression image to the <see cref="NovelActor"/> on the parent game object.
/// </summary>
/// <remarks>
/// Add it to any game object in the scene of the <see cref="NovelDirector"/>. The script-facing name defaults to
/// the name of the game object, so naming the object after the resource is usually all that is needed.
/// </remarks>
[StableTypeID("7c1e2a44-53b6-4d0f-8a67-1f2e3d4c5b14")]
public sealed class NovelPortrait : GameBehavior
{
    /// <summary>
    /// Gets or sets the expression name scripts use. Empty uses the name of the game object.
    /// </summary>
    [SerializableProperty]
    [Tooltip("Name written in the script. Leave empty to use the name of this game object.")]
    public string scriptName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the portrait shown for the expression.
    /// </summary>
    [SerializableProperty]
    public TextureAsset? texture { get; set; }

    /// <summary>
    /// Gets the effective script-facing name.
    /// </summary>
    public string resolvedName => string.IsNullOrWhiteSpace(scriptName) ? gameObject.name : scriptName;
}
