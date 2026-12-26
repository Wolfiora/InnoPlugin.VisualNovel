using InnoPlugin.VisualNovel.Narrative;

namespace InnoPlugin.VisualNovel;

/// <summary>
/// Declares the script commands that the director adds to the narrative language.
/// </summary>
/// <remarks>
/// Scripts call them as <c>@shake strength=0.3 duration=0.4</c>. They are registered in the shared registry so
/// the story editor validates and completes them like built-in statements.
/// </remarks>
public static class NovelCommands
{
    /// <summary>
    /// Shakes the stage camera. Parameters: <c>strength</c> in world units, <c>duration</c> in seconds.
    /// </summary>
    public const string SHAKE = "shake";

    /// <summary>
    /// Zooms the stage camera. Parameters: <c>scale</c>, <c>duration</c> in seconds.
    /// </summary>
    public const string ZOOM = "zoom";

    /// <summary>
    /// Returns the stage camera to its authored view. Parameter: <c>duration</c> in seconds.
    /// </summary>
    public const string RESET_CAMERA = "camera_reset";

    /// <summary>
    /// Shows a short notification. Parameter: <c>text</c>.
    /// </summary>
    public const string NOTIFY = "notify";

    private static bool s_registered;

    /// <summary>
    /// Registers the commands once; later calls do nothing.
    /// </summary>
    public static void Register()
    {
        if (s_registered)
        {
            return;
        }

        s_registered = true;
        NarrativeCommandRegistry registry = NarrativeCommandRegistry.shared;
        registry.Register(
            new NarrativeCommandDefinition(
                SHAKE,
                "Shake Camera",
                "Shakes the stage camera.",
                false,
                new NarrativeCommandParameter("strength", NarrativeValueKind.Number, false),
                new NarrativeCommandParameter("duration", NarrativeValueKind.Number, false)
            )
        );
        registry.Register(
            new NarrativeCommandDefinition(
                ZOOM,
                "Zoom Camera",
                "Zooms the stage camera in or out.",
                false,
                new NarrativeCommandParameter("scale", NarrativeValueKind.Number, true),
                new NarrativeCommandParameter("duration", NarrativeValueKind.Number, false)
            )
        );
        registry.Register(
            new NarrativeCommandDefinition(
                RESET_CAMERA,
                "Reset Camera",
                "Returns the stage camera to its authored view.",
                false,
                new NarrativeCommandParameter("duration", NarrativeValueKind.Number, false)
            )
        );
        registry.Register(
            new NarrativeCommandDefinition(
                NOTIFY,
                "Notify",
                "Shows a short notification.",
                false,
                new NarrativeCommandParameter("text", NarrativeValueKind.Text, true)
            )
        );
    }
}
