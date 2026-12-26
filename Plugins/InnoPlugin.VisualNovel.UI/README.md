# InnoPlugin.VisualNovel.UI

A general, themeable in-game UI kit for InnoEngine: widgets, layout, rich text and ready-made visual novel screens.
It knows nothing about stories or stages; the umbrella plugin fills it with data and listens to its events.

| Item | Value |
| --- | --- |
| pluginId | `innoplugin.visualnovel.ui` |
| Dependencies | None (no Rendering2D, no Canvas plugin, no sibling plugin) |
| Namespace | `InnoPlugin.VisualNovel.UI` |
| Reference layout | 1920 x 1080, scaled to the output and anchored on other aspect ratios |

It is built on the engine UI service (`Inno.UI.IUIService` documents), `Input` and Core Events. One `UICanvas`
renders its child GameObjects through its own render pipeline (`innoplugin.visualnovel.ui.pipeline`).

## Layout

```text
Assets/
├── Runtime/
│   ├── Core/       UICanvas, UIElement, markup builder, events, color codes
│   ├── Theme/      UITheme asset and the built-in Midnight and Sakura palettes
│   ├── Text/       UIRichText, UITypewriter
│   ├── Widgets/    UIPanel, UIImage, UILabel, UIButton, UIToggle, UISlider, UIList
│   ├── Screens/    UIScreen and the ten preset screens
│   └── Rendering/  UIRenderPipeline, UIRenderModel
├── Editor/         Inspectors, theme asset editor, Scene View contributor, gizmos, CLI query, tests
├── Prefabs/        One prefab per widget and preset screen, plus UI Canvas
└── Samples/        UI Showcase scene and driver script, a sample theme asset
```

## Runtime API

Scene structure: a GameObject with `UICanvas`; every child GameObject with a `UIElement` component is one element.
Hierarchy order is draw order. An element's center is its Transform position plus `offset`, in reference pixels
with Y up, relative to its parent; `size`, `horizontalAnchor` and `verticalAnchor` complete the layout.

```csharp
UICanvas canvas = gameObject.GetComponent<UICanvas>()!;
DialogueBox dialogue = canvas.Find<DialogueBox>()!;
ChoiceMenu choices = canvas.Find<ChoiceMenu>()!;

dialogue.Present("Airi", "The rain [b]stopped[/b] at [color=#7DB8FF]dawn[/color].");
using IDisposable advance = canvas.Listen<UIDialogueAdvanceEvent>(_ => choices.Show(["Stay", "Leave"], "What now?"));
using IDisposable picked = canvas.Listen<UIItemSelectedEvent>(e => Log.Info($"{e.index}: {e.label}"));
```

To build from code, add a child GameObject under the canvas object and `AddComponent<T>()` the element type.

| Type | Members the umbrella plugin drives |
| --- | --- |
| `UICanvas` | `builtInTheme`, `theme`, `activeTheme`, `Listen<TEvent>(handler)`, `Find<T>()`, `Push(screen)`, `Pop(screen)`, `SetFlag(name, value)`, `GetFlag(name)`, `RegisterImage(key, width, height, rgba)`, `HasImage(key)`, `Refresh()`, `focusedElement`, `keyboardNavigation` |
| `UIElement` | `size`, `offset`, `horizontalAnchor`, `verticalAnchor`, `visible`, `visibleWhen` (flag name set with `UICanvas.SetFlag`) |
| `UIScreen` | `Open()`, `Close()`; announces `UIVisibilityEvent` and a close `UIActionEvent` |
| `DialogueBox` | `Present(speaker, richText)`, `Skip()`, `Advance()`, avatar image key, typewriter speed, quick menu (`quick.auto`, `quick.skip`, `quick.log`, `quick.save`, `quick.load`, `quick.settings`, `quick.hide` as `UIActionEvent.actionID`) |
| `ChoiceMenu` | `Show(options, prompt)`, `Select(index)` -> `UIItemSelectedEvent` |
| `TitleScreen` | title, subtitle, footer, command list -> `UIActionEvent` |
| `SaveLoadScreen` | `SetSlots(IReadOnlyList<UISaveSlot?>)` (title, chapter, date, image key), paging -> `UIItemSelectedEvent` |
| `BacklogScreen` | `SetEntries(IReadOnlyList<UIBacklogEntry>)` |
| `SettingsScreen` | `GetValue(key)`, `SetValue(key, value)` with `TEXT_SPEED`, `AUTO_SPEED`, `MASTER_VOLUME`, `MUSIC_VOLUME`, `SOUND_VOLUME`, `VOICE_VOLUME`, `FULLSCREEN` -> `UIValueChangedEvent` |
| `GalleryScreen` | `SetItems(IReadOnlyList<UIGalleryItem>)` (title, unlocked, image key) -> `UIItemSelectedEvent` |
| `ConfirmDialog` | `Ask(message, context)`, `Answer(confirmed)` -> `UIConfirmEvent` |
| `ToastNotification` | `Notify(message)` |
| `LoadingScreen` | `message`, `progress` |
| `UITypewriter`, `UIRichText` | Standalone reveal timing (`Begin`, `Advance(deltaTime)`, `Skip`) and tag parsing |

