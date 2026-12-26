using System;
using System.Collections.Generic;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Rendering;
using InnoEngine.Scene;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Directs the stage of one scene: shows and hides characters and sprites, changes the background, moves the
/// camera, skips running transitions and captures or restores the complete stage state.
/// </summary>
/// <remarks>
/// Add one Stage System to a scene to drive it from a story director. Visuals authored in the scene and visuals
/// spawned by this system are both controlled; spawned visuals are identified by an actor ID, which defaults to
/// the character asset name.
/// </remarks>
[StableTypeID("4a9d7c2e-8f15-4b63-9e0a-2c6b8d4f1a0a")]
public sealed class StageSystem : GameSystem
{
    private const int BACKGROUND_ORDER = -1000;

    private readonly Dictionary<string, GameObject> m_actors = new(StringComparer.Ordinal);

    /// <summary>
    /// Gets the stage camera that renders the scene, or <see langword="null"/> when the scene has none.
    /// </summary>
    public StageCamera? camera
    {
        get
        {
            StageCamera? selected = null;
            foreach (StageCamera candidate in scene.GetComponents<StageCamera>())
            {
                if (candidate.isActiveAndEnabled && (selected is null || candidate.priority > selected.priority))
                {
                    selected = candidate;
                }
            }
            return selected;
        }
    }

    /// <summary>
    /// Gets the background of the scene, or <see langword="null"/> when none exists yet.
    /// </summary>
    public StageBackground? background
    {
        get
        {
            IReadOnlyList<StageBackground> backgrounds = scene.GetComponents<StageBackground>();
            return backgrounds.Count > 0 ? backgrounds[0] : null;
        }
    }

