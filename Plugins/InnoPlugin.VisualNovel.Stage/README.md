# InnoPlugin.VisualNovel.Stage

A general layered 2D stage for InnoEngine with its own rendering. It draws backgrounds, sprites and character portraits on ordinary Scene GameObjects and knows nothing about stories, dialogue or UI, so any 2D narrative or performance game can reuse it.

| Item | Value |
| --- | --- |
| pluginId | `innoplugin.visualnovel.stage` |
| displayName | `InnoPlugin.VisualNovel.Stage` |
| Dependencies | None (no Rendering2D, no Canvas) |
| Runtime namespace | `InnoPlugin.VisualNovel.Stage` |
| Editor namespace | `InnoPlugin.VisualNovel.Stage.Editor` |

## Layout

```text
Assets/
├── Runtime/    Components, character asset, transitions, render model and pipeline, snapshot, StageSystem
├── Editor/     Viewport contributors, gizmos, inspectors, character asset editor, project settings
├── Shaders/    Stage shader sources and the generated shader
├── Materials/  Generated stage material
├── Samples/    Sample textures, characters, the StageSample and StageVideoSample scenes, the showcase script and a sample frame sheet
└── Tests/      PlayTest contracts and their fixture scene
```

## Runtime API

All stage objects are ordinary components. `StageSystem` is the facade a director drives; add it to a scene with `scene.AddSystem<StageSystem>()`. It finds or creates the GameObjects it needs.

### StageSystem

| Member | Purpose |
| --- | --- |
| `camera`, `background` | The scene's `StageCamera` and `StageBackground`. |
| `isBusy` | True while any stage transition runs. |
| `SetBackground(TextureAsset? texture, StageTransition? transition = null)` | Changes the background. |
| `Show(StageCharacterAsset character, string? expression = null, StageAnchor anchor = Custom, StageTransition? transition = null, string? actorID = null)` | Shows a character, or changes its expression and anchor when it is already on stage. |
| `ShowSprite(string actorID, TextureAsset? texture, Vector2? position = null, StageTransition? transition = null)` | Shows a free sprite. |
| `Hide(StageCharacterAsset character, ...)`, `Hide(string actorID, ...)`, `HideAllCharacters(...)` | Hides visuals. |
| `SetSpeaker(StageCharacterAsset? speaker)` | Dims every character except the speaker. |
| `FindCharacter(StageCharacterAsset)`, `FindCharacter(string actorID)` | Looks up a character on stage. |
| `SkipAll()` | Completes every running transition at once. |
| `Capture()` / `Restore(StageSnapshot)` | Serializable stage state for save and load. |

A null transition uses the project default for that kind of change.

### Components

- `StageVisual` (base): `visible`, `tint`, `opacity`, `flipX`, `flipY`, `sortingOrder`; `Show`, `Hide`, `MoveTo`, `ScaleTo`, `RotateTo`, `TintTo`, `FadeTo`, `SkipTransitions`.
- `StageSprite`: a textured image with pivot and pixels per unit.
- `StageBackground`: `texture`, `fitMode` (`StageFitMode`), `SetTexture(next, transition)`.
- `StageCharacter`: `character`, `expression`, `anchor`, `dimmed`; `SetExpression`, `SetCharacter`, `SetDimmed`, `MoveToAnchor`, `GetAnchorPosition`.
- `StageLayer`: `distance` and tint for a group of children; `parallaxFactor` follows the camera pan.
- `StageVideo`: frame-sheet playback, see below.
- `StageCamera`: reference frame fit, `PanTo`, `ZoomTo`, `RollTo`, `Focus`, `Shake`, `ResetView`.

### StageVideo

`StageVideo` plays an opening movie, ending or cutscene from a frame sheet: one texture holding every frame in a grid, ordered left to right and top to bottom. Produce a sheet with FFmpeg, then import it as a texture:

```sh
ffmpeg -i cutscene.mp4 -vf "fps=12,scale=320:-1,tile=6x6" -frames:v 1 CutsceneSheet.png
```

Set `sheet`, `columns`, `rows`, `frameCount` (0 plays every cell), `frameRate`, `loop`, `playOnStart`, `hideWhenFinished` and `fitMode`. `Play()` returns a `StageOperation` that completes after the last frame; `Skip()` jumps to the end and `Stop()` holds the current frame. Split a long video into several sheets that fit the GPU texture limit.

### Transitions and operations

`StageTransition` factories: `Fade`, `CrossFade`, `Dissolve(mask, duration, softness, easing)`, `Slide(direction, ...)`, `Wipe(direction, ...)`, and `StageTransition.none`.

