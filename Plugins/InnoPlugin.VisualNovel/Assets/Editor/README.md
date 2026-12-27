# Editor

Editor extensions of `InnoPlugin.VisualNovel`: the workflow panel and the catalog query. They compile for the Editor only.

- Files use the `.editor.cs` suffix, which assigns them to the plugin's Editor assembly.
- Namespaces start with `InnoPlugin.VisualNovel.Editor`.
- The host owns Scene View and Game View; nothing here duplicates a viewport.
