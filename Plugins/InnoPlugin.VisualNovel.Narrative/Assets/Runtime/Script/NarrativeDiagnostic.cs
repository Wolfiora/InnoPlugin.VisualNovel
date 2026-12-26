namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Reports one compiler or validation finding at a source location.
/// </summary>
public struct NarrativeDiagnostic
{
    /// <summary>
    /// Gets or sets the stable machine-readable code, such as <c>VN1004</c>.
    /// </summary>
    public string code { get; set; }

    /// <summary>
    /// Gets or sets the severity.
    /// </summary>
    public NarrativeDiagnosticSeverity severity { get; set; }

    /// <summary>
    /// Gets or sets the human-readable message.
    /// </summary>
    public string message { get; set; }

    /// <summary>
    /// Gets or sets the index of the chapter that owns the location.
    /// </summary>
    public int chapter { get; set; }

    /// <summary>
    /// Gets or sets the one-based line.
    /// </summary>
    public int line { get; set; }

    /// <summary>
    /// Gets or sets the one-based column.
    /// </summary>
    public int column { get; set; }

    /// <summary>
    /// Gets or sets the number of characters covered on the line.
    /// </summary>
    public int length { get; set; }

    /// <summary>
    /// Gets whether the diagnostic is an error.
    /// </summary>
    public readonly bool isError => severity == NarrativeDiagnosticSeverity.Error;

    /// <inheritdoc/>
    public override readonly string ToString()
        => $"{(isError ? "error" : "warning")} {code} ({chapter}:{line}:{column}): {message}";
}
