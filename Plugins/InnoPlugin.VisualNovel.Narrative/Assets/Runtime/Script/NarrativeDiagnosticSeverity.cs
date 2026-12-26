namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Ranks a narrative diagnostic.
/// </summary>
public enum NarrativeDiagnosticSeverity
{
    /// <summary>
    /// The story still runs, but the author should review the location.
    /// </summary>
    Warning,

    /// <summary>
    /// The story cannot be compiled or the statement cannot run.
    /// </summary>
    Error
}
