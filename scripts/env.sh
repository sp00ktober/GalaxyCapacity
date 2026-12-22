# shellcheck shell=bash
# Sourced by the other scripts: GameDir (the installed game, for the tests) and TitanWorldsDist (the build to link against).
# Set them yourself, or this takes the game from the modding folder's scripts/env.sh when this repository sits in its mods/.
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
shared="$root/../../scripts/env.sh"
if [[ -z "${GameDir:-}" && -f "$shared" ]]; then
  # shellcheck disable=SC1090  # a file outside this repository
  source "$shared"
  export GameDir="$GAME_DIR"
fi
export TitanWorldsDist="${TitanWorldsDist:-$root/../TitanWorlds/dist/TitanWorlds}"
