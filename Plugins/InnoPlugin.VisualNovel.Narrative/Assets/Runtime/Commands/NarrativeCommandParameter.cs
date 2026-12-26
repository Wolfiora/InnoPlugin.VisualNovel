namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Declares one typed parameter of an extension command.
/// </summary>
public sealed class NarrativeCommandParameter
{
    /// <summary>
    /// Creates a parameter declaration.
    /// </summary>
    /// <param name="name">The parameter name used in scripts.</param>
    /// <param name="kind">The value type.</param>
    /// <param name="required">Whether scripts must supply the parameter.</param>
    /// <param name="defaultValue">The value used when an optional parameter is omitted.</param>
    /// <param name="description">The author-facing description.</param>
    public NarrativeCommandParameter(
        string name,
        NarrativeValueKind kind,
        bool required = false,
        NarrativeValue defaultValue = default,
        string description = ""
    ) {
        this.name = name;
        this.kind = kind;
        this.required = required;
        this.defaultValue = defaultValue.kind == NarrativeValueKind.None ? NarrativeValue.Default(kind) : defaultValue.ConvertTo(kind);
        this.description = description;
    }

    /// <summary>
    /// Gets the parameter name used in scripts.
    /// </summary>
    public string name { get; }

    /// <summary>
    /// Gets the value type.
    /// </summary>
    public NarrativeValueKind kind { get; }

    /// <summary>
    /// Gets whether scripts must supply the parameter.
    /// </summary>
    public bool required { get; }

    /// <summary>
    /// Gets the value used when an optional parameter is omitted.
    /// </summary>
    public NarrativeValue defaultValue { get; }

    /// <summary>
    /// Gets the author-facing description.
    /// </summary>
    public string description { get; }
}
