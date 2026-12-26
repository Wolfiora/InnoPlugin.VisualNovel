using System;
using System.Linq;
using System.Text;
using InnoEngine.Audio;
using InnoEngine.Rendering;
using InnoEngine.Scene;
using InnoPlugin.VisualNovel.Narrative;
using InnoPlugin.VisualNovel.Stage;

namespace InnoPlugin.VisualNovel;

public sealed partial class NovelDirector : INarrativePresenter
{
    private const float DEFAULT_TRANSITION = 0.35f;
    private const float SKIP_INTERVAL = 0.06f;

    /// <summary>
    /// Finds the background bound to a script-facing name.
    /// </summary>
    /// <param name="name">
    /// The name written in the script.
    /// </param>
    /// <returns>
    /// The bound texture, or <see langword="null"/> when no <see cref="NovelBackground"/> carries the name.
    /// </returns>
    public TextureAsset? FindBackground(string name)
    {
        foreach (NovelBackground binding in gameObject.scene.GetComponents<NovelBackground>())
        {
            if (NovelNames.Matches(binding.resolvedName, name))
            {
                return binding.texture;
            }
        }
        return null;
    }

    /// <summary>
    /// Finds the character bound to a script-facing name.
    /// </summary>
    /// <param name="name">
    /// The name written in the script.
    /// </param>
    /// <returns>
    /// The bound character, or <see langword="null"/> when no <see cref="NovelActor"/> carries the name.
    /// </returns>
    public StageCharacterAsset? FindActor(string name)
    {
        foreach (NovelActor binding in gameObject.scene.GetComponents<NovelActor>())
        {
            if (NovelNames.Matches(binding.resolvedName, name))
            {
                return ResolveCharacter(binding);
            }
        }
        return null;
    }

    /// <summary>
    /// Finds the clip bound to a script-facing name.
    /// </summary>
    /// <param name="name">
    /// The name written in the script.
    /// </param>
    /// <returns>
    /// The bound clip, or <see langword="null"/> when no <see cref="NovelSound"/> carries the name.
    /// </returns>
    public AudioClipAsset? FindSound(string name)
    {
        foreach (NovelSound binding in gameObject.scene.GetComponents<NovelSound>())
        {
            if (NovelNames.Matches(binding.resolvedName, name))
            {
                return binding.clip;
            }
        }
        return null;
    }

    private StageCharacterAsset ResolveCharacter(NovelActor binding)
    {
        if (binding.character is StageCharacterAsset authored)
        {
            return authored;
        }

        if (m_characters.TryGetValue(binding, out StageCharacterAsset? built))
        {
            return built;
        }

        // The actor has no asset: assemble one from the portraits authored as child objects.
        built = new StageCharacterAsset
        {
            displayName = string.IsNullOrWhiteSpace(binding.displayName) ? binding.resolvedName : binding.displayName,
            pixelsPerUnit = binding.pixelsPerUnit
        };
        foreach (Transform child in binding.transform.children)
        {
            foreach (NovelPortrait portrait in child.gameObject.GetComponents<NovelPortrait>())
            {
                built.SetExpression(portrait.resolvedName, portrait.texture);
            }
        }

        if (binding.defaultExpression.Length > 0)
        {
            built.defaultExpression = binding.defaultExpression;
        }

        m_characters.Add(binding, built);
        return built;
    }

