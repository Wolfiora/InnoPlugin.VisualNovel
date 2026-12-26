using System;
using System.Collections.Generic;
using System.Linq;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Collects extension command declarations so other plugins add script commands without editing this plugin.
/// </summary>
public sealed class NarrativeCommandRegistry
{
    private readonly Dictionary<string, NarrativeCommandDefinition> m_commands = new(StringComparer.Ordinal);

    /// <summary>
    /// Gets the registry used by the compiler, the executor and the Editor when no other registry is supplied.
    /// </summary>
    public static NarrativeCommandRegistry shared { get; } = new();

    /// <summary>
    /// Gets the registered commands in stable identity order.
    /// </summary>
    public IReadOnlyList<NarrativeCommandDefinition> commands
    {
        get
        {
            lock (m_commands)
            {
                return m_commands.Values.OrderBy(static value => value.id, StringComparer.Ordinal).ToArray();
            }
        }
    }

    /// <summary>
    /// Registers or replaces a command.
    /// </summary>
    /// <param name="definition">The command declaration.</param>
    public void Register(NarrativeCommandDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        lock (m_commands)
        {
            m_commands[definition.id] = definition;
        }
    }

    /// <summary>
    /// Removes a command.
    /// </summary>
    /// <param name="id">The command identity.</param>
    /// <returns>True when a command was removed.</returns>
    public bool Unregister(string id)
    {
        lock (m_commands)
        {
            return m_commands.Remove(id);
        }
    }

    /// <summary>
    /// Finds a command.
    /// </summary>
    /// <param name="id">The command identity.</param>
    /// <returns>The declaration, or null when the command is not registered.</returns>
    public NarrativeCommandDefinition? Find(string id)
    {
        lock (m_commands)
        {
            return m_commands.GetValueOrDefault(id);
        }
    }
}
