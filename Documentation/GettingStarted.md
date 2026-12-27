# Getting started: your first visual novel

This guide builds a short playable visual novel from an empty project, using only the Editor window. Every
screenshot was taken while following these steps on macOS (`macos-arm64`). What was and was not exercised is listed
at the end and in [Verification](Verification.md).

The idea in one paragraph: the **story** is a script asset. The script refers to backgrounds, characters,
expressions and sounds **by name**. In the scene, one game object with a **Novel Director** plays the story, and
other game objects give those names a texture or a clip. The name the script uses is the name of the game object.

## 1. Install the plugins

Build the four packages and copy them into the `Plugins/` folder of your project:

```bash
Tools/build-plugins.sh --engine <InnoEngine checkout>
cp Artifacts/*.iplugin <project>/Plugins/
```

Put your images and audio under `<project>/Assets/` (here: `Backgrounds/`, `Characters/`, `Audio/`) and open the
project in the InnoEngine Editor.

![Empty project with the plugins installed](Images/GettingStarted/01-empty-project.png)

## 2. Create the story

Right-click in the **File** panel and choose **Visual Novel > Story**. A `New Story.vnstory` asset appears; it
already contains a short branching example script.

![Visual Novel > Story in the File panel menu](Images/GettingStarted/02-create-story.png)

Double-click the asset to open the story workspace. The script is on the left; selecting a line shows its fields on
the right.

![Story workspace](Images/GettingStarted/03-story-workspace.png)

The example script, shortened:

```text
character Makoto "Makoto" color #ff80a0
$ affection = 0

scene school_gate_spring_day with crossfade duration 1
play music after_school volume 70% loop fadein 1
show Makoto smile
Makoto "Senpai! You are coming to the club today, right?"
menu "Go to the club room?":
    "Of course I will" default:
        show Makoto shy
        $ affection += 2
    "I want to go home early today":
        show Makoto surprised
        $ affection -= 1

if affection >= 3:
    call good_ending
else:
    call normal_ending

label good_ending:
    "-- Good Ending reached."
```

Note the names it uses: backgrounds `school_gate_spring_day` and `club_room_dusk`, the character `Makoto` with the
expressions `smile`, `shy`, `surprised`, `calm` and `eyes_closed`, and the music clip. The generated script plays
`bgm/after_school.mp3`; select that line and change **Clip** to `after_school` so it is a plain name.

![Editing the Clip field of a play command](Images/GettingStarted/04-edit-command.png)

## 3. Create the scene and the director

1. In the **Hierarchy**, click **New Scene**.
2. Right-click the scene, create a game object and rename it `Director`.
3. **Add Component**, search for `NovelDirector` and add it.
4. Set **Story Path** to the project path of the story, here `New Story.vnstory`.
5. Set **Title**, and pick a **Title Background** from the list.

![Novel Director in the Inspector](Images/GettingStarted/05-novel-director.png)

Asset fields are drop-down lists of every matching asset in the project.

![Picking a texture](Images/GettingStarted/06-asset-picker.png)

Story Path is a path, not an asset reference. If you move or rename the story, update the path.

## 4. Give the script names their assets

Create one game object per name. Leave **Script Name** empty to use the object name.

| The script says | Create a game object named | Add component | Pick |
| --- | --- | --- | --- |
| `scene school_gate_spring_day` | `school_gate_spring_day` | `NovelBackground` | Texture |
| `scene club_room_dusk` | `club_room_dusk` | `NovelBackground` | Texture |
| `play music after_school` | `after_school` | `NovelSound` | Clip |
| `show Makoto ...` | `Makoto` | `NovelActor` | (nothing required) |
| `show Makoto smile` | `smile`, as a child of `Makoto` | `NovelPortrait` | Texture |

![Novel Sound](Images/GettingStarted/07-novel-sound.png)

Add one child with a `NovelPortrait` per expression. The Inspector shows a thumbnail of the picked texture.

![Novel Portrait under the actor](Images/GettingStarted/08-novel-portrait.png)

If the character is too large or too small in the game, set **Pixels Per Unit** on the `NovelActor`. The example
uses `130` for a 768x1152 portrait; `0` uses the Stage project setting.

Save with Cmd+S (Ctrl+S on Windows). The finished hierarchy:

![Finished hierarchy](Images/GettingStarted/09-hierarchy.png)

## 5. Play

Open the **Game** tab and press **Play** in the toolbar. The director creates the stage camera and the whole
interface (title, dialogue box, choices, save/load, backlog, settings) at runtime; you do not build them.

Click **New Game**, click to advance, and click a choice.

![A choice in Play Mode](Images/GettingStarted/10-play-choice.png)

![The good ending](Images/GettingStarted/11-good-ending.png)

The quick menu at the bottom of the dialogue box has Auto, Skip, Log, Save, Load, Settings and Hide. Press **Stop**
to return to Edit Mode.

## 6. Export the game

```bash
cd <InnoEngine checkout>
dotnet run --project entry/InnoEngine.Build -- support-pack --target macos-arm64 --output <packs>
dotnet run --project entry/InnoEngine.Build -- game \
    --tools-target macos-arm64 --target macos-arm64 \
    --project <project> --support-packs <packs> \
    --startup-scene "Untitled Scene.iscene" \
    --output <output>
```

![The exported application](Images/GettingStarted/12-exported-game.png)

## Scene View and Game View

- **Game View** is the preview: it shows the stage in Edit Mode and runs the story in Play Mode.
- **Scene View** is where stage objects are selected and moved. The name objects from step 4 are a library, not
  stage objects, so with only them the Scene View is empty, as in the screenshots above.
- To place something by hand, add Stage components (`StageCamera`, `StageBackground`, `StageCharacter`,
  `StageSprite`) to the scene. They are drawn in the Scene View with a frame, anchor arrows and move arrows; the
  **Move Stage Visual** tool drags the selected one and Undo reverts it. The "Paper Stars" sample in
  `Sandbox/Assets/Demo` is built this way.

## Doing the same from the command line

Everything above is also available to scripts and AI agents through the Editor command line. Query
`visual-novel/catalog` (and `visual-novel-stage/catalog`, `visual-novel-ui/catalog`) for component IDs, script
commands and these workflow steps, then use the discovered `scene/*`, `inspector/*`, `assets/*` and `play-mode/*`
actions. The "Paper Stars" sample scene was created this way.

## What this walkthrough did and did not exercise

Done exactly as written, on macOS `macos-arm64`:

- Steps 2 to 5 in the Editor window with mouse and keyboard, ending at "Good Ending reached" and the return to the
  title screen.
- Step 6: the export finished and the exported application opened on its title screen.

Not done in this walkthrough:

- The normal ending, Save, Load, Log and Settings in this project. They were exercised in the "Paper Stars" sample
  only.
- Playing the exported application past its title screen.
- Step 1 as a single script run from a clean checkout; the packages were exported with the same commands, one at a
  time.
- Audio was started without errors but not listened to.
- Windows and Linux.

Known limits that affect a first project:

- Clicking outside the dialogue box does not advance the story; click the dialogue box or press Enter.
- The Scene View tool only moves. There are no rotate or scale handles.
- A new scene is saved as `Untitled Scene.iscene`; rename it in the File panel if needed and use that name for
  `--startup-scene`.
