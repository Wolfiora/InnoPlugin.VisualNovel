# Sandbox

The development host project of this repository and the home of the sample game. It is an ordinary InnoEngine project that installs the suite's `.iplugin` packages through `Plugins/`, and is used to exercise Scene View, Game View and Play Mode in the Editor.

- `Plugins/*.iplugin` is produced by `Tools/build-plugins.sh --install` (or `Tools/Build-Plugins.ps1 -Install`) and is not committed.
- `Assets/Demo/` is **Paper Stars**, a short branching story with two characters, four backgrounds, three music tracks, an affection variable, two choices and two endings.

## Play the sample

1. Build and install the plugins, then open `Sandbox/` in the InnoEngine Editor.
2. Open `Assets/Demo/Paper Stars.iscene` and enter Play Mode.
3. Use the pointer, or Up/Down and Enter, on the title screen and in choices. Enter or a click advances dialogue.

The scene and the story were authored through Editor actions; `Assets/Demo/Paper Stars.vnstory` opens in the story workspace.
