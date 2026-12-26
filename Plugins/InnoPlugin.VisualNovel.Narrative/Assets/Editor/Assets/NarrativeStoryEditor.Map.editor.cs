using System;
using System.Collections.Generic;
using System.Linq;
using InnoPlugin.VisualNovel.Narrative;

namespace InnoPlugin.VisualNovel.Narrative.Editor;

public sealed partial class NarrativeStoryEditor
{
    private const float NODE_WIDTH = 150;
    private const float NODE_HEIGHT = 46;

    private static bool DrawMap(
        NarrativeForm form,
        View view,
        NarrativeProgram program
    ) {
        form.Heading("Narrative Map");
        string[] scopes = ["Story (chapters)", "All labels", .. program.chapters.Select(static chapter => $"Labels in {chapter.name}")];
        view.scope = Math.Clamp(view.scope, 0, scopes.Length - 1);
        form.Index("Scope", ref view.scope, scopes);
        NarrativeGraph graph = view.scope == 0 ? NarrativeGraph.BuildChapters(program) : NarrativeGraph.BuildLabels(program, view.scope - 2);
        if (graph.nodes.Count == 0)
        {
            form.Label("Nothing to show yet. Add script lines to the story.");
            return false;
        }
        float stepX = NODE_WIDTH + 70;
        float stepY = NODE_HEIGHT + 26;
        float height = (graph.nodes.Max(static node => node.row) + 1) * stepY + 20;
        var positions = graph.nodes.ToDictionary(static node => node.name, node => (x: 12 + node.column * stepX, y: 12 + node.row * stepY));
        form.Canvas(height);
        form.Fill(0, 0, form.width, height, NarrativeForm.SURFACE);
        foreach (NarrativeGraphEdge edge in graph.edges)
        {
            if (!positions.TryGetValue(edge.from, out (float x, float y) from) || !positions.TryGetValue(edge.to, out (float x, float y) to))
            {
                continue;
            }
            string color = edge.kind switch
            {
                NarrativeGraphEdgeKind.Choice => NarrativeForm.WARNING,
                NarrativeGraphEdgeKind.Call => NarrativeForm.STRING,
                _ => NarrativeForm.METHOD
            };
            float startX = from.x + NODE_WIDTH;
            float startY = from.y + NODE_HEIGHT / 2;
            float endX = to.x;
            float endY = to.y + NODE_HEIGHT / 2;
            float middle = startX + 35;
            form.Line(startX, startY, middle, startY, color);
            form.Line(middle, startY, middle, endY, color);
            form.Line(middle, endY, endX, endY, color);
            form.Line(endX - 6, endY - 4, endX, endY, color);
            form.Line(endX - 6, endY + 4, endX, endY, color);
            if (edge.text.Length > 0)
            {
                form.Caption(Shorten(edge.text, 66), middle + 3, endY - 16, 66, 14, color);
            }
        }
        foreach (NarrativeGraphNode node in graph.nodes)
        {
            (float x, float y) = positions[node.name];
            bool selected = node.name == view.node;
            form.Fill(x, y, NODE_WIDTH, NODE_HEIGHT, selected ? NarrativeForm.SELECTION : NarrativeForm.BACKGROUND);
            form.Outline(x, y, NODE_WIDTH, NODE_HEIGHT, selected ? NarrativeForm.ACCENT : node.isReachable ? NarrativeForm.BORDER : NarrativeForm.WARNING);
            form.Fill(x, y, 4, NODE_HEIGHT, view.scope == 0 ? NarrativeForm.TYPE : NarrativeForm.METHOD);
            form.Caption(Shorten(node.name, NODE_WIDTH - 16), x + 10, y + 4, NODE_WIDTH - 14, 18, NarrativeForm.TEXT);
            form.Caption(
                $"{node.lines} lines · {node.menus} menus" + (node.isReachable ? string.Empty : " · unreachable"),
                x + 10,
                y + 24,
                NODE_WIDTH - 14,
                16,
                NarrativeForm.MUTED
            );
            if (form.Hit("node/" + node.name, x, y, NODE_WIDTH, NODE_HEIGHT))
            {
                view.node = node.name;
            }
        }
        form.EndCanvas();
        form.Label("Blue: jump  ·  Green: call  ·  Yellow: choice");

        NarrativeGraphNode? focus = graph.nodes.Where(node => node.name == view.node).Select(static node => (NarrativeGraphNode?)node).FirstOrDefault();
        if (focus is { } found)
        {
            form.Heading("Selection");
            form.Label(view.scope == 0 ? $"Chapter {found.chapter + 1}: {found.name}" : $"Label {found.name} · chapter {found.chapter + 1}, line {found.line}");
            foreach (NarrativeGraphEdge edge in graph.edges.Where(edge => edge.from == found.name))
            {
                form.Label($"→ {edge.to} ({edge.kind.ToString().ToLowerInvariant()}{(edge.text.Length > 0 ? ": " + edge.text : string.Empty)})");
            }
            foreach (NarrativeGraphEdge edge in graph.edges.Where(edge => edge.to == found.name))
            {
                form.Label($"← {edge.from} ({edge.kind.ToString().ToLowerInvariant()})");
            }
            if (form.Button("Open in Script"))
            {
                view.tab = 0;
                view.chapter = found.chapter;
                view.line = Math.Max(1, found.line);
            }
        }
        return false;
    }
}
