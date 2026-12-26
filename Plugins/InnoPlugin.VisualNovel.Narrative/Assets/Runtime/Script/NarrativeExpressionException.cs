using System;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Reports an expression that cannot be parsed, with the zero-based offset of the problem.
/// </summary>
public sealed class NarrativeExpressionException : Exception
{
    /// <summary>
    /// Creates the exception.
    /// </summary>
    /// <param name="message">The problem description.</param>
    /// <param name="offset">The zero-based offset inside the expression text.</param>
    public NarrativeExpressionException(
        string message,
        int offset
    ) : base(message)
    {
        this.offset = offset;
    }

    /// <summary>
    /// Gets the zero-based offset inside the expression text.
    /// </summary>
    public int offset { get; }
}
