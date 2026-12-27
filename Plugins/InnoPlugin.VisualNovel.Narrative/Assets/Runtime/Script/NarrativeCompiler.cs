using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace InnoPlugin.VisualNovel.Narrative;

/// <summary>
/// Compiles chapter scripts into a <see cref="NarrativeProgram"/> and reports structured diagnostics.
/// </summary>
public sealed class NarrativeCompiler
{
    internal static readonly string[] KEYWORDS =
    [
        "label", "define", "persistent", "character", "scene", "show", "hide", "play", "stop", "menu", "if", "elif", "else",
        "call", "jump", "return", "wait"
    ];

    private readonly NarrativeCommandRegistry m_registry;
    private readonly List<NarrativeDiagnostic> m_diagnostics = [];
    private readonly List<NarrativeInstruction> m_instructions = [];
    private readonly List<NarrativeLine> m_lines = [];
    private readonly Dictionary<string, NarrativeVariable> m_variables = new(StringComparer.Ordinal);
    private readonly Dictionary<string, NarrativeCharacter> m_characters = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> m_lineIDs = new(StringComparer.Ordinal);
    private readonly List<(NarrativeInstruction instruction, NarrativeStatement statement)> m_jumps = [];
    private string m_fragment = string.Empty;

    private NarrativeCompiler(NarrativeCommandRegistry registry)
    {
        m_registry = registry;
    }

    /// <summary>
    /// Gets the statement keywords of the script language.
    /// </summary>
    public static IReadOnlyList<string> keywords => KEYWORDS;

    /// <summary>
    /// Compiles a single-chapter story.
    /// </summary>
    /// <param name="source">The script text.</param>
    /// <param name="registry">The extension commands; the shared registry when null.</param>
    /// <returns>The compiled program, including diagnostics.</returns>
    public static NarrativeProgram Compile(
        string source,
        NarrativeCommandRegistry? registry = null
    ) => Compile([new NarrativeChapterSource { id = "main", name = "Main", source = source }], registry);

    /// <summary>
    /// Compiles a story made of chapters; labels are shared by all chapters.
    /// </summary>
    /// <param name="chapters">The chapter scripts in story order.</param>
    /// <param name="registry">The extension commands; the shared registry when null.</param>
    /// <returns>The compiled program, including diagnostics.</returns>
    public static NarrativeProgram Compile(
        IEnumerable<NarrativeChapterSource> chapters,
        NarrativeCommandRegistry? registry = null
    ) {
        ArgumentNullException.ThrowIfNull(chapters);
        return new NarrativeCompiler(registry ?? NarrativeCommandRegistry.shared).Run(chapters.ToArray());
    }