    /// <summary>
    /// Gets a value indicating whether any visual or camera of the scene is still transitioning.
    /// </summary>
    public bool isBusy
    {
        get
        {
            foreach (StageVisual visual in scene.GetComponents<StageVisual>())
            {
                if (visual.isTransitioning)
                {
                    return true;
                }
            }
            foreach (StageCamera candidate in scene.GetComponents<StageCamera>())
            {
                if (candidate.isTransitioning)
                {
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>
    /// Changes the background image, creating a background object when the scene has none.
    /// </summary>
    /// <param name="texture">
    /// The image to show; <see langword="null"/> clears the background.
    /// </param>
    /// <param name="transition">
    /// The transition to play; <see langword="null"/> uses the project's default background transition.
    /// </param>
    /// <returns>
    /// The running operation.
    /// </returns>
    public StageOperation SetBackground(
        TextureAsset? texture,
        StageTransition? transition = null
    ) {
        StageBackground target = background ?? Spawn<StageBackground>("Background", "background");
        if (ReferenceEquals(target.gameObject, m_actors.GetValueOrDefault("background")) && target.texture is null)
        {
            target.sortingOrder = BACKGROUND_ORDER;
        }
        StageTransition resolved = transition ?? StageProjectSettings.current.backgroundTransition;
        if (!target.visible)
        {
            target.texture = texture;
            return target.Show(resolved);
        }
        return target.SetTexture(texture, resolved);
    }

    /// <summary>
    /// Shows a character, creating its stage object on first use and changing expression or position otherwise.
    /// </summary>
    /// <param name="character">
    /// The character definition.
    /// </param>
    /// <param name="expression">
    /// The expression name; <see langword="null"/> keeps the current or default expression.
    /// </param>
    /// <param name="anchor">
    /// The anchor to stand at; <see cref="StageAnchor.Custom"/> keeps the current position.
    /// </param>
    /// <param name="transition">
    /// The transition to play; <see langword="null"/> uses the project's default show or expression transition.
    /// </param>
    /// <param name="actorID">
    /// The actor identity; <see langword="null"/> uses the character asset name.
    /// </param>
    /// <returns>
    /// The running operation.
    /// </returns>
    public StageOperation Show(
        StageCharacterAsset character,
        string? expression = null,
        StageAnchor anchor = StageAnchor.Custom,
        StageTransition? transition = null,
        string? actorID = null
    ) {
        ArgumentNullException.ThrowIfNull(character);
        string id = actorID ?? character.name;
        StageProjectSettings settings = StageProjectSettings.current;
        StageCharacter? existing = FindCharacter(id) ?? FindCharacter(character);
        if (existing is null)
        {
            StageCharacter spawned = Spawn<StageCharacter>(character.resolvedDisplayName, id);
            spawned.visible = false;
            spawned.character = character;
            spawned.expression = expression ?? string.Empty;
            spawned.anchor = anchor == StageAnchor.Custom ? StageAnchor.Center : anchor;
            return spawned.Show(transition ?? settings.showTransition);
        }

        if (!existing.visible)
        {
            existing.character = character;
            if (expression is not null)
            {
                existing.expression = expression;
            }
            if (anchor != StageAnchor.Custom)
            {
                existing.anchor = anchor;
            }
            return existing.Show(transition ?? settings.showTransition);
        }

        StageOperation operation = StageOperation.completed;
        StageTransition change = transition ?? settings.expressionTransition;
        if (anchor != StageAnchor.Custom && anchor != existing.anchor)
        {
            operation = existing.MoveToAnchor(anchor, MathF.Max(0f, change.duration));
        }
        if (!ReferenceEquals(existing.character, character))
        {
            operation = existing.SetCharacter(character, expression, change);
        }
        else if (expression is not null && !string.Equals(existing.expression, expression, StringComparison.OrdinalIgnoreCase))
        {
            operation = existing.SetExpression(expression, change);
        }
        return operation;
    }

    /// <summary>
    /// Shows a free sprite identified by an actor ID, creating it on first use.
    /// </summary>
    /// <param name="actorID">
    /// The actor identity of the sprite.
    /// </param>
    /// <param name="texture">
    /// The image to show.
    /// </param>
    /// <param name="position">
    /// The stage position of the sprite pivot; <see langword="null"/> keeps the current position.
    /// </param>
    /// <param name="transition">
    /// The transition to play; <see langword="null"/> uses the project's default show transition.
    /// </param>
    /// <returns>
    /// The running operation.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="actorID"/> is empty or consists only of white space.
    /// </exception>
    public StageOperation ShowSprite(
        string actorID,
        TextureAsset? texture,
        Vector2? position = null,
        StageTransition? transition = null
    ) {
        ArgumentException.ThrowIfNullOrWhiteSpace(actorID);
        StageTransition resolved = transition ?? StageProjectSettings.current.showTransition;
        StageSprite? sprite = Find<StageSprite>(actorID);
        bool created = sprite is null;
        sprite ??= Spawn<StageSprite>(actorID, actorID);
        if (position is Vector2 target)
        {
            sprite.transform.localPosition = new Vector3(target.x, target.y, sprite.transform.localPosition.z);
        }
        if (created || !sprite.visible)
        {
            sprite.visible = false;
            sprite.texture = texture;
            return sprite.Show(resolved);
        }
        return sprite.SetTexture(texture, resolved);
    }

    /// <summary>
    /// Hides the visual of a character.
    /// </summary>
    /// <param name="character">
    /// The character definition.
    /// </param>
    /// <param name="transition">
    /// The transition to play; <see langword="null"/> uses the project's default show transition.
    /// </param>
    /// <returns>
    /// The running operation, already completed when the character is not on stage.
    /// </returns>
    public StageOperation Hide(
        StageCharacterAsset character,
        StageTransition? transition = null
    ) {
        ArgumentNullException.ThrowIfNull(character);
        return HideVisual(FindCharacter(character), transition);
    }

    /// <summary>
    /// Hides the visual identified by an actor ID or GameObject name.
    /// </summary>
    /// <param name="actorID">
    /// The actor identity or GameObject name.
    /// </param>
    /// <param name="transition">
    /// The transition to play; <see langword="null"/> uses the project's default show transition.
    /// </param>
    /// <returns>
    /// The running operation, already completed when no such visual is on stage.
    /// </returns>
    public StageOperation Hide(
        string actorID,
        StageTransition? transition = null
    ) => HideVisual(Find<StageVisual>(actorID), transition);

    /// <summary>
    /// Hides every character on stage.
    /// </summary>
    /// <param name="transition">
    /// The transition to play; <see langword="null"/> uses the project's default show transition.
    /// </param>
    /// <returns>
    /// The operation of the last hidden character, already completed when none was shown.
    /// </returns>
    public StageOperation HideAllCharacters(StageTransition? transition = null)
    {
        StageOperation operation = StageOperation.completed;
        foreach (StageCharacter character in scene.GetComponents<StageCharacter>())
        {
            if (character.visible)
            {
                operation = HideVisual(character, transition);
            }
        }
        return operation;
    }

    /// <summary>
    /// Marks one character as the speaker and dims every other visible character.
    /// </summary>
    /// <param name="speaker">
    /// The speaking character; <see langword="null"/> restores every character.
    /// </param>
    public void SetSpeaker(StageCharacterAsset? speaker)
    {
        foreach (StageCharacter character in scene.GetComponents<StageCharacter>())
        {
            bool dim = speaker is not null && !ReferenceEquals(character.character, speaker);
            if (character.dimmed != dim)
            {
                _ = character.SetDimmed(dim);
            }
        }
    }

    /// <summary>
    /// Finds the stage character that shows a character definition.
    /// </summary>
    /// <param name="character">
    /// The character definition.
    /// </param>
    /// <returns>
    /// The stage character, or <see langword="null"/> when the character is not in the scene.
    /// </returns>
    public StageCharacter? FindCharacter(StageCharacterAsset character)
    {
        ArgumentNullException.ThrowIfNull(character);
        foreach (StageCharacter candidate in scene.GetComponents<StageCharacter>())
        {
            if (ReferenceEquals(candidate.character, character))
            {
                return candidate;
            }
        }
        return null;
    }

    /// <summary>
    /// Finds a stage character by actor ID or GameObject name.
    /// </summary>
    /// <param name="actorID">
    /// The actor identity or GameObject name.
    /// </param>
    /// <returns>
    /// The stage character, or <see langword="null"/> when none matches.
    /// </returns>
    public StageCharacter? FindCharacter(string actorID) => Find<StageCharacter>(actorID);

    /// <summary>
    /// Completes every running transition and camera move of the scene immediately.
    /// </summary>
    public void SkipAll()
    {
        foreach (StageVisual visual in scene.GetComponents<StageVisual>())
        {
            visual.SkipTransitions();
        }
        foreach (StageCamera candidate in scene.GetComponents<StageCamera>())
        {
            candidate.SkipTransitions();
        }
    }

    /// <summary>
    /// Captures the target state of the camera and every stage visual of the scene.
    /// </summary>
    /// <returns>
    /// A snapshot that <see cref="Restore"/> can apply later, including in another session.
    /// </returns>
    public StageSnapshot Capture()
    {
        var snapshot = new StageSnapshot();
        if (camera is { } view)
        {
            snapshot.hasCamera = true;
            snapshot.cameraPosition = view.transform.localPosition;
            snapshot.cameraRoll = view.transform.localEulerAnglesXYZDegrees.z;
            snapshot.cameraZoom = view.zoom;
        }
        var states = new List<StageVisualState>();
        foreach (StageVisual visual in scene.GetComponents<StageVisual>())
        {
            states.Add(CaptureVisual(visual));
        }
        snapshot.visuals = [.. states];
        return snapshot;
    }

    /// <summary>
    /// Applies a snapshot: running transitions are skipped, spawned actors missing from the snapshot are removed,
    /// missing spawned actors are recreated and every captured visual receives its stored state.
    /// </summary>
    /// <param name="snapshot">
    /// The snapshot to apply.
    /// </param>
    public void Restore(StageSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        SkipAll();
        if (snapshot.hasCamera && camera is { } view)
        {
            view.transform.localPosition = snapshot.cameraPosition;
            Vector3 rotation = view.transform.localEulerAnglesXYZDegrees;
            view.transform.localEulerAnglesXYZDegrees = new Vector3(rotation.x, rotation.y, snapshot.cameraRoll);
            view.zoom = snapshot.cameraZoom;
        }

        var keep = new HashSet<string>(StringComparer.Ordinal);
        foreach (StageVisualState state in snapshot.visuals)
        {
            if (!string.IsNullOrEmpty(state.actorID))
            {
                keep.Add(state.actorID);
            }
        }
        foreach (string actorID in new List<string>(m_actors.Keys))
        {
            GameObject actor = m_actors[actorID];
            if (!keep.Contains(actorID) || actor.isDestroyed)
            {
                m_actors.Remove(actorID);
                if (!actor.isDestroyed)
                {
                    _ = scene.DestroyObject(actor);
                }
            }
        }

        foreach (StageVisualState state in snapshot.visuals)
        {
            StageVisual? visual = Resolve(state);
            if (visual is not null)
            {
                ApplyVisual(visual, state);
            }
        }
    }

    /// <summary>
    /// Forgets destroyed actors.
    /// </summary>
    protected override void OnUpdate()
    {
        if (m_actors.Count == 0)
        {
            return;
        }
        foreach (string actorID in new List<string>(m_actors.Keys))
        {
            if (m_actors[actorID].isDestroyed)
            {
                m_actors.Remove(actorID);
            }
        }
    }

    /// <summary>
    /// Releases actor references when the system is destroyed.
    /// </summary>
    protected override void OnDestroy() => m_actors.Clear();

    private StageOperation HideVisual(
        StageVisual? visual,
        StageTransition? transition
    ) => visual is null || !visual.visible
         ? StageOperation.completed
         : visual.Hide(transition ?? StageProjectSettings.current.showTransition);

    private TVisual? Find<TVisual>(string actorID)
        where TVisual : StageVisual
    {
        if (m_actors.TryGetValue(actorID, out GameObject? actor)
            && !actor.isDestroyed
            && actor.TryGetComponent<TVisual>(out TVisual? spawned)
        ) {
            return spawned;
        }
        foreach (TVisual candidate in scene.GetComponents<TVisual>())
        {
            if (string.Equals(candidate.gameObject.name, actorID, StringComparison.Ordinal))
            {
                return candidate;
            }
        }
        return null;
    }

    private TVisual Spawn<TVisual>(
        string objectName,
        string actorID
    ) where TVisual : StageVisual
    {
        GameObject actor = scene.CreateObject(string.IsNullOrWhiteSpace(objectName) ? actorID : objectName);
        m_actors[actorID] = actor;
        return actor.AddComponent<TVisual>();
    }

    private StageVisual? Resolve(StageVisualState state)
    {
        if (string.IsNullOrEmpty(state.actorID))
        {
            foreach (StageVisual candidate in scene.GetComponents<StageVisual>())
            {
                if (candidate.gameObject.identity.persistentID == state.objectID)
                {
                    return candidate;
                }
            }
            return null;
        }
        return state.kind switch
        {
            StageVisualKind.Background => Find<StageBackground>(state.actorID) ?? Spawn<StageBackground>(state.actorID, state.actorID),
            StageVisualKind.Character => Find<StageCharacter>(state.actorID)
                                         ?? Spawn<StageCharacter>(state.character?.resolvedDisplayName ?? state.actorID, state.actorID),
            _ => Find<StageSprite>(state.actorID) ?? Spawn<StageSprite>(state.actorID, state.actorID)
        };
    }

    private StageVisualState CaptureVisual(StageVisual visual)
    {
        GameObject owner = visual.gameObject;
        string actorID = string.Empty;
        foreach ((string id, GameObject actor) in m_actors)
        {
            if (ReferenceEquals(actor, owner))
            {
                actorID = id;
                break;
            }
        }
        var state = new StageVisualState
        {
            objectID = owner.identity.persistentID,
            actorID = actorID,
            position = visual.transform.localPosition,
            rotation = visual.transform.localEulerAnglesXYZDegrees,
            scale = visual.transform.localScale,
            visible = visual.visible,
            tint = visual.tint,
            opacity = visual.opacity,
            flipX = visual.flipX,
            flipY = visual.flipY,
            sortingOrder = visual.sortingOrder,
            expression = string.Empty
        };
        switch (visual)
        {
            case StageBackground stageBackground:
                state.kind = StageVisualKind.Background;
                state.texture = stageBackground.texture;
                state.fitMode = stageBackground.fitMode;
                break;
            case StageCharacter stageCharacter:
                state.kind = StageVisualKind.Character;
                state.character = stageCharacter.character;
                state.expression = stageCharacter.expression;
                state.anchor = stageCharacter.anchor;
                state.dimmed = stageCharacter.dimmed;
                break;
            case StageSprite stageSprite:
                state.kind = StageVisualKind.Sprite;
                state.texture = stageSprite.texture;
                state.pivot = stageSprite.pivot;
                break;
        }
        return state;
    }

    private static void ApplyVisual(
        StageVisual visual,
        StageVisualState state
    ) {
        visual.SkipTransitions();
        switch (visual)
        {
            case StageBackground stageBackground:
                stageBackground.texture = state.texture;
                stageBackground.fitMode = state.fitMode;
                break;
            case StageCharacter stageCharacter:
                stageCharacter.character = state.character;
                stageCharacter.expression = state.expression ?? string.Empty;
                stageCharacter.anchor = StageAnchor.Custom;
                stageCharacter.dimmed = state.dimmed;
                break;
            case StageSprite stageSprite:
                stageSprite.texture = state.texture;
                stageSprite.pivot = state.pivot;
                break;
        }
        visual.transform.localPosition = state.position;
        visual.transform.localEulerAnglesXYZDegrees = state.rotation;
        visual.transform.localScale = state.scale;
        if (visual is StageCharacter anchored)
        {
            anchored.RestoreAnchor(state.anchor);
        }
        visual.tint = state.tint;
        visual.opacity = state.opacity;
        visual.flipX = state.flipX;
        visual.flipY = state.flipY;
        visual.sortingOrder = state.sortingOrder;
        _ = state.visible ? visual.Show() : visual.Hide();
    }
}
