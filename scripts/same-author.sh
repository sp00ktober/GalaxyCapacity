#!/usr/bin/env bash
# Prints "same" when the last commit here has the author name and email of FarSails' last commit, else "differs".
set -euo pipefail
cd "$(dirname "$0")/.."
here="$(git log -1 --format='%an|%ae')"
other="$(git -C ../farsails log -1 --format='%an|%ae')"
if [[ "$here" == "$other" ]]; then echo same; else echo differs; fi
