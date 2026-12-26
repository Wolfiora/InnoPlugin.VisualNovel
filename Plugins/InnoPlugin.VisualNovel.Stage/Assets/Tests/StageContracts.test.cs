using System;
using System.Linq;

using InnoEditor.PlayMode;

using InnoEngine.Mathematics;
using InnoEngine.Scene;

using InnoPlugin.VisualNovel.Stage;

namespace InnoPlugin.VisualNovel.Stage.Tests;

/// <summary>
/// Verifies the Stage contracts a director relies on: transitions complete, can be skipped, and state round-trips.
/// </summary>
public sealed class StageContracts
{
    // The empty fixture scene; open Tests/StageTests.iscene next to the scene being edited before running.
    private const string TEST_SCENE = "StageTests";
    private const int FRAME_LIMIT = 600;
    private const float FRAME_TIME = 1f / 60f;
    private const float TOLERANCE = 0.001f;

    /// <summary>
    /// A timed transition stays running until enough frames elapsed and then reports completion to its observers.
    /// </summary>
    [PlayTest(scene = TEST_SCENE)]
    public void TransitionCompletesOverTime(PlayTestContext context)
    {
        StageSystem stage = ResolveStage(context);
        bool notified = false;
        StageOperation operation = stage.ShowSprite("test-prop", null, new Vector2(1f, 2f), StageTransition.Fade(0.2f));
        operation.finished += _ => notified = true;
        context.assert.True(operation.isRunning, "A timed transition must start in the running state.");
        context.assert.True(stage.isBusy, "The stage must report busy while a transition runs.");

        // Operations started from a test did not advance through PlayTestContext.Step in this fixture, so the
        // visual is advanced directly with a fixed frame time to keep the check deterministic.
        StageSprite sprite = FindSprite(context, "test-prop");
        sprite.Advance(FRAME_TIME);
        context.assert.True(operation.isRunning && operation.progress > 0f && operation.progress < 1f, "The transition must be partway after one frame.");
        for (int frame = 0; frame < FRAME_LIMIT && operation.isRunning; frame++)
        {
            sprite.Advance(FRAME_TIME);
        }

        context.assert.True(operation.isCompleted, "The transition must complete after its duration elapsed.");
        context.assert.True(notified, "Completion must notify the finished observers.");
        context.assert.True(!stage.isBusy, "The stage must be idle after the transition completed.");
        context.assert.True(sprite.visible, "The shown sprite must be visible.");
    }

    /// <summary>
    /// Skipping jumps a running transition to its final state immediately.
    /// </summary>
    [PlayTest(scene = TEST_SCENE)]
    public void SkipFinishesImmediately(PlayTestContext context)
    {
        StageSystem stage = ResolveStage(context);
        stage.ShowSprite("skip-prop", null, Vector2.ZERO, StageTransition.none);
        StageSprite sprite = FindSprite(context, "skip-prop");
        StageOperation move = sprite.MoveTo(new Vector3(4f, -1f, 0f), 30f);
        StageOperation hide = stage.ShowSprite("skip-other", null, null, StageTransition.Fade(30f));
        sprite.Advance(FRAME_TIME);
        context.assert.True(move.isRunning && hide.isRunning, "Long transitions must still be running after one frame.");

        stage.SkipAll();

        context.assert.True(move.isCompleted && hide.isCompleted, "SkipAll must complete every running transition.");
        context.assert.True(!stage.isBusy, "The stage must be idle after SkipAll.");
        Vector3 position = sprite.transform.localPosition;
        context.assert.True(
            MathF.Abs(position.x - 4f) < TOLERANCE && MathF.Abs(position.y + 1f) < TOLERANCE,
            "A skipped move must land on its target position."
        );

        StageOperation single = sprite.MoveTo(new Vector3(-2f, 0f, 0f), 30f);
        single.Skip();
        context.assert.True(single.isCompleted, "Skipping one operation must complete it.");
        context.assert.True(MathF.Abs(sprite.transform.localPosition.x + 2f) < TOLERANCE, "A skipped operation must apply its final value.");
    }

