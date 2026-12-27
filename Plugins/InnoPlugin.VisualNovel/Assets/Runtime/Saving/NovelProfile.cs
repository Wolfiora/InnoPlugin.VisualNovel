using InnoEngine.Reflection;
using InnoEngine.Serialization;
using InnoPlugin.VisualNovel.Narrative;

namespace InnoPlugin.VisualNovel;

/// <summary>
/// Player data shared by every save slot: preferences, persistent variables and read lines.
/// </summary>
[StableTypeID("7c1e2a40-53b6-4d0f-8a67-1f2e3d4c5b02")]
public sealed class NovelProfile : ISerializable
{
    /// <summary>
    /// Gets or sets the typewriter speed in characters per second.
    /// </summary>
    [SerializableProperty]
    public float textSpeed { get; set; } = 40f;

    /// <summary>
    /// Gets or sets the seconds auto mode waits after a line is fully shown.
    /// </summary>
    [SerializableProperty]
    public float autoDelay { get; set; } = 1.6f;

    /// <summary>
    /// Gets or sets the master volume from 0 to 1.
    /// </summary>
    [SerializableProperty]
    public float masterVolume { get; set; } = 1f;

    /// <summary>
    /// Gets or sets the music volume from 0 to 1.
    /// </summary>
    [SerializableProperty]
    public float musicVolume { get; set; } = 0.8f;

    /// <summary>
    /// Gets or sets the sound effect volume from 0 to 1.
    /// </summary>
    [SerializableProperty]
    public float soundVolume { get; set; } = 0.9f;

    /// <summary>
    /// Gets or sets the voice volume from 0 to 1.
    /// </summary>
    [SerializableProperty]
    public float voiceVolume { get; set; } = 1f;

    /// <summary>
    /// Gets or sets the persistent variable values.
    /// </summary>
    [SerializableProperty]
    public NarrativeVariableValue[] persistent { get; set; } = [];

    /// <summary>
    /// Gets or sets the identifiers of lines the player has read.
    /// </summary>
    [SerializableProperty]
    public string[] seen { get; set; } = [];
}
