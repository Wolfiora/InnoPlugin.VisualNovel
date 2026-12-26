namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Receives the presentation requests of an executor; implemented by the host that owns sprites, audio and UI.
/// </summary>
public interface INarrativePresenter
{
    /// <summary>
    /// Handles one request.
    /// </summary>
    /// <param name="executor">The executor that emitted the request.</param>
    /// <param name="request">The request.</param>
    void Present(
        NarrativeExecutor executor,
        NarrativeRequest request
    );
}