    /// <summary>
    /// A captured snapshot restores positions, visibility and appearance after the stage changed.
    /// </summary>
    [PlayTest(scene = TEST_SCENE)]
    public void SnapshotRestoresState(PlayTestContext context)
    {
        StageSystem stage = ResolveStage(context);
        stage.ShowSprite("saved-prop", null, new Vector2(3f, 1.5f), StageTransition.none);
        StageSprite sprite = FindSprite(context, "saved-prop");
        sprite.opacity = 0.5f;
        sprite.flipX = true;
        sprite.sortingOrder = 7;
        StageSnapshot snapshot = stage.Capture();

        sprite.transform.localPosition = new Vector3(-9f, -9f, 0f);
        sprite.opacity = 1f;
        sprite.flipX = false;
        sprite.sortingOrder = 0;
        stage.ShowSprite("saved-prop", null, null, StageTransition.none);
        sprite.Hide(StageTransition.Fade(30f));
        sprite.Advance(FRAME_TIME);

        stage.Restore(snapshot);

        sprite = FindSprite(context, "saved-prop");
        Vector3 position = sprite.transform.localPosition;
        context.assert.True(!stage.isBusy, "Restore must finish running transitions.");
        context.assert.True(sprite.visible, "Restore must bring back visibility.");
        context.assert.True(
            MathF.Abs(position.x - 3f) < TOLERANCE && MathF.Abs(position.y - 1.5f) < TOLERANCE,
            "Restore must bring back the position."
        );
        context.assert.True(MathF.Abs(sprite.opacity - 0.5f) < TOLERANCE, "Restore must bring back the opacity.");
        context.assert.True(sprite.flipX, "Restore must bring back the flip state.");
        context.assert.True(sprite.sortingOrder == 7, "Restore must bring back the sorting order.");
    }

    [PlayTest(scene = TEST_SCENE)]
    public void EveryTransitionKindCompletes(PlayTestContext context)
    {
        StageSystem stage = ResolveStage(context);
        StageTransition[] transitions =
        [
            StageTransition.Fade(0.1f),
            StageTransition.CrossFade(0.1f),
            StageTransition.Dissolve(null, 0.1f),
            StageTransition.Slide(StageDirection.Left, 0.1f),
            StageTransition.Wipe(StageDirection.Right, 0.1f)
        ];
        for (int index = 0; index < transitions.Length; index++)
        {
            string actorID = $"kind-prop-{index}";
            StageOperation show = stage.ShowSprite(
                actorID,
                null,
                Vector2.ZERO,
                transitions[index]
            );
            StageSprite sprite = FindSprite(context, actorID);
            for (int frame = 0; frame < FRAME_LIMIT && show.isRunning; frame++)
            {
                sprite.Advance(FRAME_TIME);
            }
            context.assert.True(
                show.isCompleted && sprite.visible,
                $"A {transitions[index].kind} show must complete and leave the sprite visible."
            );

            StageOperation hide = sprite.Hide(transitions[index]);
            hide.Skip();
            context.assert.True(
                hide.isCompleted && !sprite.visible,
                $"A skipped {transitions[index].kind} hide must leave the sprite hidden."
            );
        }
        context.assert.True(!stage.isBusy, "The stage must be idle after every transition finished.");
    }

/// <summary>
    /// A video advances through its frames at the frame rate, completes after the last one and can be skipped.
    /// </summary>
    [PlayTest(scene = TEST_SCENE)]
    public void VideoPlaysAndSkips(PlayTestContext context)
    {
        StageSystem stage = ResolveStage(context);
        stage.ShowSprite("video-host", null, null, StageTransition.none);
        StageVideo video = FindSprite(context, "video-host").gameObject.AddComponent<StageVideo>();
        video.columns = 4;
        video.rows = 2;
        video.frameCount = 6;
        video.frameRate = 10f;

        StageOperation playback = video.Play();
        context.assert.True(playback.isRunning && video.isPlaying && video.frameIndex == 0, "Playback must start on the first frame.");
        for (int frame = 0; frame < 15; frame++)
        {
            video.Advance(FRAME_TIME);
        }
        context.assert.True(video.frameIndex == 2, $"A quarter second at 10 frames per second must show frame 2, not {video.frameIndex}.");
        for (int frame = 0; frame < FRAME_LIMIT && playback.isRunning; frame++)
        {
            video.Advance(FRAME_TIME);
        }
        context.assert.True(playback.isCompleted && video.frameIndex == 5, "Playback must complete on the last frame.");

        StageOperation skipped = video.Play();
        video.Advance(FRAME_TIME);
        video.Skip();
        context.assert.True(skipped.isCompleted && !video.isPlaying, "Skip must complete the playback operation.");
        context.assert.True(video.frameIndex == 5, "A skipped video must rest on its last frame.");
    }

        private static StageSystem ResolveStage(PlayTestContext context)
    {
        StageSystem? stage = context.scene.GetSystems().OfType<StageSystem>().FirstOrDefault();
        return stage ?? context.scene.AddSystem<StageSystem>();
    }

    private static StageSprite FindSprite(
        PlayTestContext context,
        string actorID
    ) {
        foreach (StageSprite sprite in context.scene.GetComponents<StageSprite>())
        {
            if (sprite.gameObject.name == actorID)
            {
                return sprite;
            }
        }
        context.assert.Fail($"The stage has no sprite named '{actorID}'.");
        throw new InvalidOperationException();
    }
}