Every change returns a `StageOperation`: `isRunning`, `isCompleted`, `isCancelled`, `progress`, `duration`, the `finished` event, `Skip()`, `Cancel()`, and `await operation` (the result is true when it completed rather than cancelled).

```csharp
StageSystem stage = scene.AddSystem<StageSystem>();
await stage.SetBackground(day, StageTransition.CrossFade(0.6f));
StageOperation enter = stage.Show(airi, "Smile", StageAnchor.Left, StageTransition.Fade(0.3f));
enter.finished += _ => stage.SetSpeaker(airi);
stage.SkipAll();
StageSnapshot save = stage.Capture();
stage.Restore(save);
```

### Assets and settings

- `StageCharacterAsset`: `displayName`, `nameColor`, named expressions (`SetExpression`, `RemoveExpression`, `TryGetExpression`, `ResolveTexture`), `defaultExpression`, `pivot`, `pixelsPerUnit`, `anchorOffset`, `avatarCrop`.
- `StageSnapshot` (`ISerializable`): camera pose plus one `StageVisualState` per visual.
- `StageProjectSettings`: reference resolution, pixels per unit, left/center/right anchors, baseline, speaker dimming and the default background, show/hide and expression transitions.

## Editor

- **Scene View**: stage rendering with planar navigation, picking, selection outline, move arrows on the selected image, reference frame, safe frame and anchor guides.
- **Game View**: preview through the `StageCamera`, without gizmos.
- **Inspector**: Unity-style sections for `StageCamera`, `StageBackground`, `StageLayer`, `StageSprite` and `StageCharacter` with texture and expression previews.
- **Character asset editor**: identity, expression list with thumbnails, default expression, placement and avatar crop.
- **Project Settings > Visual Novel > Stage**: Reference Frame, Characters, Default Transitions.

Edits go through Editor History and are saved by the Workbench Save command.

### CLI: editing a StageCharacterAsset

Read the command list with the `assets/commands` query (argument: asset ID), then run the `assets/invoke` action with `assetID`, `generation`, `revision`, `id` and `arguments`:

| Command `id` | Arguments |
| --- | --- |
| `set-identity` | `name`, `color` (`#RRGGBB` or `#RRGGBBAA`) |
| `set-expression` | `expression`, `texture` (asset path or ID; empty for none) |
| `rename-expression` | `expression`, `name` |
| `remove-expression` | `expression` |
| `set-default-expression` | `expression` |
| `set-placement` | `pivotX`, `pivotY`, `pixelsPerUnit`, `offsetX`, `offsetY` |
| `set-avatar-crop` | `x`, `y`, `width`, `height` |

`set-expression` can only assign a texture the character already references. Pick a new texture once in the Inspector first; the command reports a clear error otherwise.

Components are edited with the host's generic `inspector/*` actions and scene actions.

The `visual-novel-stage/catalog` query lists component type IDs for `inspector/add-component`, transition kinds, directions, easings, anchors, fit modes and the asset commands.

## Verification

Verified in the Editor on macOS (arm64):

- Scripts compile with zero diagnostics.
- The plugin exports to `.iplugin`.
- Scene View and Game View render the sample stage; preview capture produces PNGs.
- Inspectors, the character asset editor and the Project Settings pages render in the GUI.
- The `Showcase` object of the sample scene plays Dissolve, CrossFade, Wipe, Slide, camera focus and shake; preview captures taken mid-transition show each effect.
- The `StageVideoSample` scene plays a 36-frame sheet; preview captures show the expected frame at 0, 0.5 and 1.5 seconds and after the loop wraps.
- `Tests/StageContracts.test.cs` passes 5/5 through `test/run`: transition completion, skip, snapshot restore, completion and skip for every transition kind, and video playback and skip.

Not verified:

- Rendering in an exported player.

## Limitations

- The Scene View "Move Stage Visual" tool (tool menu, shown while a visual is selected) drags the image by editing the component `Offset`; each drag is one History step. It does not edit the Transform: the host exposes Scene View drags to plugins only through component tools. Rotate and scale tools are not implemented; use the Inspector.
- Dropping File Browser assets into the Scene View and snapping are not implemented.
- `StageCamera.Focus` does not clamp to the background, so a focus near the frame edge can show the clear color.
- `StageVideo` plays pre-decoded frame sheets only: it does not decode video containers at run time, does not play audio, and a Dissolve transition on it samples the mask across the whole sheet. A looping video keeps `StageSystem.isBusy` true until it is stopped.
- Stage-specific CLI surface is limited to the catalog query and the asset commands above; there are no Stage authoring actions.
- `StageCharacter.breathing` is implemented but has no captured evidence. Mesh deformation, particles and post effects are not implemented.
