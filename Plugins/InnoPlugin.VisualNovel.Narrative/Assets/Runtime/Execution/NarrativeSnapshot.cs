using InnoEngine.Reflection;
using InnoEngine.Serialization;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Stores a complete execution state for save and load; it serializes through the engine serialization contract.
/// </summary>
[StableTypeID("5b0f6f0e-6a55-4a43-9a0b-6f1d1e2c7a11")]
public sealed class NarrativeSnapshot : ISerializable
{
    /// <summary>
    /// Gets or sets the hash of the program that produced the snapshot.
    /// </summary>
    [SerializableProperty]
    public string programHash { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the executor state when the snapshot was taken.
    /// </summary>
    [SerializableProperty]
    public NarrativeExecutionState state { get; set; }

    /// <summary>
    /// Gets or sets the current checkpoint.
    /// </summary>
    [SerializableProperty]
    public NarrativeCheckpoint current { get; set; }

    /// <summary>
    /// Gets or sets the earlier checkpoints available to rollback, oldest first.
    /// </summary>
    [SerializableProperty]
    public NarrativeCheckpoint[] history { get; set; } = [];

    /// <summary>
    /// Gets or sets the reading history.
    /// </summary>
    [SerializableProperty]
    public NarrativeBacklogEntry[] backlog { get; set; } = [];

    /// <summary>
    /// Gets or sets the line identities seen by the player.
    /// </summary>
    [SerializableProperty]
    public string[] seen { get; set; } = [];

    /// <summary>
    /// Gets or sets the text locale.
    /// </summary>
    [SerializableProperty]
    public string locale { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the voice locale.
    /// </summary>
    [SerializableProperty]
    public string voiceLocale { get; set; } = string.Empty;
}
