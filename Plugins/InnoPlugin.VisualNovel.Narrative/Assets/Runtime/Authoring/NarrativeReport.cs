using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Produces readable reports about a story for panels, command-line tools and AI agents.
/// </summary>
public static class NarrativeReport
{
    /// <summary>
    /// Finds every use of every variable.
    /// </summary>
    /// <param name="program">The compiled story.</param>
    /// <returns>One entry per variable in declaration order.</returns>
    public static NarrativeVariableUsage[] FindVariableUsages(NarrativeProgram program)
    {
        ArgumentNullException.ThrowIfNull(program);
        var writes = new Dictionary<string, int>(StringComparer.Ordinal);
        var reads = new Dictionary<string, int>(StringComparer.Ordinal);
        var references = new Dictionary<string, SortedSet<(int chapter, int line)>>(StringComparer.Ordinal);
        void Note(
            Dictionary<string, int> counter,
            string name,
            NarrativeInstruction instruction
        ) {
            counter[name] = counter.GetValueOrDefault(name) + 1;
            if (!references.TryGetValue(name, out SortedSet<(int chapter, int line)>? lines))
            {
                references.Add(name, lines = []);
            }
            lines.Add((instruction.chapter, instruction.line));
        }
        foreach (NarrativeInstruction instruction in program.instructions)
        {
            if (instruction.opcode == NarrativeOpcode.Assign)
            {
                Note(writes, instruction.target, instruction);
            }
            IEnumerable<string> names = (instruction.expression?.variables ?? [])
                .Concat(instruction.argumentExpressions.SelectMany(static expression => expression?.variables ?? []))
                .Concat(NarrativeText.FindVariables(instruction.text))
                .Concat(instruction.choices.SelectMany(static choice => (choice.condition?.variables ?? []).Concat(NarrativeText.FindVariables(choice.text))));
            foreach (string name in names)
            {
                Note(reads, name, instruction);
            }
        }
        return program.variables
            .Select(variable => new NarrativeVariableUsage
            {
                variable = variable,
                writes = writes.GetValueOrDefault(variable.name),
                reads = reads.GetValueOrDefault(variable.name),
                references = references.TryGetValue(variable.name, out SortedSet<(int chapter, int line)>? lines)
                    ? lines.Select(static value => $"{value.chapter}:{value.line}").ToArray()
                    : []
            })
            .ToArray();
    }

    /// <summary>
    /// Lists chapters and labels with their source lines.
    /// </summary>
    /// <param name="program">The compiled story.</param>
    /// <returns>The outline text.</returns>
    public static string DescribeOutline(NarrativeProgram program)
    {
        ArgumentNullException.ThrowIfNull(program);
        var builder = new StringBuilder();
        foreach (NarrativeChapter chapter in program.chapters)
        {
            builder.Append("chapter ").Append(chapter.index).Append(' ').Append(chapter.name).Append('\n');
            foreach (NarrativeFragment fragment in chapter.fragments)
            {
                builder.Append("  label ").Append(fragment.name).Append(" line ").Append(fragment.line).Append('\n');
            }
        }
        return builder.ToString();
    }

    /// <summary>
    /// Lists diagnostics, one per line, followed by a summary.
    /// </summary>
    /// <param name="diagnostics">The diagnostics.</param>
    /// <returns>The report text.</returns>
    public static string DescribeDiagnostics(IReadOnlyCollection<NarrativeDiagnostic> diagnostics)
    {
        ArgumentNullException.ThrowIfNull(diagnostics);
        var builder = new StringBuilder();
        foreach (NarrativeDiagnostic diagnostic in diagnostics)
        {
            builder.Append(diagnostic.ToString()).Append('\n');
        }
        int errors = diagnostics.Count(static value => value.isError);
        builder.Append(errors).Append(" error(s), ").Append(diagnostics.Count - errors).Append(" warning(s)\n");
        return builder.ToString();
    }

    /// <summary>
    /// Lists variables with type, scope, default and reference counts.
    /// </summary>
    /// <param name="program">The compiled story.</param>
    /// <returns>The report text.</returns>
    public static string DescribeVariables(NarrativeProgram program)
    {
        var builder = new StringBuilder();
        foreach (NarrativeVariableUsage usage in FindVariableUsages(program))
        {
            builder.Append(usage.variable.name)
                .Append(" type=").Append(usage.variable.defaultValue.kind)
                .Append(" scope=").Append(usage.variable.scope)
                .Append(" default=").Append(usage.variable.defaultValue.ToString())
                .Append(" reads=").Append(usage.reads)
                .Append(" writes=").Append(usage.writes)
                .Append(" references=").Append(string.Join(",", usage.references))
                .Append('\n');
        }
        return builder.ToString();
    }

