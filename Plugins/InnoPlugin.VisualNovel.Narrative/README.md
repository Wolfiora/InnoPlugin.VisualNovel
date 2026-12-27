# InnoPlugin.VisualNovel.Narrative

A presentation-free narrative engine: a readable script language, a compiler with structured diagnostics, typed variables, a deterministic headless executor, localization and voice binding. It knows nothing about sprites, UI or rendering, so it can also drive RPG dialogue or quest text on its own.

| Item | Value |
| --- | --- |
| pluginId | `innoplugin.visualnovel.narrative` |
| displayName | `InnoPlugin.VisualNovel.Narrative` |
| Dependencies | None |
| Script namespace | `InnoPlugin.VisualNovel.Narrative` (Editor: `InnoPlugin.VisualNovel.Narrative.Editor`) |

## Layout

```text
Assets/
├── Runtime/
│   ├── Values/        NarrativeValue, variables, scopes, variable store
│   ├── Script/        lexer, parser, compiler, expressions, program model, text tags
│   ├── Commands/      registry of extension commands with typed parameters
│   ├── Execution/     executor, requests, presenter interface, backlog, snapshot
│   ├── Localization/  locale tables, voice bindings, completion statistics
│   ├── Validation/    project validation and reachability
│   ├── Debugging/     debugger model: trace, call stack, watch
│   ├── Authoring/     highlighting, completion, narrative graph, reports, line editing
│   ├── Assets/        NarrativeStoryAsset
│   └── Samples/       the starter story used by new assets and tests
└── Editor/
    ├── Assets/        importer, creation template, story editor page and CLI commands
    ├── Authoring/     story panel and script language declarations
    ├── Presentation/  page builder shared by the story editor tabs
    └── Tests/         EditorTest and PlayTest coverage
```

## Script language

```text
# Comment
character Makoto "Makoto" color #ff80a0      # declare a speaker with a display name and color
define affection = 0                          # save-scoped variable (stored in each save)
persistent cleared = false                    # persistent variable (shared by all saves)
$ affection = 0                               # assignment; declares a save variable on first use

scene school_gate with crossfade duration 1
play music bgm/after_school.mp3 volume 70% loop fadein 1
"Narration line."
show Makoto smile
Makoto "Dialogue with [color=#ff4060]inline tags[/color] and {affection} interpolation."
menu "Prompt":
    "First choice" default:
        $ affection += 2
    "Second choice" if affection > 0:
        jump elsewhere
if affection >= 3:
    call good_ending
elif affection > 0:
    "..."
else:
    call normal_ending
wait 0.5
hide Makoto
stop music fadeout 1
return

label good_ending:
    "A label ends at the next label; falling off its end returns to the caller."

@shake strength=(affection * 2) axis="x"      # extension command, see below
```

- Blocks are indented by four spaces and opened by a trailing colon.
- A dialogue, narration, menu prompt or choice may end with `id my_line` to pin its line ID. Otherwise the ID is derived from the label and the text, so it is stable when other lines move.
- Expressions support numbers, text, `true`/`false`, `+ - * / %`, comparisons, `and`/`or`/`not`, parentheses, `seen("line_id")` and `random(min, max)` (deterministic from the executor seed).
- Extension arguments are `name=value`; a value is a literal, a variable name, or a parenthesized expression.

## Runtime API for the umbrella plugin

