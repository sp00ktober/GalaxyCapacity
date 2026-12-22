#!/usr/bin/env bash
# The checks CI runs: every project without a warning (analyzers, code style, names), shell scripts, copied code, ASCII only.
# Arguments go to each `dotnet build`.
set -euo pipefail
cd "$(dirname "$0")/.."
# shellcheck source=scripts/env.sh
source scripts/env.sh
git ls-files '*.csproj' | while read -r project; do
  dotnet build "$project" -c Release -nologo -v q --no-incremental -warnaserror "$@" </dev/null
done
git ls-files '*.sh' | xargs shellcheck -x
npx --yes jscpd@5.4.4 .
if LC_ALL=C git grep -nI '[^ -~	]' -- ':!*.verified.txt' ':!LICENSE'; then
  echo "non-ASCII text above" >&2
  exit 1
fi
