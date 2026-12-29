#!/usr/bin/env bash
# Runs every CoreCheck group in parallel (same checks as "dotnet run --project tools/CoreCheck", about 4x faster).
# Usage: tools/check-fast.sh            all groups
#        tools/check-fast.sh CheckMode  only the groups named
set -euo pipefail
cd "$(dirname "$0")/.."
out="$(mktemp -d)"
trap 'rm -rf "$out"' EXIT
dotnet build -c Release --nologo -v q tools/CoreCheck >"$out/build.log" 2>&1 || { cat "$out/build.log"; exit 1; }
dll=tools/CoreCheck/bin/Release/net8.0/CoreCheck.dll
if [ $# -gt 0 ]; then groups="$*"; else
  groups="$(sed -n '/static int Main/,/failed\."); *$/p' tools/CoreCheck/Program.cs | grep -oE '^ +(Check|Run)[A-Za-z0-9]+\(\);' | tr -d ' ();')"
fi
echo "$groups" | tr ' ' '\n' | xargs -P "$(nproc)" -I{} sh -c "dotnet $dll {} > $out/{}.txt 2>&1 || true"
grep -h '^FAIL' "$out"/*.txt || true
for g in $groups; do grep -q '^Result:' "$out/$g.txt" || { echo "CRASHED: $g"; tail -5 "$out/$g.txt"; }; done
grep -h '^Result:' "$out"/*.txt | awk '{p+=$2; f+=$4} END {print "Total: " p " passed, " f " failed"; exit (f>0)}'