    private NarrativeProgram Run(NarrativeChapterSource[] sources)
    {
        var drafts = new List<List<NarrativeParser.FragmentDraft>>();
        var hash = new StringBuilder();
        for (int i = 0; i < sources.Length; i++)
        {
            string id = string.IsNullOrWhiteSpace(sources[i].id) ? $"chapter{i + 1}" : sources[i].id;
            drafts.Add(new NarrativeParser(i, id, sources[i].source ?? string.Empty, m_diagnostics).Parse());
            hash.Append(id).Append('\n').Append(sources[i].source).Append('\0');
        }
        foreach (NarrativeStatement statement in drafts.SelectMany(static list => list).SelectMany(static draft => Flatten(draft.statements)))
        {
            Declare(statement);
        }
        var labels = new Dictionary<string, NarrativeFragment>(StringComparer.Ordinal);
        var chapters = new List<NarrativeChapter>();
        for (int i = 0; i < sources.Length; i++)
        {
            var fragments = new List<NarrativeFragment>();
            foreach (NarrativeParser.FragmentDraft draft in drafts[i])
            {
                m_fragment = draft.name;
                int start = m_instructions.Count;
                EmitBlock(draft.statements);
                Emit(new NarrativeInstruction { opcode = NarrativeOpcode.Return, chapter = i, line = LastLine(draft), column = 1, fragment = draft.name });
                var fragment = new NarrativeFragment
                {
                    name = draft.name,
                    chapter = i,
                    line = draft.line,
                    isImplicit = draft.isImplicit,
                    statements = draft.statements,
                    start = start,
                    end = m_instructions.Count
                };
                if (!labels.TryAdd(draft.name, fragment))
                {
                    Report("VN2003", $"Label '{draft.name}' is already defined.", i, draft.line, draft.column, draft.name.Length + 6);
                }
                fragments.Add(fragment);
            }
            chapters.Add(
                new NarrativeChapter
                {
                    index = i,
                    id = string.IsNullOrWhiteSpace(sources[i].id) ? $"chapter{i + 1}" : sources[i].id,
                    name = string.IsNullOrWhiteSpace(sources[i].name) ? sources[i].id ?? $"Chapter {i + 1}" : sources[i].name,
                    fragments = fragments
                }
            );
        }
        foreach ((NarrativeInstruction instruction, NarrativeStatement statement) in m_jumps)
        {
            if (labels.TryGetValue(statement.target, out NarrativeFragment? fragment))
            {
                instruction.jump = fragment.start;
            }
            else
            {
                Report(
                    "VN2001",
                    $"Label '{statement.target}' does not exist.",
                    statement.chapter,
                    statement.line,
                    statement.column,
                    statement.target.Length + 5
                );
            }
        }
        NarrativeDiagnostic[] diagnostics = m_diagnostics
            .OrderBy(static value => value.chapter)
            .ThenBy(static value => value.line)
            .ThenBy(static value => value.column)
            .ToArray();
        return new NarrativeProgram(
            chapters,
            m_instructions,
            m_variables.Values.OrderBy(static value => value.chapter).ThenBy(static value => value.line).ToArray(),
            m_characters.Values.OrderBy(static value => value.chapter).ThenBy(static value => value.line).ToArray(),
            m_lines,
            diagnostics,
            Fnv(hash.ToString())
        );
    }

    /// <summary>
    /// Lists a statement tree in source order.
    /// </summary>
    /// <param name="statements">The root statements.</param>
    /// <returns>Every statement, parents before their children.</returns>
    public static IEnumerable<NarrativeStatement> Flatten(IEnumerable<NarrativeStatement> statements)
    {
        ArgumentNullException.ThrowIfNull(statements);
        foreach (NarrativeStatement statement in statements)
        {
            yield return statement;
            foreach (NarrativeStatement child in Flatten(statement.children))
            {
                yield return child;
            }
        }
    }

    private void Declare(NarrativeStatement statement)
    {
        if (statement.kind == NarrativeStatementKind.Character)
        {
            if (m_characters.ContainsKey(statement.target))
            {
                Report("VN2004", $"Character '{statement.target}' is already declared.", statement, statement.target.Length + 10);
                return;
            }
            m_characters.Add(
                statement.target,
                new NarrativeCharacter
                {
                    id = statement.target,
                    displayName = statement.text,
                    color = statement.arguments.FirstOrDefault(static value => value.name == "color").value.ToString(),
                    chapter = statement.chapter,
                    line = statement.line
                }
            );
            return;
        }
        bool define = statement.kind == NarrativeStatementKind.Define;
        if ((!define && statement.kind != NarrativeStatementKind.Assign) || statement.target.Length == 0)
        {
            return;
        }
        if (m_variables.TryGetValue(statement.target, out NarrativeVariable existing))
        {
            if (define && !existing.isImplicit)
            {
                Report("VN2004", $"Variable '{statement.target}' is already declared.", statement, statement.target.Length + 7);
            }
            else if (define)
            {
                Report("VN2006", $"Variable '{statement.target}' is used before its declaration.", statement, statement.target.Length + 7);
            }
            return;
        }
        NarrativeValue value = default;
        bool constant = false;
        try
        {
            NarrativeExpression expression = NarrativeExpression.Parse(statement.expression);
            if (expression.variables.Count == 0)
            {
                value = expression.Evaluate(ConstantContext.INSTANCE);
                constant = true;
            }
        }
        catch (NarrativeExpressionException)
        {
            // The emit pass reports the expression error at its exact column.
        }
        if (define && !constant && statement.expression.Length > 0)
        {
            Report("VN2007", "A declaration default must be a constant value.", statement, statement.target.Length + 7);
        }
        if (!define && (statement.variant != "=" || !constant))
        {
            value = constant ? NarrativeValue.Default(value.kind) : default;
        }
        m_variables.Add(
            statement.target,
            new NarrativeVariable
            {
                name = statement.target,
                scope = define && statement.isDefault ? NarrativeVariableScope.Persistent : NarrativeVariableScope.Save,
                defaultValue = define ? value : NarrativeValue.Default(value.kind),
                chapter = statement.chapter,
                line = statement.line,
                isImplicit = !define
            }
        );
    }

