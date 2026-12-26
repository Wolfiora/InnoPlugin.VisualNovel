# Editor

Editor extensions of `InnoPlugin.VisualNovel.Stage`: viewport contributors, the gizmo provider, component and asset editors and project settings pages. They compile only for the Editor.

- Files use the `.editor.cs` suffix so the engine places them in the plugin's default Editor assembly.
- Namespaces start with `InnoPlugin.VisualNovel.Stage.Editor`.
- The host owns Scene View and Game View; this folder only contributes to them.