```csharp
using InnoPlugin.VisualNovel.Narrative;

// 1. Register commands owned by other plugins (once, before compiling).
NarrativeCommandRegistry.shared.Register(
    new NarrativeCommandDefinition(
        "shake",
        "Shake Screen",
        "Shakes the screen.",
        false, // true makes the executor wait for Advance()
        new NarrativeCommandParameter("strength", NarrativeValueKind.Number, true)
    )
);

// 2. Create an executor from a story asset, or from text.
NarrativeExecutor executor = storyAsset.CreateExecutor();
// NarrativeProgram program = NarrativeCompiler.Compile(source);
// var executor = new NarrativeExecutor(program, localization, registry);

// 3. Receive neutral presentation requests.
executor.presenter = myPresenter;             // INarrativePresenter.Present(executor, request)
executor.requested += request => { };         // or the event

// 4. Drive it.
NarrativeRequest? request = executor.Start(); // runs to the first blocking request
request = executor.Advance();                 // after Dialogue, Wait or a blocking Extension
request = executor.Choose(index);             // after Menu; ChooseDefault() picks the default choice
executor.Rollback();                          // back to the previous blocking request
executor.locale = "ja";                       // re-emits the pending request translated

// 5. Save and load.
NarrativeSnapshot snapshot = executor.CaptureSnapshot();   // ISerializable through SerializableProperty
executor.Restore(snapshot);                                // emits Restore, stage requests, then the pending request
NarrativeVariableValue[] persistent = executor.CapturePersistent();
string[] seen = executor.CaptureSeen();
```

| Type | Role |
| --- | --- |
| `NarrativeStoryAsset` | `.vnstory` asset: `title`, `sourceLocale`, `chapters`, `locales`, `voices`; `Compile()`, `CreateLocalization()`, `CreateExecutor()` |
| `NarrativeCompiler` | `Compile(source)` or `Compile(chapters)` to a `NarrativeProgram` |
| `NarrativeProgram` | `chapters`, `fragments`, `instructions`, `variables`, `characters`, `lines`, `diagnostics`, `hasErrors`, `hash`, `FindLabel`, `FindCharacter` |
| `NarrativeDiagnostic` | `severity`, `code`, `message`, `chapter`, `line`, `column`, `length` |
| `NarrativeExecutor` | `Start`, `Step`, `Advance`, `Choose`, `ChooseDefault`, `Rollback`, `CaptureSnapshot`, `Restore`; `state`, `pending`, `currentInstruction`, `callStack`, `backlog`, `stage`, `variables`, `locale`, `voiceLocale`; events `requested`, `stepping` |
| `NarrativeRequest` | `kind` (`Dialogue`, `Menu`, `Scene`, `Show`, `Hide`, `PlayAudio`, `StopAudio`, `Wait`, `Extension`, `Restore`, `End`), `lineID`, `speaker`, `speakerName`, `speakerColor`, `text`, `runs` (parsed inline tags), `voice`, `isSeen`, `target`, `variant`, `parameters`, `choices`, `isBlocking`, `GetNumber`, `GetText`, `GetFlag` |
| `INarrativePresenter` | The single interface a presentation layer implements |
| `NarrativeVariableStore` | `Get`, `Set`, `Capture(scope)`, `Restore(scope, values)`, event `changed` |
| `NarrativeLocalization` | `SetTranslation`, `Translate`, `SetVoice`, `ResolveVoice`, `GetStatistics(program, locale)` |
| `NarrativeCommandRegistry` | `shared`, `Register`, `Unregister`, `Find` |
| `NarrativeValidator` | `Validate(program, assetExists)`: compiler diagnostics plus undeclared characters, missing assets, unreachable code, unused variables |
| `NarrativeDebugger` | Attach to an executor: `trace`, `changes`, `currentInstruction`, `DescribeCallStack`, `Watch`, `Describe` |
| `NarrativeGraph` | `BuildLabels(program, chapter)`, `BuildChapters(program)`: nodes and jump/call/choice edges with a layered layout |
| `NarrativeScriptAnalysis` | `Highlight`, `Complete`, `GetOffset` |
| `NarrativeScriptEditing` | `InsertLine`, `ReplaceLine`, `DeleteLine`, `MoveLine`, `ReplaceToken` |
| `NarrativeReport` | Text reports used by the CLI commands, and `Play(executor, choices)` |

The executor keeps the current scene, shown characters and looping audio in `stage`, so a presenter can rebuild the picture after `Restore` without replaying the story.

## Editor

Create a story with **Create > Visual Novel > Story**. Selecting the `.vnstory` asset opens the story page, which has five tabs:

