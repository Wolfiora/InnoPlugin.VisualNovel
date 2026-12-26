#!/usr/bin/env bash
# Exports every plugin in dependency order with the engine plugin exporter.
# Usage: Tools/build-plugins.sh [--engine <InnoEngine checkout>] [--tools-target <target>] [--install]
set -euo pipefail

repo="$(cd "$(dirname "$0")/.." && pwd)"
engine="$repo/../InnoEngine"
tools_target="macos-arm64"
install=false
while [ $# -gt 0 ]; do
    case "$1" in
        --engine) engine="$2"; shift 2 ;;
        --tools-target) tools_target="$2"; shift 2 ;;
        --install) install=true; shift ;;
        *) echo "Unknown argument '$1'." >&2; exit 2 ;;
    esac
done

artifacts="$repo/Artifacts"
children=(narrative stage ui)
mkdir -p "$artifacts"

export_plugin() {
    local name="$1"
    shift
    local id
    id="$(echo "$name" | tr '[:upper:]' '[:lower:]')"
    dotnet run --project "$engine/entry/InnoEngine.Build" -- \
        plugin \
        --tools-target "$tools_target" \
        --project "$repo/Plugins/$name" \
        --output "$artifacts/$id.iplugin" \
        --display-name "$name" \
        "$@"
}

export_plugin InnoPlugin.VisualNovel.Narrative
export_plugin InnoPlugin.VisualNovel.Stage
export_plugin InnoPlugin.VisualNovel.UI

# The umbrella compiles against its dependencies, so they are installed into its project first.
installed="$repo/Plugins/InnoPlugin.VisualNovel/Plugins"
rm -rf "$installed"
mkdir -p "$installed"
dependencies=""
for child in "${children[@]}"; do
    cp "$artifacts/innoplugin.visualnovel.$child.iplugin" "$installed/"
    dependencies="${dependencies:+$dependencies,}innoplugin.visualnovel.$child"
done
export_plugin InnoPlugin.VisualNovel --dependencies "$dependencies"

if [ "$install" = true ]; then
    mkdir -p "$repo/Sandbox/Plugins"
    cp "$artifacts"/*.iplugin "$repo/Sandbox/Plugins/"
fi
