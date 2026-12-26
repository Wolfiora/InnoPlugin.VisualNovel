using System.Linq;
using InnoEngine.Assets;
using InnoEngine.Reflection;
using InnoEngine.Serialization;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Stores one story: chapter scripts, translation tables and voice bindings. The script text is the single source of truth.
/// </summary>
[StableTypeID("0d0c7c36-1c0f-4d57-8d25-3b8d9f5a6e01")]
public sealed class NarrativeStoryAsset : AssetObject
{
    /// <summary>
    /// The identity of the asset type, used by Editor panels and importers.
    /// </summary>
    public const string TYPE_ID = "0d0c7c36-1c0f-4d57-8d25-3b8d9f5a6e01";

    /// <summary>
    /// Gets or sets the author-facing story title.
    /// </summary>
    [SerializableProperty]
    public string title { get; set; } = "New Story";

    /// <summary>
    /// Gets or sets the locale code of the source text, such as <c>en</c>.
    /// </summary>
    [SerializableProperty]
    public string sourceLocale { get; set; } = "en";

    /// <summary>
    /// Gets or sets the chapters in story order.
    /// </summary>
    [SerializableProperty]
    public NarrativeChapterSource[] chapters { get; set; } = [];

    /// <summary>
    /// Gets or sets the translation tables.
    /// </summary>
    [SerializableProperty]
    public NarrativeLocaleTable[] locales { get; set; } = [];

    /// <summary>
    /// Gets or sets the voice bindings.
    /// </summary>
    [SerializableProperty]
    public NarrativeVoiceBinding[] voices { get; set; } = [];

    /// <summary>
    /// Compiles the chapters.
    /// </summary>
    /// <param name="registry">The extension commands; the shared registry when null.</param>
    /// <returns>The compiled program, including diagnostics.</returns>
    public NarrativeProgram Compile(NarrativeCommandRegistry? registry = null) => NarrativeCompiler.Compile(chapters ?? [], registry);

    /// <summary>
    /// Builds the translation and voice tables of the story.
    /// </summary>
    /// <returns>A localization set filled from the asset.</returns>
    public NarrativeLocalization CreateLocalization()
    {
        var localization = new NarrativeLocalization();
        foreach (NarrativeLocaleTable table in locales ?? [])
        {
            localization.SetTable(table);
        }
        foreach (NarrativeVoiceBinding binding in voices ?? [])
        {
            localization.SetVoice(binding);
        }
        return localization;
    }

    /// <summary>
    /// Compiles the story and creates an executor ready to <see cref="NarrativeExecutor.Start"/>.
    /// </summary>
    /// <param name="registry">The extension commands; the shared registry when null.</param>
    /// <returns>The executor.</returns>
    /// <exception cref="System.InvalidOperationException">The story has compile errors.</exception>
    public NarrativeExecutor CreateExecutor(NarrativeCommandRegistry? registry = null)
    {
        NarrativeProgram program = Compile(registry);
        if (program.hasErrors)
        {
            throw new System.InvalidOperationException(
                "The story has compile errors: " + string.Join("; ", program.diagnostics.Where(static value => value.isError).Take(3))
            );
        }
        return new NarrativeExecutor(program, CreateLocalization(), registry);
    }
}
