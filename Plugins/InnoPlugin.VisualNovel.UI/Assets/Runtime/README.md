# Runtime

Runtime code of `InnoPlugin.VisualNovel.UI`. Everything here ships in exported players.

- `Core/` canvas, element base, retained node tree, events.
- `Theme/` theme asset and built-in themes.
- `Text/` rich text parser and typewriter.
- `Widgets/` panel, image, label, button, toggle, slider, list.
- `Screens/` preset screens: dialogue box, choice menu, title, save/load, backlog, settings, gallery, confirm, toast, loading.
- `Documents/` the UI document, its stylesheet and the bundled fonts.

Runtime code never references Editor assemblies other than inspector annotations.
