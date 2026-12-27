# InnoPlugin.VisualNovel

A visual novel authoring and runtime suite for InnoEngine. The repository holds four source plugins. Most projects install only the umbrella plugin `InnoPlugin.VisualNovel`, whose package embeds the other three.

## Plugins

| Plugin | pluginId | Depends on | Responsibility |
| --- | --- | --- | --- |
| [InnoPlugin.VisualNovel](Plugins/InnoPlugin.VisualNovel/README.md) | `innoplugin.visualnovel` | Narrative, Stage, UI | The director: plays a story on the stage and the interface, with audio, title, save and load |
| [InnoPlugin.VisualNovel.Narrative](Plugins/InnoPlugin.VisualNovel.Narrative/README.md) | `innoplugin.visualnovel.narrative` | None | Script language, compiler, headless executor, variables, localization, story workspace and debugger |
| [InnoPlugin.VisualNovel.Stage](Plugins/InnoPlugin.VisualNovel.Stage/README.md) | `innoplugin.visualnovel.stage` | None | Layered 2D stage with its own rendering: backgrounds, characters, transitions, camera, gizmos |
| [InnoPlugin.VisualNovel.UI](Plugins/InnoPlugin.VisualNovel.UI/README.md) | `innoplugin.visualnovel.ui` | None | In-game interface: dialogue, choices, title, save/load, backlog, settings, gallery, themes |

Narrative, Stage and UI do not know each other and can each be used alone. No plugin depends on Rendering2D, Canvas or any other feature plugin.

## Quick start

The step-by-step guide with screenshots is [Getting started](Documentation/GettingStarted.md).

1. Build the packages (see [Development](Documentation/Development.md)) and copy `innoplugin.visualnovel.iplugin` into your project's `Plugins/` folder.
2. Right-click in the File panel, choose **Visual Novel > Story**, and write the script in the story workspace.
3. Add a GameObject with a **Novel Director** and set **Story Path** to the story.
4. Add child GameObjects with **Novel Background**, **Novel Actor**, **Novel Portrait** and **Novel Sound** to name the textures, characters and clips the script refers to.
5. Arrange the stage in the Scene View, preview it in the Game View, and enter Play Mode to play.

A script looks like this:

```text
character Shu "Shu" color #7fd4c1
$ affection = 0

scene classroom with crossfade duration 1
play music paper_room volume 70% loop fadein 1
show Shu neutral at center with fade
Shu "You are still here? I thought everyone had gone home."
menu "What do you say?":
    "Let me help you fold them":
        $ affection += 2
    "A thousand? That sounds impossible":
        $ affection -= 1
```

The sample game "Paper Stars" in [Sandbox](Sandbox/README.md) uses every part of the suite.

## Command-line and AI use

Every authoring step is reachable through the Editor's action and query catalog, so an attached command-line client or AI agent can build a game without the pointer. Start with these queries:

| Query | Content |
| --- | --- |
| `visual-novel/catalog` | Director and library component type IDs, director script commands, authoring steps |
| `visual-novel-stage/catalog` | Stage component type IDs, transitions, anchors, character asset commands |
| `visual-novel-ui/catalog` | UI component type IDs, screens and themes |

Story assets are edited with the host `assets/commands` and `assets/invoke` contracts; scene objects with the host scene and inspector actions.

## Repository layout

```text
InnoPlugin.VisualNovel/
├── Plugins/                       One independent Inno source plugin project per folder
│   └── InnoPlugin.VisualNovel.X/
│       ├── Settings.Project.inno  Project identity (projectId = pluginId), engine-generated
│       ├── README.md              Responsibility, API and boundaries
│       └── Assets/                The only content root; packaged as-is into the .iplugin
│           ├── Runtime/           Compiled for game and Editor
│           └── Editor/            Compiled for the Editor only
├── Sandbox/                       Development host project and the Paper Stars sample game
├── Documentation/
│   ├── Architecture.md            Layers, dependency direction and engine gaps
│   ├── Development.md             Build, install and verification workflow
│   └── Verification.md            What has been verified, what has not, and what is unsupported
├── Tools/
│   ├── Plugins.psd1               Plugin list and dependencies (single declaration)
│   ├── Build-Plugins.ps1          Exports every plugin in dependency order (PowerShell 7)
│   └── build-plugins.sh           The same for bash on macOS
└── global.json                    The .NET SDK used by the engine
```

## License

[Apache-2.0](LICENSE)
