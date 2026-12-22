#!/usr/bin/env bash
# Builds the mod and packs it for Thunderstore into dist/package. The version is the plugin project's.
set -euo pipefail
cd "$(dirname "$0")/.."
# shellcheck source=scripts/env.sh
source scripts/env.sh
rm -rf dist/GalaxyCapacity
dotnet build src/GalaxyCapacity -c Release -nologo -v q "$@"
dotnet tool restore
dotnet tool run tcli build --package-version "$(dotnet msbuild src/GalaxyCapacity -getProperty:Version)"
