using System.Linq;

using InnoEngine.Core;
using InnoEngine.Reflection;
using InnoEngine.Rendering;
using InnoEngine.Scene;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.Stage.Samples;

/// <summary>
/// Plays a short scripted performance on the sample stage to demonstrate every transition kind and the camera.
/// </summary>
[StableTypeID("e3a7c5d1-9b24-4f68-a0c7-5d1e8b3f6a12")]
public sealed class StageSampleShowcase : GameBehavior
{
    private const float STEP_TIME = 1.4f;
    private const float TRANSITION_TIME = 1f;
    private const float FOCUS_ZOOM = 1.5f;

    private float m_elapsed;
    private int m_step;

    /// <summary>
    /// Gets or sets the background the showcase dissolves to.
    /// </summary>
    [SerializableProperty]
    public TextureAsset? nextBackground { get; set; }

    /// <summary>
    /// Gets or sets the grayscale mask that shapes the background dissolve.
    /// </summary>
    [SerializableProperty]
    public TextureAsset? dissolveMask { get; set; }

    /// <inheritdoc/>
    protected override void Update()
    {
        m_elapsed += Time.deltaTime;
        while (m_elapsed >= (m_step + 1) * STEP_TIME)
        {
            Play(m_step++);
        }
    }

    private void Play(int step)
    {
        StageSystem stage = gameObject.scene
            .GetSystems()
            .OfType<StageSystem>()
            .FirstOrDefault() ?? gameObject.scene.AddSystem<StageSystem>();
        StageCharacter[] characters = [.. gameObject.scene.GetComponents<StageCharacter>()];
        StageCharacter? first = characters.FirstOrDefault();
        StageCharacter? last = characters.LastOrDefault();
        switch (step)
        {
            case 0:
                stage.SetBackground(nextBackground, StageTransition.Dissolve(dissolveMask, TRANSITION_TIME));
                break;
            case 1:
                first?.SetExpression("Smile", StageTransition.CrossFade(TRANSITION_TIME));
                break;
            case 2:
                last?.Hide(StageTransition.Wipe(StageDirection.Right, TRANSITION_TIME));
                break;
            case 3:
                last?.Show(StageTransition.Slide(StageDirection.Left, TRANSITION_TIME));
                break;
            case 4:
                if (first is not null)
                {
                    stage.camera?.Focus(
                        first,
                        FOCUS_ZOOM,
                        TRANSITION_TIME
                    );
                }
                break;
            case 5:
                stage.camera?.ResetView(TRANSITION_TIME);
                stage.camera?.Shake(0.15f, TRANSITION_TIME);
                break;
        }
    }
}
