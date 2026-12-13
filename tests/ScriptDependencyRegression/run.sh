#!/usr/bin/env bash
set -euo pipefail
script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
sandbox="$(mktemp -d -t skua-dependency-test-XXXXXXXX)"
trap 'rm -rf -- "$sandbox"' EXIT
export XDG_CONFIG_HOME="$sandbox"
dotnet_bin="${DOTNET_ROOT:-$HOME/.dotnet}/dotnet"
if [[ ! -x "$dotnet_bin" ]]; then
    dotnet_bin="$(command -v dotnet)"
fi
"$dotnet_bin" run --project "$script_dir/ScriptDependencyRegression.csproj" --no-launch-profile -p:BuildInParallel=false "$@"
