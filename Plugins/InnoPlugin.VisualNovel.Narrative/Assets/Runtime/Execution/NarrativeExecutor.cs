using System;
using System.Collections.Generic;
using System.Linq;

namespace InnoPlugin.VisualNovel.Narrative;

/// <summary>
/// Runs a compiled story headlessly and deterministically, emitting neutral presentation requests.
/// </summary>
public sealed class NarrativeExecutor : INarrativeExpressionContext
{
    private const int MAXIMUM_HISTORY = 256;
    private const int MAXIMUM_STEPS = 100000;
    private const long RANDOM_SEED = 0x2545F4914F6CDD1D;

    private readonly NarrativeCommandRegistry m_registry;
    private readonly List<int> m_callStack = [];
    private readonly List<NarrativeBacklogEntry> m_backlog = [];
    private readonly List<NarrativeCheckpoint> m_history = [];
    private readonly HashSet<string> m_seen = new(StringComparer.Ordinal);
    private readonly List<NarrativeStageEntry> m_stage = [];
    private NarrativeCheckpoint m_current;
    private int m_instruction;
    private long m_random = RANDOM_SEED;
    private string m_locale = string.Empty;

    /// <summary>
    /// Creates an executor for a program without errors.
    /// </summary>
    /// <param name="program">The compiled story.</param>
    /// <param name="localization">The translation and voice tables; an empty set when null.</param>
    /// <param name="registry">The extension commands; the shared registry when null.</param>
    public NarrativeExecutor(
        NarrativeProgram program,
        NarrativeLocalization? localization = null,
        NarrativeCommandRegistry? registry = null
    ) {
        ArgumentNullException.ThrowIfNull(program);
        if (program.hasErrors)
        {
            throw new InvalidOperationException("A narrative program with compile errors cannot be executed.");
        }
        this.program = program;
        this.localization = localization ?? new NarrativeLocalization();
        m_registry = registry ?? NarrativeCommandRegistry.shared;
        variables = new NarrativeVariableStore();
        variables.Declare(program.variables);
    }

    /// <summary>
    /// Raised for every presentation request, after the presenter handled it.
    /// </summary>
    public event Action<NarrativeRequest>? requested;

    /// <summary>
    /// Raised before an instruction runs; used by debuggers and traces.
    /// </summary>
    public event Action<NarrativeInstruction>? stepping;

    /// <summary>
    /// Gets the compiled story.
    /// </summary>
    public NarrativeProgram program { get; }

    /// <summary>
    /// Gets the translation and voice tables.
    /// </summary>
    public NarrativeLocalization localization { get; }

    /// <summary>
    /// Gets the live variables of both scopes.
    /// </summary>
    public NarrativeVariableStore variables { get; }

    /// <summary>
    /// Gets or sets the host that receives presentation requests.
    /// </summary>
    public INarrativePresenter? presenter { get; set; }

    /// <summary>
    /// Gets what the executor is doing.
    /// </summary>
    public NarrativeExecutionState state { get; private set; }

    /// <summary>
    /// Gets the blocking request the executor waits on, or null.
    /// </summary>
    public NarrativeRequest? pending { get; private set; }

    /// <summary>
    /// Gets the instruction that runs next, or the blocking instruction while waiting; null when finished.
    /// </summary>
    public NarrativeInstruction? currentInstruction
        => state is NarrativeExecutionState.Finished or NarrativeExecutionState.Idle || m_instruction >= program.instructions.Count
            ? null
            : program.instructions[m_instruction];

    /// <summary>
    /// Gets the return addresses of active calls, outermost first.
    /// </summary>
    public IReadOnlyList<int> callStack => m_callStack;

    /// <summary>
    /// Gets the reading history, oldest first.
    /// </summary>
    public IReadOnlyList<NarrativeBacklogEntry> backlog => m_backlog;

    /// <summary>
    /// Gets the lasting presentation requests: the current scene, shown targets and looping audio.
    /// </summary>
    public IReadOnlyList<NarrativeStageEntry> stage => m_stage;

    /// <summary>
    /// Gets whether an earlier checkpoint exists.
    /// </summary>
    public bool canRollback => m_history.Count > 0;

