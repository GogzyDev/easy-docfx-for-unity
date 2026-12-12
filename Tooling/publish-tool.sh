#!/usr/bin/env sh
# Builds EasyDocFX.Tool into the package's Tools~ folder, where the editor looks for it.
# Extra arguments go to "dotnet publish", e.g. ./publish-tool.sh -c Debug
set -eu

root="$(cd "$(dirname "$0")/.." && pwd)"
output="$root/Packages/com.gogzydev.easy-docfx/Tools~"

rm -rf "$output"
dotnet publish "$root/Tooling/EasyDocFX.Tool/EasyDocFX.Tool.csproj" -c Release --no-self-contained -o "$output" "$@"
