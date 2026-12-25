#!/usr/bin/env bash
# Stage just the offline replay. Never create an archive or publish to a feed.
set -euo pipefail
cd "$(dirname "$0")/.."
printf '%s\n' 'REPLAY ONLY. Unsigned win-x64 build for local verification.'
mkdir -p dev/.local
stage=$(mktemp -d "$PWD/dev/.local/m11-release.XXXXXXXX")
trap 'rm -r -- "$stage"' EXIT

./dev/mac publish src/Sidebar.Desktop/Sidebar.Desktop.csproj \
  -c Release -r win-x64 --self-contained true --disable-build-servers \
  -p:EnableWindowsTargeting=true -warnaserror -o "$stage/publish"

python3 dev/inspect-replay.py "$stage/publish" "$stage"
for report in file-list.txt checksums.sha256 license-inventory.txt; do
  mv "$stage/$report" "dev/.local/m11-$report"
done
printf '%s\n' 'Rehearsal passed. Reports are in dev/.local/m11-*. The temporary binaries will be removed.'
