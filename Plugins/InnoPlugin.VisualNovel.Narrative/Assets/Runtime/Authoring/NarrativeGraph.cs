using System;
using System.Collections.Generic;
using System.Linq;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Describes how a story flows between labels or chapters, with a layered layout for map views.
/// </summary>
public sealed class NarrativeGraph
{
    private NarrativeGraph(
        NarrativeGraphNode[] nodes,
        NarrativeGraphEdge[] edges
    ) {
        this.nodes = nodes;
        this.edges = edges;
    }

    /// <summary>
    /// Gets the nodes in story order.
    /// </summary>
    public IReadOnlyList<NarrativeGraphNode> nodes { get; }

    /// <summary>
    /// Gets the edges in source order.
    /// </summary>
    public IReadOnlyList<NarrativeGraphEdge> edges { get; }

    /// <summary>
    /// Builds the label graph of a story or of one chapter.
    /// </summary>
    /// <param name="program">The compiled story.</param>
    /// <param name="chapter">The chapter index, or minus one for every chapter.</param>
    /// <returns>The graph of labels, choices, jumps and calls.</returns>
    public static NarrativeGraph BuildLabels(
        NarrativeProgram program,
        int chapter = -1
    ) {
        ArgumentNullException.ThrowIfNull(program);
        bool[] reachable = NarrativeValidator.FindReachable(program);
        NarrativeFragment[] fragments = program.fragments.Where(fragment => chapter < 0 || fragment.chapter == chapter).ToArray();
        var edges = new List<NarrativeGraphEdge>();
        var nodes = new List<NarrativeGraphNode>();
        foreach (NarrativeFragment fragment in fragments)
        {
            NarrativeInstruction[] body = program.instructions.Skip(fragment.start).Take(fragment.end - fragment.start).ToArray();
            var choiceText = new Dictionary<int, string>();
            foreach (NarrativeInstruction menu in body.Where(static instruction => instruction.opcode == NarrativeOpcode.Menu))
            {
                for (int i = 0; i < menu.choices.Count; i++)
                {
                    int end = i + 1 < menu.choices.Count ? menu.choices[i + 1].jump : menu.jump;
                    for (int index = menu.choices[i].jump; index < end; index++)
                    {
                        choiceText[index] = NarrativeText.Strip(menu.choices[i].text);
                    }
                }
            }
            foreach (NarrativeInstruction instruction in body.Where(static instruction => instruction.opcode is NarrativeOpcode.Jump or NarrativeOpcode.Call))
            {
                bool choice = choiceText.TryGetValue(instruction.index, out string? text);
                edges.Add(
                    new NarrativeGraphEdge
                    {
                        from = fragment.name,
                        to = instruction.target,
                        kind = choice ? NarrativeGraphEdgeKind.Choice
                            : instruction.opcode == NarrativeOpcode.Call ? NarrativeGraphEdgeKind.Call : NarrativeGraphEdgeKind.Jump,
                        text = text ?? string.Empty,
                        line = instruction.line
                    }
                );
            }
            nodes.Add(
                new NarrativeGraphNode
                {
                    name = fragment.name,
                    chapter = fragment.chapter,
                    line = fragment.line,
                    lines = body.Count(static instruction => instruction.opcode == NarrativeOpcode.Say),
                    menus = body.Count(static instruction => instruction.opcode == NarrativeOpcode.Menu),
                    isReachable = fragment.start < reachable.Length && reachable[fragment.start]
                }
            );
        }
        return Layout(nodes, edges);
    }

    /// <summary>
    /// Builds the project graph: one node per chapter, connected where a chapter transfers to a label of another chapter.
    /// </summary>
    /// <param name="program">The compiled story.</param>
    /// <returns>The chapter graph.</returns>
    public static NarrativeGraph BuildChapters(NarrativeProgram program)
    {
        ArgumentNullException.ThrowIfNull(program);
        NarrativeGraph labels = BuildLabels(program);
        var owner = program.fragments.ToDictionary(static fragment => fragment.name, static fragment => fragment.chapter);
        var nodes = program.chapters
            .Select(chapter => new NarrativeGraphNode
            {
                name = chapter.name,
                chapter = chapter.index,
                lines = labels.nodes.Where(node => node.chapter == chapter.index).Sum(static node => node.lines),
                menus = labels.nodes.Where(node => node.chapter == chapter.index).Sum(static node => node.menus),
                isReachable = labels.nodes.Any(node => node.chapter == chapter.index && node.isReachable)
            })
            .ToList();
        var edges = new List<NarrativeGraphEdge>();
        foreach (NarrativeGraphEdge edge in labels.edges)
        {
            if (owner.TryGetValue(edge.from, out int from) && owner.TryGetValue(edge.to, out int to) && from != to)
            {
                edges.Add(
                    new NarrativeGraphEdge
                    {
                        from = program.chapters[from].name,
                        to = program.chapters[to].name,
                        kind = edge.kind,
                        text = edge.text.Length > 0 ? edge.text : edge.to,
                        line = edge.line
                    }
                );
            }
        }
        return Layout(nodes, edges);
    }

    private static NarrativeGraph Layout(
        List<NarrativeGraphNode> nodes,
        List<NarrativeGraphEdge> edges
    ) {
        var column = new Dictionary<string, int>(StringComparer.Ordinal);
        var pending = new Queue<string>();
        if (nodes.Count > 0)
        {
            column[nodes[0].name] = 0;
            pending.Enqueue(nodes[0].name);
        }
        while (pending.Count > 0)
        {
            string name = pending.Dequeue();
            foreach (NarrativeGraphEdge edge in edges.Where(edge => edge.from == name))
            {
                if (!column.ContainsKey(edge.to) && nodes.Any(node => node.name == edge.to))
                {
                    column[edge.to] = column[name] + 1;
                    pending.Enqueue(edge.to);
                }
            }
        }
        int orphan = column.Count == 0 ? 0 : column.Values.Max() + 1;
        var rows = new Dictionary<int, int>();
        for (int i = 0; i < nodes.Count; i++)
        {
            NarrativeGraphNode node = nodes[i];
            node.column = column.GetValueOrDefault(node.name, orphan);
            node.row = rows.GetValueOrDefault(node.column);
            rows[node.column] = node.row + 1;
            nodes[i] = node;
        }
        return new NarrativeGraph(nodes.ToArray(), edges.ToArray());
    }
}
