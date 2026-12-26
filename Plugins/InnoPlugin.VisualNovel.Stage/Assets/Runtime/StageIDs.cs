using InnoEngine.Rendering;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Publishes the stable protocol identities owned by the Stage plugin.
/// </summary>
public static class StageIDs
{
    internal const string DEFAULT_MATERIAL_PATH = "Materials/Stage.imaterial";

    /// <summary>
    /// Identifies the render model that draws stage cameras into a host output session.
    /// </summary>
    public const string RENDER_MODEL = "innoplugin.visualnovel.stage.render-model";

    /// <summary>
    /// Identifies the render pipeline that encodes stage frames.
    /// </summary>
    public const string PIPELINE = "innoplugin.visualnovel.stage.pipeline";

    /// <summary>
    /// Identifies the Stage project settings definition.
    /// </summary>
    public const string PROJECT_SETTINGS = "innoplugin.visualnovel.stage.settings";

    /// <summary>
    /// Identifies the shader graph template that creates the stage quad shader.
    /// </summary>
    public const string SHADER_TEMPLATE = "innoplugin.visualnovel.stage.shader-template";

    /// <summary>
    /// Identifies the Character asset importer protocol.
    /// </summary>
    public const string CHARACTER_IMPORTER = "innoplugin.visualnovel.stage.character";

    /// <summary>
    /// Identifies the Character asset creation template.
    /// </summary>
    public const string CHARACTER_CREATION = "innoplugin.visualnovel.stage.asset-create.character";

    /// <summary>
    /// Identifies the Video Clip asset importer protocol.
    /// </summary>
    public const string VIDEO_IMPORTER = "innoplugin.visualnovel.stage.video";

    /// <summary>
    /// Gets the material contract implemented by stage-compatible shaders.
    /// </summary>
    public static ShaderContractID materialContract => new("innoplugin.visualnovel.stage.material");

    /// <summary>
    /// Gets the premultiplied-alpha pass role consumed by the stage pipeline.
    /// </summary>
    public static ShaderPassRoleID premultipliedRole => new("innoplugin.visualnovel.stage.premultiplied");

    /// <summary>
    /// Gets the frame data channel that carries stage frames to the stage pipeline.
    /// </summary>
    public static RenderDataChannelID frameChannel => new("innoplugin.visualnovel.stage.frame");
}
