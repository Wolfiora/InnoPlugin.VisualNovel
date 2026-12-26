namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Stores one lasting presentation request, such as the current scene, a shown target or looping audio.
/// </summary>
public struct NarrativeStageEntry
{
    /// <summary>
    /// Gets or sets the request kind: scene, show or audio playback.
    /// </summary>
    public NarrativeRequestKind kind { get; set; }

    /// <summary>
    /// Gets or sets the stage target or audio channel.
    /// </summary>
    public string target { get; set; }

    /// <summary>
    /// Gets or sets the expression name or audio clip.
    /// </summary>
    public string variant { get; set; }

    /// <summary>
    /// Gets or sets the evaluated parameters.
    /// </summary>
    public NarrativeVariableValue[] parameters { get; set; }
}
