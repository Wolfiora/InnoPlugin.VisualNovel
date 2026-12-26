using System;
using System.Collections.Generic;
using System.Linq;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Holds the live values of declared narrative variables, split by save and persistent scope.
/// </summary>
public sealed class NarrativeVariableStore
{
    private readonly Dictionary<string, NarrativeVariable> m_declarations = new(StringComparer.Ordinal);
    private readonly Dictionary<string, NarrativeValue> m_values = new(StringComparer.Ordinal);

    /// <summary>
    /// Raised after a variable changes, with its name, previous value and new value.
    /// </summary>
    public event Action<string, NarrativeValue, NarrativeValue>? changed;

    /// <summary>
    /// Gets the declarations in stable name order.
    /// </summary>
    public IReadOnlyList<NarrativeVariable> declarations
        => m_declarations.Values.OrderBy(static value => value.name, StringComparer.Ordinal).ToArray();

    /// <summary>
    /// Declares variables and gives undeclared names their default value.
    /// </summary>
    /// <param name="variables">The declarations to add.</param>
    public void Declare(IEnumerable<NarrativeVariable> variables)
    {
        ArgumentNullException.ThrowIfNull(variables);
        foreach (NarrativeVariable variable in variables)
        {
            m_declarations[variable.name] = variable;
            m_values.TryAdd(variable.name, variable.defaultValue);
        }
    }

    /// <summary>
    /// Tests whether a variable is declared.
    /// </summary>
    /// <param name="name">The variable name.</param>
    /// <returns>True when the variable exists.</returns>
    public bool Contains(string name) => m_values.ContainsKey(name);

    /// <summary>
    /// Reads a variable.
    /// </summary>
    /// <param name="name">The variable name.</param>
    /// <returns>The current value, or an empty value for an unknown name.</returns>
    public NarrativeValue Get(string name) => m_values.TryGetValue(name, out NarrativeValue value) ? value : default;

    /// <summary>
    /// Writes a variable, converting the value to the declared type.
    /// </summary>
    /// <param name="name">The variable name.</param>
    /// <param name="value">The new value.</param>
    public void Set(
        string name,
        NarrativeValue value
    ) {
        ArgumentException.ThrowIfNullOrEmpty(name);
        NarrativeValue previous = Get(name);
        if (m_declarations.TryGetValue(name, out NarrativeVariable declaration)
            && declaration.defaultValue.kind != NarrativeValueKind.None
        ) {
            value = value.ConvertTo(declaration.defaultValue.kind);
        }
        m_values[name] = value;
        if (!previous.Equals(value) || previous.kind != value.kind)
        {
            changed?.Invoke(name, previous, value);
        }
    }

    /// <summary>
    /// Resets every variable of one scope to its default.
    /// </summary>
    /// <param name="scope">The scope to reset.</param>
    public void Reset(NarrativeVariableScope scope)
    {
        foreach (NarrativeVariable variable in m_declarations.Values.Where(value => value.scope == scope))
        {
            m_values[variable.name] = variable.defaultValue;
        }
    }

    /// <summary>
    /// Captures the values of one scope in stable name order.
    /// </summary>
    /// <param name="scope">The scope to capture.</param>
    /// <returns>The captured values.</returns>
    public NarrativeVariableValue[] Capture(NarrativeVariableScope scope)
        => m_values
            .Where(pair => ScopeOf(pair.Key) == scope)
            .OrderBy(static pair => pair.Key, StringComparer.Ordinal)
            .Select(static pair => new NarrativeVariableValue { name = pair.Key, value = pair.Value })
            .ToArray();

    /// <summary>
    /// Restores the values of one scope; variables missing from the capture return to their default.
    /// </summary>
    /// <param name="scope">The scope to restore.</param>
    /// <param name="values">The captured values.</param>
    public void Restore(
        NarrativeVariableScope scope,
        IEnumerable<NarrativeVariableValue>? values
    ) {
        foreach (string name in m_values.Keys.Where(name => ScopeOf(name) == scope).ToArray())
        {
            if (m_declarations.TryGetValue(name, out NarrativeVariable declaration))
            {
                m_values[name] = declaration.defaultValue;
            }
            else
            {
                m_values.Remove(name);
            }
        }
        foreach (NarrativeVariableValue entry in values ?? [])
        {
            if (entry.name is not null && ScopeOf(entry.name) == scope)
            {
                m_values[entry.name] = entry.value;
            }
        }
    }

    private NarrativeVariableScope ScopeOf(string name)
        => m_declarations.TryGetValue(name, out NarrativeVariable declaration) ? declaration.scope : NarrativeVariableScope.Save;
}
