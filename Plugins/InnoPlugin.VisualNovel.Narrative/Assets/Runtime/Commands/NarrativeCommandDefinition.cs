using System;
using System.Collections.Generic;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Declares one extension command that scripts invoke as <c>@id name=value</c>.
/// </summary>
public sealed class NarrativeCommandDefinition
{
    /// <summary>
    /// Creates a command declaration.
    /// </summary>
    /// <param name="id">The stable command identity, conventionally <c>plugin.command-name</c>.</param>
    /// <param name="title">The author-facing title.</param>
    /// <param name="description">The author-facing description.</param>
    /// <param name="blocking">Whether the executor waits for an advance after requesting the command.</param>
    /// <param name="parameters">The typed parameters.</param>
    public NarrativeCommandDefinition(
        string id,
        string title,
        string description = "",
        bool blocking = false,
        params NarrativeCommandParameter[] parameters
    ) {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        this.id = id;
        this.title = title ?? id;
        this.description = description ?? string.Empty;
        this.blocking = blocking;
        this.parameters = parameters ?? [];
    }

    /// <summary>
    /// Gets the stable command identity.
    /// </summary>
    public string id { get; }

    /// <summary>
    /// Gets the author-facing title.
    /// </summary>
    public string title { get; }

    /// <summary>
    /// Gets the author-facing description.
    /// </summary>
    public string description { get; }

    /// <summary>
    /// Gets whether the executor waits for an advance after requesting the command.
    /// </summary>
    public bool blocking { get; }

    /// <summary>
    /// Gets the typed parameters.
    /// </summary>
    public IReadOnlyList<NarrativeCommandParameter> parameters { get; }
}
