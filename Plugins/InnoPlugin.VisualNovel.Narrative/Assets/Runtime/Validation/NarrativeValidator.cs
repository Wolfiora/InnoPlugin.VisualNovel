using System;
using System.Collections.Generic;
using System.Linq;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Checks a compiled story for problems the compiler accepts: undeclared characters, missing assets, unreachable code and unused variables.
/// </summary>
public static class NarrativeValidator
{
    /// <summary>
    /// Validates a program.
    /// </summary>
    /// <param name="program">The compiled story.</param>
    /// <param name="assetExists">
    /// Tests whether an asset reference resolves, given its kind (<c>scene</c>, <c>show</c> or <c>audio</c>) and name; assets are not checked when null.
    /// </param>
    /// <returns>The compiler diagnostics followed by the validation findings, ordered by location.</returns>
    public static NarrativeDiagnostic[] Validate(
        NarrativeProgram program,
        Func<string, string, bool>? assetExists = null
    ) {
        ArgumentNullException.ThrowIfNull(program);
        var findings = new List<NarrativeDiagnostic>(program.diagnostics);
        var read = new HashSet<string>(StringComparer.Ordinal);
        foreach (NarrativeInstruction instruction in program.instructions)
        {
            if (instruction.opcode == NarrativeOpcode.Say
                && instruction.speaker.Length > 0
                && program.FindCharacter(instruction.speaker) is null
            ) {
                findings.Add(Warn("VN3001", $"Character '{instruction.speaker}' is not declared.", instruction, instruction.speaker.Length));
            }
            if (assetExists is not null)
            {
                string? kind = instruction.opcode switch
                {
                    NarrativeOpcode.Scene => "scene",
                    NarrativeOpcode.Show => "show",
                    NarrativeOpcode.Play => "audio",
                    _ => null
                };
                string name = instruction.opcode == NarrativeOpcode.Play ? instruction.variant : instruction.target;
                if (kind is not null && !assetExists(kind, name))
                {
                    findings.Add(Warn("VN3004", $"Asset '{name}' ({kind}) cannot be resolved.", instruction, name.Length + kind.Length + 1));
                }
            }
            foreach (string name in instruction.expression?.variables ?? [])
            {
                read.Add(name);
            }
            foreach (NarrativeExpression? expression in instruction.argumentExpressions)
            {
                read.UnionWith(expression?.variables ?? []);
            }
            read.UnionWith(NarrativeText.FindVariables(instruction.text));
            foreach (NarrativeChoice choice in instruction.choices)
            {
                read.UnionWith(choice.condition?.variables ?? []);
                read.UnionWith(NarrativeText.FindVariables(choice.text));
            }
        }
        foreach (NarrativeVariable variable in program.variables.Where(variable => !read.Contains(variable.name)))
        {
            findings.Add(
                new NarrativeDiagnostic
                {
                    code = "VN3003",
                    severity = NarrativeDiagnosticSeverity.Warning,
                    message = $"Variable '{variable.name}' is never read.",
                    chapter = variable.chapter,
                    line = variable.line,
                    column = 1,
                    length = variable.name.Length
                }
            );
        }
        bool[] reachable = FindReachable(program);
        bool inside = false;
        foreach (NarrativeInstruction instruction in program.instructions)
        {
            bool dead = !reachable[instruction.index] && instruction.opcode is not (NarrativeOpcode.Goto or NarrativeOpcode.Return);
            if (dead && !inside)
            {
                findings.Add(Warn("VN3002", $"Unreachable code in '{instruction.fragment}'.", instruction, 1));
            }
            inside = dead || (inside && !reachable[instruction.index]);
        }
        return findings
            .OrderBy(static value => value.chapter)
            .ThenBy(static value => value.line)
            .ThenBy(static value => value.column)
            .ToArray();
    }

    /// <summary>
    /// Finds the instructions that execution can reach from the program entry.
    /// </summary>
    /// <param name="program">The compiled story.</param>
    /// <returns>One flag per instruction.</returns>
    public static bool[] FindReachable(NarrativeProgram program)
    {
        ArgumentNullException.ThrowIfNull(program);
        bool[] reachable = new bool[program.instructions.Count];
        var pending = new Stack<int>();
        if (program.entry is { } entry)
        {
            pending.Push(entry.start);
        }
        while (pending.Count > 0)
        {
            int index = pending.Pop();
            if (index < 0 || index >= reachable.Length || reachable[index])
            {
                continue;
            }
            reachable[index] = true;
            NarrativeInstruction instruction = program.instructions[index];
            switch (instruction.opcode)
            {
                case NarrativeOpcode.Goto:
                case NarrativeOpcode.Jump:
                    pending.Push(instruction.jump);
                    break;
                case NarrativeOpcode.Return:
                    break;
                case NarrativeOpcode.Menu:
                    foreach (NarrativeChoice choice in instruction.choices)
                    {
                        pending.Push(choice.jump);
                    }
                    break;
                case NarrativeOpcode.Branch:
                case NarrativeOpcode.Call:
                    pending.Push(instruction.jump);
                    pending.Push(index + 1);
                    break;
                default:
                    pending.Push(index + 1);
                    break;
            }
        }
        return reachable;
    }

    private static NarrativeDiagnostic Warn(
        string code,
        string message,
        NarrativeInstruction instruction,
        int length
    ) => new()
    {
        code = code,
        severity = NarrativeDiagnosticSeverity.Warning,
        message = message,
        chapter = instruction.chapter,
        line = instruction.line,
        column = instruction.column,
        length = Math.Max(1, length)
    };
}
