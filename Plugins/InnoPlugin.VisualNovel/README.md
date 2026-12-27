# InnoPlugin.VisualNovel

The umbrella plugin. It composes Narrative, Stage and UI into a complete visual novel runtime and is the only package most projects install.

| Item | Value |
| --- | --- |
| pluginId | `innoplugin.visualnovel` |
| displayName | `InnoPlugin.VisualNovel` |
| Dependencies | `innoplugin.visualnovel.narrative`, `innoplugin.visualnovel.stage`, `innoplugin.visualnovel.ui` |
| Runtime namespace | `InnoPlugin.VisualNovel` |
| Editor namespace | `InnoPlugin.VisualNovel.Editor` |

## Components

| Component | Purpose |
| --- | --- |
| `NovelDirector` | Plays a story: runs the executor, presents requests on the stage and interface, owns audio, title flow, auto and skip modes, rollback, save and load |
| `NovelBackground` | Names a texture for `scene <name>` |
| `NovelActor` | Names a character for `show <name>` and dialogue; holds display name and default expression |
| `NovelPortrait` | Names one expression texture of the parent actor |
| `NovelSound` | Names an audio clip for `play music|ambience|sound|voice <name>` |

A library component without a script name uses its GameObject's name.

## NovelDirector

| Property | Purpose |
| --- | --- |
| Story Path | Project path of the story asset |
| Start Label | Label to start from; empty starts at the top |
| Play On Start | Starts when the scene starts |
| Show Title Screen | Shows the title screen before the story |
| Title, Subtitle, Title Background, Title Music | Title screen content |

| Method | Purpose |
| --- | --- |
| `ShowTitle()`, `StartStory(label)` | Title and story entry |
| `Advance()`, `Choose(index)`, `Rollback()` | Story control |
| `Save(slot)`, `Load(slot)` | Twelve save slots through host storage |
| `autoMode`, `skipMode` | Reading modes |
| `phase`, `executor`, `audio`, `profile` | State for other scripts |

## Script commands

The director adds these commands to the narrative language:

```text
@shake strength=0.25 duration=0.4
@zoom scale=1.15 duration=0.8
@camera_reset duration=0.6
@notify text="Saved"
```

## Editor

- **Visual Novel** panel: the authoring steps in order.
- `visual-novel/catalog` query: component type IDs, script commands and steps for command-line clients.

## Not owned here

- The general narrative language and executor (Narrative), 2D stage rendering (Stage) and interface widgets (UI).
- Scene View, Game View, Inspector, Hierarchy, Undo, the asset database and serialization: all belong to the host.

## Layout

```text
Assets/
├── Runtime/
│   ├── NovelDirector*.cs   Lifecycle, presentation of requests, interface wiring
│   ├── Library/            Name library components
│   ├── Audio/              Channel mixer with fades
│   └── Saving/             Save, profile and storage
└── Editor/                 Workflow panel and catalog query
```