    private void EmitBlock(List<NarrativeStatement> statements)
    {
        for (int i = 0; i < statements.Count; i++)
        {
            NarrativeStatement statement = statements[i];
            switch (statement.kind)
            {
                case NarrativeStatementKind.Say:
                    statement.lineID = AssignLineID(statement);
                    Emit(Create(statement, NarrativeOpcode.Say));
                    break;
                case NarrativeStatementKind.Scene:
                    Emit(Create(statement, NarrativeOpcode.Scene));
                    break;
                case NarrativeStatementKind.Show:
                    Emit(Create(statement, NarrativeOpcode.Show));
                    break;
                case NarrativeStatementKind.Hide:
                    Emit(Create(statement, NarrativeOpcode.Hide));
                    break;
                case NarrativeStatementKind.Play:
                    Emit(Create(statement, NarrativeOpcode.Play));
                    break;
                case NarrativeStatementKind.Stop:
                    Emit(Create(statement, NarrativeOpcode.Stop));
                    break;
                case NarrativeStatementKind.Wait:
                    Emit(Create(statement, NarrativeOpcode.Wait));
                    break;
                case NarrativeStatementKind.Return:
                    Emit(Create(statement, NarrativeOpcode.Return));
                    break;
                case NarrativeStatementKind.Call:
                case NarrativeStatementKind.Jump:
                    NarrativeInstruction jump = Create(
                        statement,
                        statement.kind == NarrativeStatementKind.Call ? NarrativeOpcode.Call : NarrativeOpcode.Jump
                    );
                    Emit(jump);
                    m_jumps.Add((jump, statement));
                    break;
                case NarrativeStatementKind.Assign:
                    Emit(Create(statement, NarrativeOpcode.Assign, ParseExpression(statement, statement.expression)));
                    break;
                case NarrativeStatementKind.Extension:
                    Emit(Create(statement, NarrativeOpcode.Extension));
                    CheckExtension(statement);
                    break;
                case NarrativeStatementKind.Menu:
                    EmitMenu(statement);
                    break;
                case NarrativeStatementKind.If:
                    i = EmitConditional(statements, i);
                    break;
                case NarrativeStatementKind.Elif:
                case NarrativeStatementKind.Else:
                    Report("VN2008", $"'{statement.kind.ToString().ToLowerInvariant()}' must follow an 'if' block.", statement, 4);
                    EmitBlock(statement.children);
                    break;
                case NarrativeStatementKind.Choice:
                    Report("VN2008", "A choice must be inside a menu.", statement, statement.text.Length + 2);
                    break;
            }
        }
    }

    private void EmitMenu(NarrativeStatement statement)
    {
        if (statement.text.Length > 0)
        {
            statement.lineID = AssignLineID(statement);
        }
        var choices = new List<NarrativeChoice>();
        NarrativeStatement[] sources = statement.children.Where(static child => child.kind == NarrativeStatementKind.Choice).ToArray();
        foreach (NarrativeStatement child in sources)
        {
            child.lineID = AssignLineID(child);
            choices.Add(
                new NarrativeChoice
                {
                    lineID = child.lineID,
                    text = child.text,
                    isDefault = child.isDefault,
                    line = child.line,
                    condition = child.expression.Length == 0 ? null : ParseExpression(child, child.expression)
                }
            );
        }
        if (choices.Count == 0)
        {
            Report("VN2009", "A menu needs at least one choice.", statement, 4);
        }
        if (choices.Count(static choice => choice.isDefault) > 1)
        {
            Report("VN2010", "Only one choice can be the default.", statement, 4);
        }
        NarrativeInstruction menu = Create(statement, NarrativeOpcode.Menu, null, choices);
        Emit(menu);
        var exits = new List<NarrativeInstruction>();
        for (int i = 0; i < sources.Length; i++)
        {
            choices[i].jump = m_instructions.Count;
            EmitBlock(sources[i].children);
            exits.Add(Emit(Synthetic(NarrativeOpcode.Goto, sources[i])));
        }
        foreach (NarrativeInstruction exit in exits)
        {
            exit.jump = m_instructions.Count;
        }
        menu.jump = m_instructions.Count;
    }