| Tab | Content |
| --- | --- |
| Script | Chapter picker, the script as command cards with line numbers, indentation and problem markers, a parameter drawer for the selected command, and insert/move/delete |
| Map | Narrative map: chapters of the story, or labels with jump, call and choice edges; unreachable nodes are marked; **Open in Script** navigates to the label |
| Variables | Name, type, scope, default and reference counts; scope and default are editable |
| Localization | Source and translation side by side with a completion bar; translation and voice clip per line |
| Debugger | Runs the story in the Editor: restart, advance, step, rollback, choices, current instruction, call stack, watch, trace |

Edits are returned to the host as asset replacements, so Undo/Redo and Save are the Workbench's own.

### Editor CLI

The same operations are asset commands of the story asset (`IAssetCommandProvider`), which is the path for the Editor CLI and AI tools:

| Command | Parameters | Result |
| --- | --- | --- |
| `get-script` | `chapter` | Script text |
| `set-script` | `chapter`, `source` | Replaces the chapter; prints diagnostics |
| `add-chapter` / `remove-chapter` / `rename-chapter` | `name`, `source` / `chapter` / `chapter`, `name` | Edits the chapter list |
| `insert-line` / `replace-line` / `delete-line` | `chapter`, `line`, `text` | Line edits that keep indentation and blocks |
| `compile` | | Compiler diagnostics with chapter, line, column |
| `validate` | | Compiler diagnostics plus project validation |
| `outline` | | Chapters and labels |
| `graph` | `scope` (`chapters` or empty), `chapter` | Narrative map as nodes and edges |
| `variables` | | Type, scope, default, references |
| `complete` | `chapter`, `line`, `column` | Completion proposals |
| `highlight` | `chapter` | Highlight spans |
| `localization` | `locale` | Source, translation, completion |
| `set-translation` | `locale`, `line`, `text` | Sets one translation |
| `set-voice` | `line`, `locale`, `clip` | Binds a voice clip |
| `run` | `choices`, `locale` | Headless transcript |
| `debug` | `choices`, `requests` | Debugger state at the n-th blocking request |

## Tests

`Assets/Editor/Tests/NarrativeStoryTests.test.cs` covers: clean compilation of the sample story, all four choice routes (scores 4 and 3 reach the good ending, 1 and 0 the normal ending), snapshot restore in the middle of a menu with rollback, runtime locale switching with statistics, diagnostics and extension commands, and the executor under Play Mode.

## Engine gaps

- Plugin scripts cannot declare Editor panels or actions, and cannot register a text document type for the built-in code editor. The script is therefore edited as cards on the asset page; `NarrativeScriptLanguage` supplies highlighting, diagnostics, completion and outline to the host wherever it accepts an authoring language.
- The generic Graph editor is not exposed to plugin scripts; the narrative map is drawn with the asset page canvas.
- The `Visual Novel Story` panel (`Window > Visual Novel Story`) opens, but the host does not bind it to a story selected in the File panel; it shows its hint only. Selecting the story shows the same page in the Inspector, which is the working surface today. Binding through a scene object that references the story is untested here.

## Verification

Checked against engine `master` on macOS (arm64):

| Check | How | Result |
| --- | --- | --- |
| Script compilation | `scripting/diagnostics` in the plugin project and in a host project with the exported package installed | 0 diagnostics |
| Tests | `test/run` with filter `Narrative`, in both projects | 6 of 6 passed |
| Package export | `InnoEngine.Build plugin --tools-target macos-arm64` | `.iplugin` written |
| Host project | Created a story from `Visual Novel/Story`, then `assets/invoke` `validate` and `run` for the four routes | scores 4 and 3 reach the good ending, 1 and 0 the normal ending |
| CLI commands | All 20 story commands through `assets/commands` and `assets/invoke` | succeeded; edits appear in `editor/history` |
| Editor GUI | Inspector page: all five tabs, command drawer edit, translation edit, debugger advance and choice, toolbar Undo, Cmd+S | worked as expected |

Not verified: the `NarrativeScriptLanguage` adapter inside a host text document; multi-chapter stories in the GUI; Play Mode binding of the debugger model (owned by the umbrella plugin). The plugin has no Scene View or Game View output by design.