    /// <inheritdoc/>
    void INarrativePresenter.Present(
        NarrativeExecutor executor,
        NarrativeRequest request
    ) {
        if (!ReferenceEquals(executor, m_executor) || m_stage is not { } stage)
        {
            return;
        }

        switch (request.kind)
        {
            case NarrativeRequestKind.Restore:
                m_restoring = true;
                HideChoices();
                stage.SkipAll();
                stage.HideAllCharacters(StageTransition.none);
                m_audio.StopAll();
                _ = stage.camera?.ResetView(0f);
                foreach (NarrativeStageEntry entry in executor.stage)
                {
                    Replay(stage, entry);
                }
                // A restore that stops at a menu sends no dialogue request, so the box shows the last line read.
                for (int index = executor.backlog.Count - 1; index >= 0; index--)
                {
                    NarrativeBacklogEntry line = executor.backlog[index];
                    if (line.kind == NarrativeBacklogKind.Dialogue)
                    {
                        PresentDialogue(line.speaker ?? string.Empty, line.text ?? string.Empty);
                        break;
                    }
                }
                break;
            case NarrativeRequestKind.Scene:
                stage.HideAllCharacters(ResolveTransition(request, StageTransition.none));
                _ = stage.SetBackground(
                    FindBackground(request.target),
                    ResolveTransition(request, StageTransition.CrossFade(DEFAULT_TRANSITION))
                );
                break;
            case NarrativeRequestKind.Show:
                Show(stage, request);
                break;
            case NarrativeRequestKind.Hide:
                Hide(stage, request);
                break;
            case NarrativeRequestKind.PlayAudio:
                PlayAudio(request);
                break;
            case NarrativeRequestKind.StopAudio:
                m_audio.Stop(ResolveChannel(request.target), m_restoring ? 0f : (float)request.GetNumber("fadeout"));
                break;
            case NarrativeRequestKind.Extension:
                RunCommand(stage, request);
                break;
            case NarrativeRequestKind.Wait:
                m_restoring = false;
                m_waitTimer = (float)request.GetNumber("duration", 0.5);
                break;
            case NarrativeRequestKind.Dialogue:
                m_restoring = false;
                PresentLine(stage, request);
                break;
            case NarrativeRequestKind.Menu:
                m_restoring = false;
                m_skip = false;
                SyncQuickMenu();
                PresentChoices(
                    request.choices.Where(static value => value.isEnabled).Select(static value => value.text).ToArray(),
                    request.text
                );
                break;
            case NarrativeRequestKind.End:
                m_restoring = false;
                Finish();
                break;
        }
    }

    // The executor keeps what is on stage as data; a restore rebuilds the picture from it without transitions.
    private void Replay(
        StageSystem stage,
        NarrativeStageEntry entry
    ) {
        var request = new NarrativeRequest
        {
            kind = entry.kind,
            target = entry.target ?? string.Empty,
            variant = entry.variant ?? string.Empty,
            parameters = (entry.parameters ?? []).ToDictionary(static value => value.name, static value => value.value)
        };
        switch (entry.kind)
        {
            case NarrativeRequestKind.Scene:
                _ = stage.SetBackground(FindBackground(request.target), StageTransition.none);
                break;
            case NarrativeRequestKind.Show:
                Show(stage, request);
                break;
            case NarrativeRequestKind.PlayAudio:
                PlayAudio(request);
                break;
        }
    }

    private void Show(
        StageSystem stage,
        NarrativeRequest request
    ) {
        StageTransition transition = ResolveTransition(request, StageTransition.Fade(DEFAULT_TRANSITION));
        if (FindActor(request.target) is { } actor)
        {
            _ = stage.Show(
                actor,
                request.variant.Length > 0 ? request.variant : null,
                ResolveAnchor(request.GetText("at")),
                transition,
                NovelNames.Normalize(request.target)
            );
        }
        else if (FindBackground(request.target) is { } image)
        {
            // A show statement that names an image instead of a character places it as an overlay, e.g. a CG.
            _ = stage.ShowSprite(NovelNames.Normalize(request.target), image, null, transition);
        }
        else
        {
            Notify($"The script shows '{request.target}', which is not bound on the Novel Director.");
        }
    }

    private void Hide(
        StageSystem stage,
        NarrativeRequest request
    ) {
        StageTransition transition = ResolveTransition(request, StageTransition.Fade(DEFAULT_TRANSITION));
        _ = stage.Hide(NovelNames.Normalize(request.target), transition);
    }

    private void PlayAudio(NarrativeRequest request)
    {
        if (FindSound(request.variant) is not { } clip)
        {
            Notify($"The script plays '{request.variant}', which is not bound on the Novel Director.");
            return;
        }

        NovelAudioChannel channel = ResolveChannel(request.target);
        double volume = request.GetNumber("volume", 1);
        m_audio.Play(
            channel,
            clip,
            (float)(volume > 1.0 ? volume / 100.0 : volume),
            request.GetFlag("loop") || channel is NovelAudioChannel.Music or NovelAudioChannel.Ambience,
            m_restoring ? 0f : (float)request.GetNumber("fadein")
        );
    }

    private void RunCommand(
        StageSystem stage,
        NarrativeRequest request
    ) {
        StageCamera? camera = stage.camera;
        switch (request.target)
        {
            case NovelCommands.SHAKE when camera is not null && !m_restoring:
                _ = camera.Shake((float)request.GetNumber("strength", 0.2), (float)request.GetNumber("duration", 0.4));
                break;
            case NovelCommands.ZOOM when camera is not null:
                _ = camera.ZoomTo((float)request.GetNumber("scale", 1), m_restoring ? 0f : (float)request.GetNumber("duration", 0.5));
                break;
            case NovelCommands.RESET_CAMERA when camera is not null:
                _ = camera.ResetView(m_restoring ? 0f : (float)request.GetNumber("duration", 0.5));
                break;
            case NovelCommands.NOTIFY when !m_restoring:
                Notify(request.GetText("text"));
                break;
        }
    }