    private int EmitConditional(
        List<NarrativeStatement> statements,
        int index
    ) {
        var exits = new List<NarrativeInstruction>();
        int i = index;
        while (i < statements.Count)
        {
            NarrativeStatement statement = statements[i];
            bool first = i == index;
            if (!first && statement.kind is not (NarrativeStatementKind.Elif or NarrativeStatementKind.Else))
            {
                break;
            }
            if (statement.kind == NarrativeStatementKind.Else)
            {
                EmitBlock(statement.children);
                i++;
                break;
            }
            NarrativeInstruction branch = Create(statement, NarrativeOpcode.Branch, ParseExpression(statement, statement.expression));
            Emit(branch);
            EmitBlock(statement.children);
            exits.Add(Emit(Synthetic(NarrativeOpcode.Goto, statement)));
            branch.jump = m_instructions.Count;
            i++;
        }
        foreach (NarrativeInstruction exit in exits)
        {
            exit.jump = m_instructions.Count;
        }
        return i - 1;
    }

    private NarrativeInstruction Synthetic(
        NarrativeOpcode opcode,
        NarrativeStatement owner
    ) => new() { opcode = opcode, chapter = owner.chapter, line = owner.line, column = owner.column, fragment = m_fragment };

    private NarrativeInstruction Create(
        NarrativeStatement statement,
        NarrativeOpcode opcode,
        NarrativeExpression? expression = null,
        List<NarrativeChoice>? choices = null
    ) {
        var expressions = new NarrativeExpression?[statement.arguments.Count];
        for (int i = 0; i < expressions.Length; i++)
        {
            NarrativeArgument argument = statement.arguments[i];
            if (opcode == NarrativeOpcode.Extension
                && argument.expression.Length == 0
                && argument.value.kind == NarrativeValueKind.Text
                && m_variables.ContainsKey(argument.value.text)
            ) {
                argument.expression = argument.value.text;
                statement.arguments[i] = argument;
            }
            if (argument.expression.Length > 0)
            {
                expressions[i] = ParseExpression(statement, argument.expression);
            }
        }
        if (opcode == NarrativeOpcode.Say)
        {
            CheckInterpolation(statement);
        }
        return new NarrativeInstruction
        {
            opcode = opcode,
            chapter = statement.chapter,
            line = statement.line,
            column = statement.column,
            fragment = m_fragment,
            lineID = statement.lineID,
            speaker = statement.speaker,
            text = statement.text,
            target = statement.target,
            variant = statement.variant,
            expression = expression,
            arguments = statement.arguments.ToArray(),
            argumentExpressions = expressions,
            choices = choices is null ? Array.Empty<NarrativeChoice>() : choices
        };
    }

    private NarrativeInstruction Emit(NarrativeInstruction instruction)
    {
        instruction.index = m_instructions.Count;
        m_instructions.Add(instruction);
        return instruction;
    }

    private NarrativeExpression? ParseExpression(
        NarrativeStatement statement,
        string text
    ) {
        try
        {
            NarrativeExpression expression = NarrativeExpression.Parse(text);
            foreach (string name in expression.variables)
            {
                if (!m_variables.ContainsKey(name))
                {
                    Report("VN2002", $"Variable '{name}' is not declared.", statement, Math.Max(1, text.Length));
                }
            }
            return expression;
        }
        catch (NarrativeExpressionException exception)
        {
            Report("VN1012", exception.Message, statement, Math.Max(1, text.Length));
            return null;
        }
    }

