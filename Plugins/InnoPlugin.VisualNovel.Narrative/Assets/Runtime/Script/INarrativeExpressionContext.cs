namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Supplies variables and deterministic services to expression evaluation.
/// </summary>
public interface INarrativeExpressionContext
{
    /// <summary>
    /// Reads a variable.
    /// </summary>
    /// <param name="name">The variable name.</param>
    /// <returns>The current value.</returns>
    NarrativeValue GetVariable(string name);

    /// <summary>
    /// Tests whether a line was already shown to the player.
    /// </summary>
    /// <param name="lineID">The stable line identity.</param>
    /// <returns>True when the line was seen.</returns>
    bool IsSeen(string lineID);

    /// <summary>
    /// Draws the next deterministic random integer.
    /// </summary>
    /// <param name="minimum">The inclusive lower bound.</param>
    /// <param name="maximum">The inclusive upper bound.</param>
    /// <returns>The drawn integer.</returns>
    int NextRandom(
        int minimum,
        int maximum
    );
}