    private void PresentLine(
        StageSystem stage,
        NarrativeRequest request
    ) {
        stage.SetSpeaker(request.speaker.Length > 0 ? FindActor(request.speaker) : null);
        m_audio.Stop(NovelAudioChannel.Voice);
        if (request.voice.Length > 0 && FindSound(request.voice) is { } voice && !m_skip)
        {
            m_audio.Play(NovelAudioChannel.Voice, voice);
        }

        m_autoTimer = 0f;
        m_skipTimer = 0f;
        PresentDialogue(request.speakerName.Length > 0 ? request.speakerName : request.speaker, ToMarkup(request));
    }

    private void UpdateReading(float deltaTime)
    {
        if (m_skip)
        {
            m_skipTimer += deltaTime;
            if (m_skipTimer >= SKIP_INTERVAL)
            {
                m_skipTimer = 0f;
                Advance();
            }
            return;
        }

        if (!m_auto || IsRevealing() || m_audio.IsPlaying(NovelAudioChannel.Voice))
        {
            return;
        }

        m_autoTimer += deltaTime;
        if (m_autoTimer >= m_profile.autoDelay)
        {
            Advance();
        }
    }

    private void Finish()
    {
        m_phase = NovelPhase.Ended;
        StoreProfile();
        if (showTitleScreen)
        {
            ShowTitle();
        }
        else
        {
            HideMenus();
            Notify("The End");
        }
    }

    private StageTransition ResolveTransition(
        NarrativeRequest request,
        StageTransition fallback
    ) {
        if (m_restoring || m_skip)
        {
            return StageTransition.none;
        }

        string name = NovelNames.Normalize(request.GetText("transition"));
        float duration = (float)request.GetNumber("duration", fallback.duration > 0f ? fallback.duration : DEFAULT_TRANSITION);
        return name switch
        {
            "" => request.parameters.ContainsKey("duration") ? fallback with { duration = duration } : fallback,
            "none" or "cut" or "instant" => StageTransition.none,
            "fade" => StageTransition.Fade(duration),
            "crossfade" => StageTransition.CrossFade(duration),
            "dissolve" => StageTransition.Dissolve(null, duration),
            "slide" or "slideleft" => StageTransition.Slide(StageDirection.Left, duration),
            "slideright" => StageTransition.Slide(StageDirection.Right, duration),
            "slideup" => StageTransition.Slide(StageDirection.Up, duration),
            "slidedown" => StageTransition.Slide(StageDirection.Down, duration),
            "wipe" or "wipeleft" => StageTransition.Wipe(StageDirection.Left, duration),
            "wiperight" => StageTransition.Wipe(StageDirection.Right, duration),
            "wipeup" => StageTransition.Wipe(StageDirection.Up, duration),
            "wipedown" => StageTransition.Wipe(StageDirection.Down, duration),
            _ => fallback
        };
    }

    private static StageAnchor ResolveAnchor(string name)
        => NovelNames.Normalize(name) switch
        {
            "left" => StageAnchor.Left,
            "right" => StageAnchor.Right,
            "center" or "middle" => StageAnchor.Center,
            _ => StageAnchor.Custom
        };

    private static NovelAudioChannel ResolveChannel(string name)
        => NovelNames.Normalize(name) switch
        {
            "music" or "bgm" => NovelAudioChannel.Music,
            "ambience" or "ambient" => NovelAudioChannel.Ambience,
            "voice" => NovelAudioChannel.Voice,
            _ => NovelAudioChannel.Sound
        };

    private static string ToMarkup(NarrativeRequest request)
    {
        if (request.runs.Count == 0)
        {
            return request.text;
        }

        var markup = new StringBuilder(request.text.Length + 32);
        foreach (NarrativeTextRun run in request.runs)
        {
            string[] tags = run.tags ?? [];
            foreach (string tag in tags)
            {
                markup.Append('[').Append(tag).Append(']');
            }

            markup.Append(run.text);
            for (int index = tags.Length - 1; index >= 0; index--)
            {
                int separator = tags[index].IndexOf('=');
                markup.Append("[/").Append(separator < 0 ? tags[index] : tags[index][..separator]).Append(']');
            }
        }
        return markup.ToString();
    }
}