    private void CheckInterpolation(NarrativeStatement statement)
    {
        foreach (string name in NarrativeText.FindVariables(statement.text))
        {
            if (!m_variables.ContainsKey(name))
            {
                Report("VN2002", $"Variable '{name}' is not declared.", statement, statement.text.Length + 2);
            }
        }
    }

    private void CheckExtension(NarrativeStatement statement)
    {
        NarrativeCommandDefinition? definition = m_registry.Find(statement.target);
        if (definition is null)
        {
            Report(
                "VN2005",
                $"Extension command '{statement.target}' is not registered; it is still requested at run time.",
                statement,
                statement.target.Length + 1,
                NarrativeDiagnosticSeverity.Warning
            );
            return;
        }
        foreach (NarrativeCommandParameter parameter in definition.parameters)
        {
            if (parameter.required && !statement.arguments.Any(argument => argument.name == parameter.name))
            {
                Report("VN2011", $"Command '{definition.id}' requires parameter '{parameter.name}'.", statement, statement.target.Length + 1);
            }
        }
        foreach (NarrativeArgument argument in statement.arguments)
        {
            NarrativeCommandParameter? parameter = definition.parameters.FirstOrDefault(value => value.name == argument.name);
            if (parameter is null)
            {
                Report("VN2012", $"Command '{definition.id}' has no parameter '{argument.name}'.", statement, statement.target.Length + 1);
            }
            else if (argument.expression.Length == 0
                     && parameter.kind == NarrativeValueKind.Number
                     && argument.value.kind == NarrativeValueKind.Text
            ) {
                Report("VN2013", $"Parameter '{argument.name}' of '{definition.id}' expects a number.", statement, statement.target.Length + 1);
            }
        }
    }

    private string AssignLineID(NarrativeStatement statement)
    {
        string id = statement.lineID;
        bool explicitID = id.Length > 0;
        if (!explicitID)
        {
            id = $"{m_fragment}_{Fnv(statement.speaker + "\n" + statement.text)}";
        }
        if (m_lineIDs.TryGetValue(id, out int count))
        {
            m_lineIDs[id] = count + 1;
            if (explicitID)
            {
                Report("VN2014", $"Line identity '{id}' is already used.", statement, 1);
            }
            id = $"{id}_{count + 1}";
        }
        else
        {
            m_lineIDs.Add(id, 1);
        }
        m_lines.Add(
            new NarrativeLine
            {
                lineID = id,
                speaker = statement.speaker,
                text = statement.text,
                kind = statement.kind,
                chapter = statement.chapter,
                line = statement.line
            }
        );
        return id;
    }

    private static int LastLine(NarrativeParser.FragmentDraft draft)
        => Flatten(draft.statements).Select(static statement => statement.line).DefaultIfEmpty(draft.line).Max();

    private void Report(
        string code,
        string message,
        NarrativeStatement statement,
        int length,
        NarrativeDiagnosticSeverity severity = NarrativeDiagnosticSeverity.Error
    ) => m_diagnostics.Add(
        new NarrativeDiagnostic
        {
            code = code,
            severity = severity,
            message = message,
            chapter = statement.chapter,
            line = statement.line,
            column = statement.column,
            length = Math.Max(1, length)
        }
    );

    private void Report(
        string code,
        string message,
        int chapter,
        int line,
        int column,
        int length
    ) => m_diagnostics.Add(
        new NarrativeDiagnostic
        {
            code = code,
            severity = NarrativeDiagnosticSeverity.Error,
            message = message,
            chapter = chapter,
            line = line,
            column = column,
            length = Math.Max(1, length)
        }
    );

    internal static string Fnv(string text)
    {
        uint hash = 2166136261;
        foreach (char value in text)
        {
            hash = unchecked((hash ^ value) * 16777619);
        }
        return hash.ToString("x8", System.Globalization.CultureInfo.InvariantCulture);
    }

    private sealed class ConstantContext : INarrativeExpressionContext
    {
        public static readonly ConstantContext INSTANCE = new();

        public NarrativeValue GetVariable(string name) => default;

        public bool IsSeen(string lineID) => false;

        public int NextRandom(
            int minimum,
            int maximum
        ) => minimum;
    }
}
