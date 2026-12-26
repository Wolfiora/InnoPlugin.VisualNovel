namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Binds a voice clip to one line.
/// </summary>
public struct NarrativeVoiceBinding
{
    /// <summary>
    /// Gets or sets the stable line identity.
    /// </summary>
    public string lineID { get; set; }

    /// <summary>
    /// Gets or sets the voice locale, or empty text for the default voice.
    /// </summary>
    public string locale { get; set; }

    /// <summary>
    /// Gets or sets the neutral clip reference resolved by the host, such as a project path.
    /// </summary>
    public string clip { get; set; }
}
