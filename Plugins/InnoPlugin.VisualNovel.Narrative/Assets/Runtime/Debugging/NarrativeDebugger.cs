using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Observes an executor for debugging: current instruction, call stack, variable watch and execution trace.
/// </summary>
public sealed class NarrativeDebugger : IDisposable
{
    private const int MAXIMUM_TRACE = 512;

    private readonly List<NarrativeTraceEntry> m_trace = [];
    private readonly List<string> m_changes = [];
    private int m_sequence;

    /// <summary>
    /// Attaches a debugger to an executor.
    /// </summary>
    /// <param name="executor">The executor to observe.</param>
    public NarrativeDebugger(NarrativeExecutor executor)
    {
        ArgumentNullException.ThrowIfNull(executor);
        this.executor = executor;
        executor.stepping += OnStepping;
        executor.variables.changed += OnChanged;
    }

    /// <summary>
    /// Gets the observed executor.
    /// </summary>
    public NarrativeExecutor executor { get; }

    /// <summary>
    /// Gets the most recent executed instructions, oldest first.
    /// </summary>
    public IReadOnlyList<NarrativeTraceEntry> trace => m_trace;

    /// <summary>
    /// Gets the most recent variable changes as <c>name: old -> new</c>, oldest first.
    /// </summary>
    public IReadOnlyList<string> changes => m_changes;

    /// <summary>
    /// Gets the instruction that runs next or that the executor waits on.
    /// </summary>
    public NarrativeInstruction? currentInstruction => executor.currentInstruction;

    /// <summary>
    /// Describes the active calls, outermost first, as <c>fragment (chapter:line)</c> of each call site.
    /// </summary>
    /// <returns>One entry per active call.</returns>
    public string[] DescribeCallStack()
        => executor.callStack
            .Select(address => executor.program.instructions[Math.Max(0, address - 1)])
            .Select(static site => $"{site.fragment} ({site.chapter}:{site.line}) -> {site.target}")
            .ToArray();

    /// <summary>
    /// Captures the watched variables of both scopes in stable order.
    /// </summary>
    /// <returns>The variable values.</returns>
    public NarrativeVariableValue[] Watch()
        => executor.variables.Capture(NarrativeVariableScope.Save)
            .Concat(executor.variables.Capture(NarrativeVariableScope.Persistent))
            .OrderBy(static value => value.name, StringComparer.Ordinal)
            .ToArray();

    /// <summary>
    /// Writes the debugger state as readable text for tools and command-line use.
    /// </summary>
    /// <param name="traceCount">The number of trace entries to include.</param>
    /// <returns>The report.</returns>
    public string Describe(int traceCount = 12)
    {
        var builder = new StringBuilder();
        NarrativeInstruction? current = currentInstruction;
        builder.Append("state: ").Append(executor.state).Append('\n');
        builder.Append("current: ")
            .Append(current is null ? "-" : $"#{current.index} {current.fragment} ({current.chapter}:{current.line}) {current.summary}")
            .Append('\n');
        builder.Append("callStack:\n");
        foreach (string frame in DescribeCallStack())
        {
            builder.Append("  ").Append(frame).Append('\n');
        }
        builder.Append("variables:\n");
        foreach (NarrativeVariableValue value in Watch())
        {
            builder.Append("  ").Append(value.name).Append(" = ").Append(value.value.ToString()).Append('\n');
        }
        builder.Append("trace:\n");
        foreach (NarrativeTraceEntry entry in m_trace.Skip(Math.Max(0, m_trace.Count - traceCount)))
        {
            builder.Append("  ")
                .Append(entry.sequence)
                .Append(" #")
                .Append(entry.instruction)
                .Append(' ')
                .Append(entry.fragment)
                .Append(':')
                .Append(entry.line)
                .Append(' ')
                .Append(entry.summary)
                .Append('\n');
        }
        return builder.ToString();
    }

    /// <summary>
    /// Clears the trace and the change list.
    /// </summary>
    public void Clear()
    {
        m_trace.Clear();
        m_changes.Clear();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        executor.stepping -= OnStepping;
        executor.variables.changed -= OnChanged;
    }

    private void OnStepping(NarrativeInstruction instruction)
    {
        m_trace.Add(
            new NarrativeTraceEntry
            {
                sequence = m_sequence++,
                instruction = instruction.index,
                chapter = instruction.chapter,
                line = instruction.line,
                fragment = instruction.fragment,
                summary = instruction.summary
            }
        );
        if (m_trace.Count > MAXIMUM_TRACE)
        {
            m_trace.RemoveAt(0);
        }
    }

    private void OnChanged(
        string name,
        NarrativeValue previous,
        NarrativeValue current
    ) {
        m_changes.Add($"{name}: {previous} -> {current}");
        if (m_changes.Count > MAXIMUM_TRACE)
        {
            m_changes.RemoveAt(0);
        }
    }
}
