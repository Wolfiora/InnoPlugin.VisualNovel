# Runtime

Runtime code of `InnoPlugin.VisualNovel`. It compiles for both the game and the Editor and uses only the Runtime and Authoring scopes of the script API.

- Namespaces start with `InnoPlugin.VisualNovel`.
- Authoring annotations (inspector names, tooltips, serialization hints) are written here; the player build erases them.
- Never reference this plugin's or another plugin's Editor assembly.
