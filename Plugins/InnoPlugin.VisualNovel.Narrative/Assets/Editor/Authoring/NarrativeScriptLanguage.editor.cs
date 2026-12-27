using System.Linq;
using InnoEditor.Authoring;
using InnoPlugin.VisualNovel.Narrative;

namespace InnoPlugin.VisualNovel.Narrative.Editor;

/// <summary>
/// Supplies highlighting, diagnostics, completion and the label outline of narrative scripts to the Editor code editor.
/// </summary>
public sealed class NarrativeScriptLanguage : IAuthoringLanguage
{
    /// <inheritdoc/>
    public AuthoringLanguage language { get; } = new(NarrativeIds.SCRIPT_LANGUAGE, "Narrative Script");

    /// <inheritdoc/>
    public AuthoringAnalysis Analyze(AuthoringText document)
    {
        string source = document.text ?? string.Empty;
        NarrativeProgram program = NarrativeCompiler.Compile(source);
        return new AuthoringAnalysis(
            program.fragments
                .Where(static fragment => !fragment.isImplicit)
                .Select(static fragment => new AuthoringSymbol(fragment.name, $"label, line {fragment.line}"))
                .ToArray(),
            NarrativeScriptAnalysis.Highlight(source)
                .Select(static span => new AuthoringTextSpan(span.offset, span.length, [span.style]))
                .ToArray(),
            NarrativeValidator.Validate(program)
                .Select(diagnostic => new AuthoringTextDiagnostic(
                    NarrativeScriptAnalysis.GetOffset(source, diagnostic.line, diagnostic.column),
                    diagnostic.length,
                    $"{diagnostic.code}: {diagnostic.message}",
                    diagnostic.isError
                ))
                .ToArray(),
            document.offset is int offset
                ? NarrativeScriptAnalysis.Complete(program, source, offset)
                    .Select(static item => new AuthoringCompletion(item.offset, item.length, item.label, item.description, item.replacement))
                    .ToArray()
                : [],
            null
        );
    }
}
