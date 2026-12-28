#!/bin/sh
# Pictures of the game's UI without Unity. See README.md.
repo=$(cd "$(dirname "$0")/../.." && pwd)
log=$(dotnet build "$repo/tools/UiPreview" -c Release -v q -nologo -clp:NoSummary 2>&1) || { echo "$log" | grep -E 'error' | sort -u; exit 2; }
exec dotnet "$repo/tools/UiPreview/bin/Release/net8.0/UiPreview.dll" --repo "$repo" "$@"
