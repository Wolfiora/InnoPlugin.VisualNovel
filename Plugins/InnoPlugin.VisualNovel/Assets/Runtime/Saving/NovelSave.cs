using InnoEngine.Reflection;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel;

/// <summary>
/// One save slot: the narrative position and the facts shown on the save and load screens.
/// </summary>
/// <remarks>
/// The stage and audio are not stored. Restoring the narrative snapshot replays the persistent stage requests,
/// which rebuilds the picture and the music from the story itself.
/// </remarks>
[StableTypeID("7c1e2a40-53b6-4d0f-8a67-1f2e3d4c5b01")]
public sealed class NovelSave : ISerializable
{
    /// <summary>
    /// Gets or sets the encoded narrative execution snapshot.
    /// </summary>
    [SerializableProperty]
    public byte[] narrative { get; set; } = [];

    /// <summary>
    /// Gets or sets the line shown when the slot was written.
    /// </summary>
    [SerializableProperty]
    public string caption { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the speaker of <see cref="caption"/>.
    /// </summary>
    [SerializableProperty]
    public string speaker { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the local time the slot was written, formatted for display.
    /// </summary>
    [SerializableProperty]
    public string savedAt { get; set; } = string.Empty;
}