Rich text tags: `[b]`, `[i]`, `[color=#RRGGBB]`, `[size=N]`, `[ruby=reading]`. The typewriter reveals at a
configurable speed, pauses after punctuation and skips to the end on the first confirm; the second confirm advances.

Events are Core Events derived from `UIKitEvent` (`source` is the element), announced on the canvas:
`UIActionEvent`, `UIValueChangedEvent`, `UIItemSelectedEvent`, `UIDialogueAdvanceEvent`, `UITextRevealedEvent`,
`UIConfirmEvent`, `UIVisibilityEvent` and `UISoundEvent` (cue plus the theme's `AudioClipAsset`; the kit does not
play audio itself, the listener does).

Input: pointer hover, press and click; keyboard focus with arrow keys or Tab, Enter or Space to confirm, Escape to
close. The engine input service exposes no gamepad, so there is no gamepad navigation.

Themes: `UITheme` is a serialized asset (`.iuitheme`) with colors, font families, sizes, spacing, corner radius and
sound clips. `UICanvas.builtInTheme` selects `Midnight` or `Sakura`; assigning `UICanvas.theme` overrides it. Changing
either restyles every screen on the canvas at once.

## Editor

- Inspector: every component uses one Unity-style page (`UIComponentInspector`) with sections, anchor preset choice,
  enum choices, sliders for ranged values, asset pickers and `#RRGGBBAA` color fields.
- Theme asset: Assets > Create > Visual Novel > UI Theme; its Inspector edits every theme value and can copy a
  built-in palette. Changes use the host Apply / Revert and Workbench Save.
- Scene View (mode "UI"): reference frame, safe-area corners, element outlines, selection handles, move arrows and
  anchor arrows. Click selects the smallest element under the pointer. With an element selected, the tool menu offers
  "Move UI Element" (drag anywhere) and "Resize UI Element" (drag one of the eight handles). Each drag is one History
  step. The Game View only previews.
- Create: drag a prefab from `Assets/Prefabs` under a UI Canvas, or use `scene/instantiate-prefab-asset`.
- Enum, color and list values are also serialized as text (`horizontalAnchorName`, `builtInThemeName`,
  `backgroundHex`, ...), so they can be edited with the standard `scene/set-properties` action.

Command line (all standard Editor actions; discover contracts with `describe`):

| Goal | Action or query |
| --- | --- |
| List component types, themes, anchors | query `visual-novel-ui/catalog` |
| Add a preset | `scene/instantiate-prefab-asset` on a prefab, or `scene/create-game-object` + `inspector/add-component` |
| Edit any property, theme, anchor | `scene/properties`, `scene/set-properties` |
| Create a theme asset | `assets/create-asset` with template `innoplugin.visualnovel.ui.theme` |
| Preview | `play-mode/enter`, `runtime/input`, `ui/elements`, `preview/capture` |

## Verification

Done on macOS against InnoEngine master, in the Editor opened on this plugin project:

- Scripts compile with no errors (one `INNO2002` file-name warning for the test probe).
- `test/run`: 8 of 8 pass (typewriter speed, punctuation pause, skip, rich text layout, dialogue reveal then
  advance, choice by keyboard, choice by pointer through PlayTest input, theme swap).
- Plugin exports to `.iplugin` with `InnoEngine.Build plugin`.
- Play Mode in the Game View: all ten screens in the showcase with both themes, driven by `runtime/input`.
- Editor GUI: Inspector pages for the canvas, screens and theme asset; Scene View picking, Move and Resize drags
  with the mouse, and `editor/undo` restoring both; prefab instantiate and undo.

## Not done or not verified

- Nine-slice frame textures in themes; frames are drawn from colors, borders and radius only.
- Gamepad navigation (no engine input for it).
- Assigning a `UITheme` asset to a canvas was not verified end to end (the picker is shown; asset references are
  not listed by `scene/properties`).
- Exported player output was not run; only Editor Play Mode and Scene View were verified.
- There is no menu command that creates presets; prefabs are the creation path.
- Event bindings are code subscriptions through `UICanvas.Listen`; there is no serialized binding editor.
- The Scene View has no snapping or multi-selection editing; Move and Resize are chosen from the tool menu.
- The Sakura title screen band shows a grey tint in its gradient.
- `UIKitProbe` lives in `UIKit.test.cs`, which causes the `INNO2002` warning.
