# InnoPlugin.VisualNovel working rules

- This repository is a suite of `InnoPlugin.VisualNovel.*` plugins, not a single plugin. Each plugin is an independent Inno source project under `Plugins/<Name>/` and exports on its own.
- Stay a pure plugin: never modify InnoEngine source and never depend on Rendering2D, Canvas or any other feature plugin. General capabilities the engine lacks are recorded under "Engine gaps" in `Documentation/Architecture.md` instead of being worked around here.
- Everything lives on the native Scene → GameObject → component / GameSystem model. The host owns Scene View, Game View, Inspector, History, Assets and Serialization; plugins join only through formal extension points.
- Dependencies point only downward along the graph in `Documentation/Architecture.md`. When a plugin or dependency is added, update `Tools/Plugins.psd1`, that plugin's README and the architecture document together.
- Code format and C# conventions follow InnoEngine: the root `.editorconfig` and the engine's `.agents/rulebook/csharp-style`. Source comments, public XML, user interface text and documentation are English.
- `.inno`, `.imeta` and `.iasmdef` files are engine-generated. Produce them only through the Editor or engine tools; never write them by hand.
- Commits and pull requests are titled `type(scope): description`.
- Do not describe unverified work as complete. `Documentation/Verification.md` separates verified, unverified and unsupported behavior.
