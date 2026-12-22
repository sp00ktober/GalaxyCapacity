#!/usr/bin/env bash
# Builds the mod (dist/GalaxyCapacity) and runs the tests, which need GameDir, the folder of an installed game.
# Titan Worlds must be built in ../TitanWorlds, or set TitanWorldsDist (or pass -p:TitanWorldsDist=<folder>).
set -euo pipefail
cd "$(dirname "$0")/.."
# shellcheck source=scripts/env.sh
source scripts/env.sh
dotnet build src/GalaxyCapacity -c Release -nologo -v q "$@"
dotnet test tests/GalaxyCapacity.Tests -c Release -nologo "$@"
