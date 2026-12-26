using InnoEngine.Rendering;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Names one expression or pose image of a character.
/// </summary>
public struct StageExpression
{
    /// <summary>
    /// Creates an expression.
    /// </summary>
    /// <param name="name">
    /// The name scripts use to select the expression.
    /// </param>
    /// <param name="texture">
    /// The portrait image shown for the expression.
    /// </param>
    public StageExpression(
        string name,
        TextureAsset? texture
    ) {
        this.name = name;
        this.texture = texture;
    }

    /// <summary>
    /// Gets or sets the name scripts use to select the expression, such as <c>smile</c>.
    /// </summary>
    [SerializableProperty]
    public string name { get; set; }

    /// <summary>
    /// Gets or sets the portrait image shown for the expression.
    /// </summary>
    [SerializableProperty]
    public TextureAsset? texture { get; set; }
}
