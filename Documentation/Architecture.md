# Architecture

This document records the structural decisions of the `InnoPlugin.VisualNovel.*` plugin suite.

## 1. Principles

- **Pure plugin.** InnoEngine source is never modified. Only the engine's formal script API (Runtime, Editor and Authoring scope) and formal extension points are used.
- **No feature-plugin dependencies.** Rendering2D, Canvas and similar plugins are not used. The 2D stage and the interface a visual novel needs are provided by general child plugins in this repository.
- **Native object model.** All runtime content is ordinary GameObjects, components and GameSystems in an ordinary Scene. There is no parallel scene, object, rendering or interface framework.
- **The host owns the workbench.** Scene View, Game View, Hierarchy, Inspector, Play Mode, Editor History, Assets and Serialization belong to the engine. Plugins contribute viewport contributors, gizmos, panels, inspectors, importers and authoring actions.
- **Scene View edits, Game View previews.** Objects are selected, moved and resized in the Scene View with gizmo handles. The Game View shows the result and the running game.

## 2. Why child plugins

| Reason | Result |
| --- | --- |
| Narrative, stage and interface are three unrelated general capabilities that other games need separately | Each is a dependency-free child plugin that exports alone |
| Rendering2D and Canvas are forbidden, yet rendering and interface must not become private visual-novel frameworks | Stage and UI exist as a general 2D stage and a general interface kit; the visual novel is one consumer |
| Director rules, saving and screen wiring only make sense for a visual novel | They live in the umbrella plugin, which composes the three children |
| The engine validates cross-plugin assembly references against the package manifest | The dependency direction is enforced by the engine at the package level |

## 3. Plugins and boundaries

| Plugin | Owns | Does not own |
| --- | --- | --- |
| `InnoPlugin.VisualNovel` | `NovelDirector`, the name library components, audio mixing, save slots and profile, wiring of title, dialogue, choice, backlog, save/load and settings screens, director script commands, the workflow panel and catalog query | General narrative, rendering or interface widgets |
| `InnoPlugin.VisualNovel.Narrative` | Script language, compiler and diagnostics, headless executor, variables, snapshots, localization tables, voice bindings, the story asset, story workspace, narrative map and debugger | Any presentation |
| `InnoPlugin.VisualNovel.Stage` | Stage components (camera, background, layer, sprite, character, video), character asset, transitions, its own render model and shaders, Scene View gizmos and picking, Game View contribution | Story, interface, the viewports themselves |
| `InnoPlugin.VisualNovel.UI` | Canvas, widgets, layout, rich text and typewriter, focus and navigation, themes, preset screens, Scene View layout gizmos | Visual-novel rules, platform window or IME capabilities |

## 4. Dependency direction

```text
                 InnoPlugin.VisualNovel
               /           |            \
              v            v             v
   .Narrative          .Stage           .UI
              \            |            /
               v           v           v
        InnoEngine formal script API and extension points
```

- Child plugins never depend on each other. The director is the only place where narrative requests become stage and interface calls.
- Runtime assemblies never reference Editor assemblies (enforced by the engine).
- Dependencies are declared once in `Tools/Plugins.psd1` and passed to the engine exporter as `--dependencies`, which writes them into the package manifest. The umbrella package embeds the three child packages.

## 5. Runtime flow

1. `NovelDirector` (a `GameBehavior` on an ordinary GameObject) loads the story named by **Story Path** and creates a `NarrativeExecutor`.
2. The executor runs headless and emits `NarrativeRequest` values: scene, show, hide, say, menu, audio, wait, extension commands and restore.
3. The director resolves script names through the library components in the scene (`NovelBackground`, `NovelActor`, `NovelPortrait`, `NovelSound`) and forwards each request to `StageSystem`, the UI screens or `NovelAudioMixer`.
4. Player input reaches the UI canvas; screens raise events that the director turns into `Advance`, `Choose`, `Rollback`, `Save` and `Load`.
5. A save stores the executor snapshot as bytes through host `Storage`. A load restores the executor and rebuilds the stage from the executor's stage entries without transitions.

Stage draws the Game View background and characters; the UI canvas draws on top with its own background disabled, so the two plugins never compete for the same output.

## 6. Editor integration

- **Scene View.** Stage and UI objects are GameObjects, so they appear in Hierarchy, Inspector and Scene View. Stage and UI add gizmos, picking and layout handles through viewport contributors; no second viewport exists.
- **Game View and Play Mode.** The host Game View shows the composed stage and interface. Play Mode runs the real game.
- **Story workspace.** The story asset opens in an asset editor with script cards, narrative map, variables, localization review and debugger. Edits go through the host asset command pipeline and History.
- **Command-line parity.** Each plugin publishes a catalog text query. Story edits are asset commands, and scene edits are host scene and inspector actions, so pointer and command-line authoring share one path.

## 7. Coexistence with other plugins

- A visual-novel scene is an ordinary Scene with a director object and ordinary GameObjects. The director owns story state, variables and saves; scene objects still belong to the Scene.
- Other GameSystems (battle, exploration) can live in the same Scene. The suite does not claim the scene, camera or input exclusively.
- Child plugins are unaware of the visual novel: another game can install only Stage or only UI.

## 8. Plugin layout

```text
Plugins/<Name>/
├── Settings.Project.inno   Project identity
├── README.md               Responsibility, API and boundaries
└── Assets/
    ├── Runtime/            Components, GameSystems and data; Authoring annotations also live here
    └── Editor/             Panels, viewport contributors, gizmos, inspectors, importers, authoring queries
```

Editor sources use the `.editor.cs` suffix and tests use `.test.cs`, which the engine assigns to the plugin's Editor and test assemblies.

## 9. Engine gaps

These are general engine capabilities. They are recorded here rather than worked around.

| Gap | Effect | What the suite does |
| --- | --- | --- |
| Script-defined asset types cannot be referenced from serialized scene properties (mismatched stable type identity) | A scene cannot hold a direct reference to a story asset | `NovelDirector.storyPath` names the story by project path and loads it at start |
| A script-defined class nested in a serialized save needs an explicit converter | The narrative snapshot cannot be a typed field of the save | The snapshot is stored as encoded bytes |
| Editor Play Mode storage is transient | Saves do not survive leaving Play Mode in the Editor | Documented; exported games use persistent storage |
| Plugin packages carry source and assets only, no prebuilt native libraries | A native FFmpeg decoder cannot ship in a package | Stage video plays frame sheets; native video decoding is unsupported |
| Window mode switching, IME input, gamepad input, clipboard | Settings screen, text entry, navigation | Pointer and keyboard are supported; the rest is not implemented |