    /// <summary>
    /// Gets or sets the voice locale; empty text selects the default voice.
    /// </summary>
    public string voiceLocale { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the text locale; empty text selects the source language. Setting it re-emits the pending request.
    /// </summary>
    public string locale
    {
        get => m_locale;
        set
        {
            m_locale = value ?? string.Empty;
            if (pending is not null && state is NarrativeExecutionState.WaitingForAdvance or NarrativeExecutionState.WaitingForChoice)
            {
                NarrativeInstruction instruction = program.instructions[m_instruction];
                if (instruction.opcode is NarrativeOpcode.Say or NarrativeOpcode.Menu)
                {
                    pending = instruction.opcode == NarrativeOpcode.Say ? CreateDialogue(instruction, pending.isSeen) : CreateMenu(instruction);
                    Send(pending);
                }
            }
        }
    }

    /// <summary>
    /// Starts a new playthrough: save variables reset, history clears and execution runs to the first blocking request.
    /// </summary>
    /// <param name="label">The label to start from; the program entry when null.</param>
    /// <returns>The first blocking request, or null when the story finished immediately.</returns>
    public NarrativeRequest? Start(string? label = null)
    {
        NarrativeFragment? fragment = label is null ? program.entry : program.FindLabel(label);
        if (fragment is null)
        {
            throw new ArgumentException($"Label '{label}' does not exist.", nameof(label));
        }
        variables.Reset(NarrativeVariableScope.Save);
        m_callStack.Clear();
        m_backlog.Clear();
        m_history.Clear();
        m_stage.Clear();
        m_random = RANDOM_SEED;
        m_instruction = fragment.start;
        pending = null;
        state = NarrativeExecutionState.Running;
        return Run(false);
    }

    /// <summary>
    /// Continues after dialogue, a wait or a blocking command, up to the next blocking request.
    /// </summary>
    /// <returns>The next blocking request; the unchanged menu while a choice is pending; null when the story finished.</returns>
    public NarrativeRequest? Advance()
    {
        if (state == NarrativeExecutionState.Idle)
        {
            return Start();
        }
        if (state == NarrativeExecutionState.WaitingForChoice || state == NarrativeExecutionState.Finished)
        {
            return pending;
        }
        if (state == NarrativeExecutionState.WaitingForAdvance)
        {
            Leave();
        }
        return Run(false);
    }

    /// <summary>
    /// Runs exactly one instruction; used by debuggers.
    /// </summary>
    /// <returns>The blocking request produced by the instruction, or null.</returns>
    public NarrativeRequest? Step()
    {
        if (state == NarrativeExecutionState.Idle)
        {
            NarrativeFragment? fragment = program.entry;
            if (fragment is null)
            {
                state = NarrativeExecutionState.Finished;
                return null;
            }
            variables.Reset(NarrativeVariableScope.Save);
            m_instruction = fragment.start;
            state = NarrativeExecutionState.Running;
        }
        if (state == NarrativeExecutionState.WaitingForChoice || state == NarrativeExecutionState.Finished)
        {
            return pending;
        }
        if (state == NarrativeExecutionState.WaitingForAdvance)
        {
            Leave();
        }
        return Run(true);
    }

    /// <summary>
    /// Selects a menu choice and continues to the next blocking request.
    /// </summary>
    /// <param name="index">The index of the choice inside the pending menu request.</param>
    /// <returns>The next blocking request, or null when the story finished.</returns>
    public NarrativeRequest? Choose(int index)
    {
        if (state != NarrativeExecutionState.WaitingForChoice || pending is null)
        {
            throw new InvalidOperationException("No menu is waiting for a choice.");
        }
        if ((index < 0 || index >= pending.choices.Count) || !pending.choices[index].isEnabled)
        {
            throw new ArgumentOutOfRangeException(nameof(index), "The choice does not exist or is disabled.");
        }
        NarrativeInstruction menu = program.instructions[m_instruction];
        NarrativeRequestChoice choice = pending.choices[index];
        m_seen.Add(choice.lineID);
        m_backlog.Add(
            new NarrativeBacklogEntry { kind = NarrativeBacklogKind.Choice, lineID = choice.lineID, speaker = string.Empty, text = choice.text, voice = string.Empty }
        );
        Remember();
        m_instruction = menu.choices[index].jump;
        pending = null;
        state = NarrativeExecutionState.Running;
        return Run(false);
    }

    /// <summary>
    /// Selects the default choice of the pending menu, or the first enabled choice.
    /// </summary>
    /// <returns>The next blocking request, or null when the story finished.</returns>
    public NarrativeRequest? ChooseDefault()
    {
        if (pending is null || state != NarrativeExecutionState.WaitingForChoice)
        {
            throw new InvalidOperationException("No menu is waiting for a choice.");
        }
        NarrativeRequestChoice? choice = pending.choices.FirstOrDefault(static value => value.isDefault && value.isEnabled)
            ?? pending.choices.FirstOrDefault(static value => value.isEnabled);
        return Choose(choice?.index ?? 0);
    }

    /// <summary>
    /// Returns to the previous blocking request, restoring variables, stage and backlog; seen lines stay seen.
    /// </summary>
    /// <returns>The restored blocking request, or the unchanged pending request when no checkpoint exists.</returns>
    public NarrativeRequest? Rollback()
    {
        if (m_history.Count == 0)
        {
            return pending;
        }
        NarrativeCheckpoint checkpoint = m_history[^1];
        m_history.RemoveAt(m_history.Count - 1);
        Apply(checkpoint);
        return Resume();
    }

    /// <summary>
    /// Captures the complete execution state; persistent variables are captured separately.
    /// </summary>
    /// <returns>A snapshot that <see cref="Restore"/> accepts.</returns>
    public NarrativeSnapshot CaptureSnapshot()
        => new()
        {
            programHash = program.hash,
            state = state,
            current = pending is not null ? m_current : CaptureCheckpoint(),
            history = m_history.ToArray(),
            backlog = m_backlog.ToArray(),
            seen = m_seen.OrderBy(static value => value, StringComparer.Ordinal).ToArray(),
            locale = m_locale,
            voiceLocale = voiceLocale
        };

    /// <summary>
    /// Restores a snapshot and re-emits a <see cref="NarrativeRequestKind.Restore"/> request followed by the pending request.
    /// </summary>
    /// <param name="snapshot">The snapshot to restore.</param>
    /// <returns>The restored blocking request, or null when the snapshot was idle or finished.</returns>
    public NarrativeRequest? Restore(NarrativeSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (!string.Equals(snapshot.programHash, program.hash, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The snapshot belongs to another revision of the story.");
        }
        m_history.Clear();
        m_history.AddRange(snapshot.history ?? []);
        m_backlog.Clear();
        m_backlog.AddRange(snapshot.backlog ?? []);
        m_seen.UnionWith(snapshot.seen ?? []);
        m_locale = snapshot.locale ?? string.Empty;
        voiceLocale = snapshot.voiceLocale ?? string.Empty;
        Apply(snapshot.current);
        if (snapshot.state is NarrativeExecutionState.Idle or NarrativeExecutionState.Finished)
        {
            pending = null;
            state = snapshot.state;
            Send(new NarrativeRequest { kind = NarrativeRequestKind.Restore });
            return null;
        }
        return Resume();
    }

    /// <summary>
    /// Captures the persistent variables shared by all saves.
    /// </summary>
    /// <returns>The persistent values.</returns>
    public NarrativeVariableValue[] CapturePersistent() => variables.Capture(NarrativeVariableScope.Persistent);

    /// <summary>
    /// Restores the persistent variables shared by all saves.
    /// </summary>
    /// <param name="values">The persistent values.</param>
    public void RestorePersistent(IEnumerable<NarrativeVariableValue>? values) => variables.Restore(NarrativeVariableScope.Persistent, values);

    /// <summary>
    /// Captures the seen line identities, which hosts usually store with persistent data.
    /// </summary>
    /// <returns>The seen line identities in stable order.</returns>
    public string[] CaptureSeen() => m_seen.OrderBy(static value => value, StringComparer.Ordinal).ToArray();

    /// <summary>
    /// Adds seen line identities.
    /// </summary>
    /// <param name="lineIDs">The line identities.</param>
    public void RestoreSeen(IEnumerable<string>? lineIDs) => m_seen.UnionWith(lineIDs ?? []);

    /// <inheritdoc/>
    public bool IsSeen(string lineID) => m_seen.Contains(lineID);

    /// <inheritdoc/>
    public NarrativeValue GetVariable(string name) => variables.Get(name);

    /// <inheritdoc/>
    public int NextRandom(
        int minimum,
        int maximum
    ) {
        if (maximum < minimum)
        {
            (minimum, maximum) = (maximum, minimum);
        }
        ulong value = unchecked((ulong)m_random);
        value ^= value << 13;
        value ^= value >> 7;
        value ^= value << 17;
        m_random = unchecked((long)value);
        return minimum + (int)(value % (ulong)((long)maximum - minimum + 1));
    }

    private NarrativeRequest? Resume()
    {
        pending = null;
        state = NarrativeExecutionState.Running;
        Send(new NarrativeRequest { kind = NarrativeRequestKind.Restore });
        return Run(false, true);
    }

    private void Leave()
    {
        Remember();
        m_instruction++;
        pending = null;
        state = NarrativeExecutionState.Running;
    }

    private void Remember()
    {
        m_history.Add(m_current);
        if (m_history.Count > MAXIMUM_HISTORY)
        {
            m_history.RemoveAt(0);
        }
    }

    private NarrativeCheckpoint CaptureCheckpoint()
        => new()
        {
            instruction = m_instruction,
            callStack = m_callStack.ToArray(),
            variables = variables.Capture(NarrativeVariableScope.Save),
            stage = m_stage.ToArray(),
            backlogCount = m_backlog.Count,
            random = m_random
        };

    private void Apply(NarrativeCheckpoint checkpoint)
    {
        m_instruction = Math.Clamp(checkpoint.instruction, 0, Math.Max(0, program.instructions.Count - 1));
        m_callStack.Clear();
        m_callStack.AddRange(checkpoint.callStack ?? []);
        variables.Restore(NarrativeVariableScope.Save, checkpoint.variables);
        m_stage.Clear();
        m_stage.AddRange(checkpoint.stage ?? []);
        if (checkpoint.backlogCount < m_backlog.Count)
        {
            m_backlog.RemoveRange(checkpoint.backlogCount, m_backlog.Count - checkpoint.backlogCount);
        }
        m_random = checkpoint.random;
    }

    private NarrativeRequest? Run(
        bool single,
        bool resumed = false
    ) {
        for (int steps = 0; steps < MAXIMUM_STEPS; steps++)
        {
            if (m_instruction >= program.instructions.Count)
            {
                return Finish();
            }
            NarrativeInstruction instruction = program.instructions[m_instruction];
            stepping?.Invoke(instruction);
            NarrativeRequest? blocking = Execute(instruction, resumed && steps == 0);
            if (blocking is not null)
            {
                return blocking;
            }
            if (state == NarrativeExecutionState.Finished || single)
            {
                return null;
            }
        }
        throw new InvalidOperationException($"The story ran {MAXIMUM_STEPS} instructions without reaching dialogue or a menu; check for an endless jump loop.");
    }

    private NarrativeRequest? Execute(
        NarrativeInstruction instruction,
        bool resumed
    ) {
        switch (instruction.opcode)
        {
            case NarrativeOpcode.Say:
            {
                m_current = CaptureCheckpoint();
                bool seen = m_seen.Contains(instruction.lineID);
                NarrativeRequest request = CreateDialogue(instruction, seen);
                m_seen.Add(instruction.lineID);
                m_backlog.Add(
                    new NarrativeBacklogEntry
                    {
                        kind = NarrativeBacklogKind.Dialogue,
                        lineID = instruction.lineID,
                        speaker = instruction.speaker,
                        text = request.text,
                        voice = request.voice
                    }
                );
                return Block(request, NarrativeExecutionState.WaitingForAdvance);
            }
            case NarrativeOpcode.Menu:
                m_current = CaptureCheckpoint();
                if (instruction.lineID.Length > 0)
                {
                    m_seen.Add(instruction.lineID);
                }
                return Block(CreateMenu(instruction), NarrativeExecutionState.WaitingForChoice);
            case NarrativeOpcode.Wait:
                m_current = CaptureCheckpoint();
                return Block(CreateStage(instruction, NarrativeRequestKind.Wait), NarrativeExecutionState.WaitingForAdvance);
            case NarrativeOpcode.Extension:
            {
                bool blocks = m_registry.Find(instruction.target)?.blocking == true;
                if (blocks)
                {
                    m_current = CaptureCheckpoint();
                }
                NarrativeRequest request = CreateStage(instruction, NarrativeRequestKind.Extension, blocks);
                if (blocks)
                {
                    return Block(request, NarrativeExecutionState.WaitingForAdvance);
                }
                Send(request);
                break;
            }
            case NarrativeOpcode.Scene:
            {
                NarrativeRequest request = CreateStage(instruction, NarrativeRequestKind.Scene);
                m_stage.RemoveAll(static entry => entry.kind is NarrativeRequestKind.Scene or NarrativeRequestKind.Show);
                m_stage.Add(ToStage(request));
                Send(request);
                break;
            }
            case NarrativeOpcode.Show:
            {
                NarrativeRequest request = CreateStage(instruction, NarrativeRequestKind.Show);
                int index = m_stage.FindIndex(entry => entry.kind == NarrativeRequestKind.Show && entry.target == request.target);
                if (index >= 0)
                {
                    NarrativeStageEntry previous = m_stage[index];
                    var merged = (previous.parameters ?? []).ToDictionary(static value => value.name, static value => value.value);
                    foreach (KeyValuePair<string, NarrativeValue> pair in request.parameters)
                    {
                        merged[pair.Key] = pair.Value;
                    }
                    m_stage[index] = new NarrativeStageEntry
                    {
                        kind = NarrativeRequestKind.Show,
                        target = request.target,
                        variant = request.variant.Length > 0 ? request.variant : previous.variant,
                        parameters = merged.Where(static pair => pair.Key is not ("transition" or "duration"))
                            .Select(static pair => new NarrativeVariableValue { name = pair.Key, value = pair.Value })
                            .ToArray()
                    };
                }
                else
                {
                    m_stage.Add(ToStage(request));
                }
                Send(request);
                break;
            }
            case NarrativeOpcode.Hide:
            {
                NarrativeRequest request = CreateStage(instruction, NarrativeRequestKind.Hide);
                m_stage.RemoveAll(entry => entry.kind == NarrativeRequestKind.Show && entry.target == request.target);
                Send(request);
                break;
            }
            case NarrativeOpcode.Play:
            {
                NarrativeRequest request = CreateStage(instruction, NarrativeRequestKind.PlayAudio);
                m_stage.RemoveAll(entry => entry.kind == NarrativeRequestKind.PlayAudio && entry.target == request.target);
                if (request.GetFlag("loop") || request.target == "music")
                {
                    m_stage.Add(ToStage(request));
                }
                Send(request);
                break;
            }
            case NarrativeOpcode.Stop:
            {
                NarrativeRequest request = CreateStage(instruction, NarrativeRequestKind.StopAudio);
                m_stage.RemoveAll(entry => entry.kind == NarrativeRequestKind.PlayAudio && entry.target == request.target);
                Send(request);
                break;
            }
            case NarrativeOpcode.Assign:
            {
                NarrativeValue value = instruction.expression!.Evaluate(this);
                NarrativeValue current = variables.Get(instruction.target);
                bool textual = current.kind == NarrativeValueKind.Text || value.kind == NarrativeValueKind.Text;
                value = instruction.variant switch
                {
                    "+=" => textual ? NarrativeValue.From(current.ToString() + value.ToString()) : NarrativeValue.From(current.AsNumber() + value.AsNumber()),
                    "-=" => NarrativeValue.From(current.AsNumber() - value.AsNumber()),
                    "*=" => NarrativeValue.From(current.AsNumber() * value.AsNumber()),
                    "/=" => NarrativeValue.From(value.AsNumber() == 0 ? 0 : current.AsNumber() / value.AsNumber()),
                    _ => value
                };
                variables.Set(instruction.target, value);
                break;
            }
            case NarrativeOpcode.Branch:
                if (!instruction.expression!.Evaluate(this).isTruthy)
                {
                    m_instruction = instruction.jump;
                    return null;
                }
                break;
            case NarrativeOpcode.Goto:
            case NarrativeOpcode.Jump:
                m_instruction = instruction.jump;
                return null;
            case NarrativeOpcode.Call:
                m_callStack.Add(m_instruction + 1);
                m_instruction = instruction.jump;
                return null;
            case NarrativeOpcode.Return:
                if (m_callStack.Count == 0)
                {
                    return Finish();
                }
                m_instruction = m_callStack[^1];
                m_callStack.RemoveAt(m_callStack.Count - 1);
                return null;
        }
        m_instruction++;
        return null;
    }

    private NarrativeRequest Block(
        NarrativeRequest request,
        NarrativeExecutionState waiting
    ) {
        pending = request;
        state = waiting;
        Send(request);
        return request;
    }

    private NarrativeRequest? Finish()
    {
        if (state != NarrativeExecutionState.Finished)
        {
            state = NarrativeExecutionState.Finished;
            pending = null;
            Send(new NarrativeRequest { kind = NarrativeRequestKind.End });
        }
        return null;
    }

    private void Send(NarrativeRequest request)
    {
        presenter?.Present(this, request);
        requested?.Invoke(request);
    }

    private string Display(
        string lineID,
        string source
    ) => NarrativeText.Interpolate(localization.Translate(m_locale, lineID, source), name => variables.Get(name).ToString());

    private NarrativeRequest CreateDialogue(
        NarrativeInstruction instruction,
        bool seen
    ) {
        string text = Display(instruction.lineID, instruction.text);
        NarrativeCharacter? character = program.FindCharacter(instruction.speaker);
        string voice = localization.ResolveVoice(voiceLocale, instruction.lineID);
        Dictionary<string, NarrativeValue> parameters = Evaluate(instruction);
        if (voice.Length == 0 && parameters.TryGetValue("voice", out NarrativeValue inline))
        {
            voice = inline.ToString();
        }
        string name = character?.displayName ?? instruction.speaker;
        return new NarrativeRequest
        {
            kind = NarrativeRequestKind.Dialogue,
            instruction = instruction.index,
            lineID = instruction.lineID,
            speaker = instruction.speaker,
            speakerName = name.Length == 0 ? name : localization.Translate(m_locale, "character." + instruction.speaker, name),
            speakerColor = character?.color ?? string.Empty,
            text = text,
            runs = NarrativeText.Parse(text),
            voice = voice,
            isSeen = seen,
            parameters = parameters
        };
    }

    private NarrativeRequest CreateMenu(NarrativeInstruction instruction)
    {
        var choices = new List<NarrativeRequestChoice>();
        for (int i = 0; i < instruction.choices.Count; i++)
        {
            NarrativeChoice choice = instruction.choices[i];
            choices.Add(
                new NarrativeRequestChoice
                {
                    index = i,
                    lineID = choice.lineID,
                    text = Display(choice.lineID, choice.text),
                    isDefault = choice.isDefault,
                    isEnabled = choice.condition is null || choice.condition.Evaluate(this).isTruthy,
                    isSeen = m_seen.Contains(choice.lineID)
                }
            );
        }
        string text = instruction.lineID.Length == 0 ? string.Empty : Display(instruction.lineID, instruction.text);
        return new NarrativeRequest
        {
            kind = NarrativeRequestKind.Menu,
            instruction = instruction.index,
            lineID = instruction.lineID,
            text = text,
            runs = NarrativeText.Parse(text),
            choices = choices,
            parameters = Evaluate(instruction)
        };
    }

    private NarrativeRequest CreateStage(
        NarrativeInstruction instruction,
        NarrativeRequestKind kind,
        bool blocks = false
    ) {
        Dictionary<string, NarrativeValue> parameters = Evaluate(instruction);
        if (kind == NarrativeRequestKind.Extension && m_registry.Find(instruction.target) is { } definition)
        {
            foreach (NarrativeCommandParameter parameter in definition.parameters)
            {
                parameters[parameter.name] = parameters.TryGetValue(parameter.name, out NarrativeValue value)
                    ? value.ConvertTo(parameter.kind)
                    : parameter.defaultValue;
            }
        }
        return new NarrativeRequest
        {
            kind = kind,
            instruction = instruction.index,
            target = instruction.target,
            variant = instruction.variant,
            parameters = parameters,
            blocksExtension = blocks
        };
    }

    private Dictionary<string, NarrativeValue> Evaluate(NarrativeInstruction instruction)
    {
        var parameters = new Dictionary<string, NarrativeValue>(StringComparer.Ordinal);
        for (int i = 0; i < instruction.arguments.Count; i++)
        {
            NarrativeExpression? expression = i < instruction.argumentExpressions.Length ? instruction.argumentExpressions[i] : null;
            parameters[instruction.arguments[i].name] = expression is null ? instruction.arguments[i].value : expression.Evaluate(this);
        }
        return parameters;
    }

    private static NarrativeStageEntry ToStage(NarrativeRequest request)
        => new()
        {
            kind = request.kind,
            target = request.target,
            variant = request.variant,
            parameters = request.parameters
                .Where(static pair => pair.Key is not ("transition" or "duration" or "fadein"))
                .Select(static pair => new NarrativeVariableValue { name = pair.Key, value = pair.Value })
                .ToArray()
        };
}
