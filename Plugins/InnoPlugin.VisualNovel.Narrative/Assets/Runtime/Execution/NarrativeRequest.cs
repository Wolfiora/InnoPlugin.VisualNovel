using System;
using System.Collections.Generic;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Describes one neutral presentation request emitted by the executor; it names intent, never sprites or UI.
/// </summary>
public sealed class NarrativeRequest
{
    /// <summary>
    /// Gets what the host is asked to do.
    /// </summary>
    public NarrativeRequestKind kind { get; init; }

    /// <summary>
    /// Gets the index of the instruction that produced the request, or minus one.
    /// </summary>
    public int instruction { get; init; } = -1;

    /// <summary>
    /// Gets the stable line identity of dialogue and menu prompts.
    /// </summary>
    public string lineID { get; init; } = string.Empty;

    /// <summary>
    /// Gets the speaker identity used by the script, or empty text for narration.
    /// </summary>
    public string speaker { get; init; } = string.Empty;

    /// <summary>
    /// Gets the displayed speaker name, taken from the character declaration when one exists.
    /// </summary>
    public string speakerName { get; init; } = string.Empty;

    /// <summary>
    /// Gets the speaker name color as <c>#rrggbb</c>, or empty text.
    /// </summary>
    public string speakerColor { get; init; } = string.Empty;

    /// <summary>
    /// Gets the localized, interpolated text with inline tags.
    /// </summary>
    public string text { get; init; } = string.Empty;

    /// <summary>
    /// Gets the displayed text split into tagged runs.
    /// </summary>
    public IReadOnlyList<NarrativeTextRun> runs { get; init; } = Array.Empty<NarrativeTextRun>();

    /// <summary>
    /// Gets the voice clip bound to the line, or empty text.
    /// </summary>
    public string voice { get; init; } = string.Empty;

    /// <summary>
    /// Gets whether the player saw the line before this request.
    /// </summary>
    public bool isSeen { get; init; }

    /// <summary>
    /// Gets the main operand: a stage target, audio channel or extension command identity.
    /// </summary>
    public string target { get; init; } = string.Empty;

    /// <summary>
    /// Gets the secondary operand: an expression name or audio clip.
    /// </summary>
    public string variant { get; init; } = string.Empty;

    /// <summary>
    /// Gets the evaluated named parameters, such as <c>transition</c>, <c>duration</c>, <c>volume</c> or <c>loop</c>.
    /// </summary>
    public IReadOnlyDictionary<string, NarrativeValue> parameters { get; init; } = new Dictionary<string, NarrativeValue>();

    /// <summary>
    /// Gets the menu choices.
    /// </summary>
    public IReadOnlyList<NarrativeRequestChoice> choices { get; init; } = Array.Empty<NarrativeRequestChoice>();

    /// <summary>
    /// Gets whether the executor waits for <see cref="NarrativeExecutor.Advance"/> or <see cref="NarrativeExecutor.Choose"/>.
    /// </summary>
    public bool isBlocking => kind is NarrativeRequestKind.Dialogue or NarrativeRequestKind.Menu or NarrativeRequestKind.Wait || blocksExtension;

    internal bool blocksExtension { get; init; }

    /// <summary>
    /// Reads a numeric parameter.
    /// </summary>
    /// <param name="name">The parameter name.</param>
    /// <param name="fallback">The value used when the parameter is missing.</param>
    /// <returns>The number.</returns>
    public double GetNumber(
        string name,
        double fallback = 0
    ) => parameters.TryGetValue(name, out NarrativeValue value) ? value.AsNumber() : fallback;

    /// <summary>
    /// Reads a text parameter.
    /// </summary>
    /// <param name="name">The parameter name.</param>
    /// <param name="fallback">The value used when the parameter is missing.</param>
    /// <returns>The text.</returns>
    public string GetText(
        string name,
        string fallback = ""
    ) => parameters.TryGetValue(name, out NarrativeValue value) ? value.ToString() : fallback;

    /// <summary>
    /// Reads a flag parameter.
    /// </summary>
    /// <param name="name">The parameter name.</param>
    /// <returns>True when the parameter exists and is truthy.</returns>
    public bool GetFlag(string name) => parameters.TryGetValue(name, out NarrativeValue value) && value.isTruthy;
}