    /// <summary>
    /// Lists graph nodes and edges.
    /// </summary>
    /// <param name="graph">The graph.</param>
    /// <returns>The report text.</returns>
    public static string DescribeGraph(NarrativeGraph graph)
    {
        ArgumentNullException.ThrowIfNull(graph);
        var builder = new StringBuilder();
        foreach (NarrativeGraphNode node in graph.nodes)
        {
            builder.Append("node ").Append(node.name)
                .Append(" lines=").Append(node.lines)
                .Append(" menus=").Append(node.menus)
                .Append(node.isReachable ? string.Empty : " unreachable")
                .Append('\n');
        }
        foreach (NarrativeGraphEdge edge in graph.edges)
        {
            builder.Append("edge ").Append(edge.from).Append(" -> ").Append(edge.to).Append(' ').Append(edge.kind.ToString().ToLowerInvariant());
            if (edge.text.Length > 0)
            {
                builder.Append(" \"").Append(edge.text).Append('"');
            }
            builder.Append('\n');
        }
        return builder.ToString();
    }

    /// <summary>
    /// Lists every translatable line with its source text and translation, followed by completion statistics.
    /// </summary>
    /// <param name="program">The compiled story.</param>
    /// <param name="localization">The translation tables.</param>
    /// <param name="locale">The locale code.</param>
    /// <returns>The report text.</returns>
    public static string DescribeLocalization(
        NarrativeProgram program,
        NarrativeLocalization localization,
        string locale
    ) {
        ArgumentNullException.ThrowIfNull(program);
        ArgumentNullException.ThrowIfNull(localization);
        var builder = new StringBuilder();
        foreach (NarrativeLine line in program.lines)
        {
            string translation = localization.Translate(locale, line.lineID, string.Empty);
            builder.Append(line.lineID).Append('\t').Append(line.text).Append('\t').Append(translation).Append('\n');
        }
        NarrativeLocaleStatistics statistics = localization.GetStatistics(program, locale);
        builder.Append(locale)
            .Append(": ")
            .Append(statistics.translated)
            .Append('/')
            .Append(statistics.total)
            .Append(" translated (")
            .Append(statistics.percent.ToString("0.0", CultureInfo.InvariantCulture))
            .Append("%), ")
            .Append(statistics.stale)
            .Append(" stale\n");
        return builder.ToString();
    }

    /// <summary>
    /// Plays a story headlessly with scripted choices and records what happened.
    /// </summary>
    /// <param name="executor">A fresh executor.</param>
    /// <param name="choices">The choice index for each menu in order; the default choice is used when the list runs out.</param>
    /// <param name="maximumRequests">The maximum number of blocking requests to play.</param>
    /// <returns>The transcript followed by the final variables.</returns>
    public static string Play(
        NarrativeExecutor executor,
        IReadOnlyList<int> choices,
        int maximumRequests = 2000
    ) {
        ArgumentNullException.ThrowIfNull(executor);
        var builder = new StringBuilder();
        void Record(NarrativeRequest request)
        {
            switch (request.kind)
            {
                case NarrativeRequestKind.Dialogue:
                    builder.Append(request.speakerName.Length == 0 ? "narration" : request.speakerName).Append(": ").Append(NarrativeText.Strip(request.text)).Append('\n');
                    break;
                case NarrativeRequestKind.Menu:
                    builder.Append("menu: ").Append(request.text).Append(" [").Append(string.Join(" | ", request.choices.Select(static choice => choice.text))).Append("]\n");
                    break;
                case NarrativeRequestKind.End:
                    builder.Append("end\n");
                    break;
                case NarrativeRequestKind.Restore:
                    break;
                default:
                    builder.Append(request.kind.ToString().ToLowerInvariant()).Append(' ').Append(request.target).Append(' ').Append(request.variant);
                    foreach (KeyValuePair<string, NarrativeValue> pair in request.parameters)
                    {
                        builder.Append(' ').Append(pair.Key).Append('=').Append(pair.Value.ToString());
                    }
                    builder.Append('\n');
                    break;
            }
        }
        executor.requested += Record;
        try
        {
            NarrativeRequest? request = executor.Start();
            int menu = 0;
            for (int i = 0; request is not null && i < maximumRequests; i++)
            {
                if (request.kind == NarrativeRequestKind.Menu)
                {
                    int index = menu < (choices?.Count ?? 0) ? choices![menu] : -1;
                    menu++;
                    builder.Append("choose: ").Append(index < 0 ? "default" : index.ToString(CultureInfo.InvariantCulture)).Append('\n');
                    request = index < 0 ? executor.ChooseDefault() : executor.Choose(index);
                }
                else
                {
                    request = executor.Advance();
                }
            }
        }
        finally
        {
            executor.requested -= Record;
        }
        builder.Append("state: ").Append(executor.state).Append('\n');
        foreach (NarrativeVariableValue value in executor.variables.Capture(NarrativeVariableScope.Save).Concat(executor.variables.Capture(NarrativeVariableScope.Persistent)))
        {
            builder.Append(value.name).Append(" = ").Append(value.value.ToString()).Append('\n');
        }
        return builder.ToString();
    }
}
