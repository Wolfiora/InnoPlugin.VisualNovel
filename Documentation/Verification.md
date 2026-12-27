# Verification

This page records what was actually exercised, on which platform, and what was not. Anything not listed under
"Verified" must be treated as unverified.

Environment: macOS (Apple Silicon, `macos-arm64`), InnoEngine Editor Debug build, the Sandbox project with the four
exported `.iplugin` packages installed, and the "Paper Stars" sample in `Sandbox/Assets/Demo`.

## Verified

Build and packaging

- `Tools/build-plugins.sh` logic (the same commands, run step by step): Narrative, Stage, UI and the umbrella package
  export with `InnoEngine.Build plugin`, and the Editor compiles and reloads them without errors.
- Game export with `InnoEngine.Build game --target macos-arm64`: the exported `.app` starts on its own and plays the
  sample (title, dialogue, both choices, save, load, good ending) with the mouse.

Authoring through the Editor command line

- The sample scene, its hierarchy, components and property bindings were created only with discovered Editor
  actions (`scene/create-game-object`, `inspector/add-component`, `scene/set-property`, `assets/create-asset`,
  `assets/invoke`, `editor/save`).
- The catalog queries `visual-novel/catalog`, `visual-novel-stage/catalog` and `visual-novel-ui/catalog` return the
  type IDs, commands and workflow steps.
- Play Mode was driven with `play-mode/enter`, `runtime/input` and `play-mode/capture`.

Authoring through the Editor window

- Scene View (mode "Stage"): the stage camera frame, safe area, anchor arrows, selection outline and move arrows are
  drawn; a click selects the visual under the pointer; the "Move Stage Visual" tool drags the selected visual and
  writes its `Offset`; the toolbar Undo and Redo revert and reapply the drag.
- Game View: previews the authored stage in Edit Mode and runs the story in Play Mode started from the toolbar.
- Inspector: Stage component pages show and edit their properties.
- Inspector: the Novel Director, Novel Background, Novel Actor, Novel Portrait and Novel Sound pages list project
  assets in drop-down pickers and show a thumbnail of the picked texture.
- The [Getting started](GettingStarted.md) walkthrough: from an empty project, a story asset, a scene, the director
  and the name objects were created with mouse and keyboard only, then played in Play Mode to the good ending. That
  project was exported and the exported application opened on its title screen.

Runtime (Play Mode and exported player)

- Title screen with keyboard and pointer navigation.
- Dialogue with speaker name plate, typewriter text and inline color markup.
- Two choice menus, selected by key and by pointer.
- Variables and branching: the route with `affection >= 3` reaches "GOOD ENDING - A Thousand Paper Stars"; the other
  route reaches "NORMAL ENDING - See You Tomorrow". Both were played to the end.
- Backgrounds, character expressions, speaker highlight, camera shake, zoom and reset commands.
- Save to a slot and load from it: the story position, background, characters, choices and the last dialogue line
  are restored.
- Backlog and Settings screens open from the quick menu and close again.

## Not verified

- Windows, Linux and any other platform than `macos-arm64`.
- Audio output was started without errors but was not listened to.
- Scene View mode "UI" (move and resize tools) was exercised by the UI plugin's own probe scene, not in the sample.
- Closing the Editor and reopening the saved scene by hand. The saved scene is the input of the game export and is
  restored after every plugin reload, which reads the same file.
- Gallery, loading screen, auto mode, skip mode, rollback, localization switching, voice lines and the story debugger
  in the sample game. They have unit-level probes in their plugins only.
- `StageVideo` frame-sheet playback in an exported player.
- Gamepad input, IME text input and window-mode switching.
- Running `Tools/build-plugins.sh` as one script from a clean checkout.

## Not supported

- Decoding video containers at run time and packaging FFmpeg: plugin packages cannot carry native libraries.
- Speech recognition, text-to-speech, cloud saves and collaboration.
- Rotating or scaling a stage visual by dragging; a Scene View drag edits the visual `Offset`, not the Transform.
- Advancing the dialogue by clicking outside the dialogue box.

## Known issues

- The Editor reports warning `INNO2002` for `UIKitProbe` in the UI plugin's test scripts.
- A character that stands behind the dialogue box is not dimmed by the box plate.
