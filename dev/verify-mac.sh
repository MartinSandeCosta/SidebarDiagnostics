#!/usr/bin/env bash
# Verify the portable projects and cross-build without launching Windows binaries.
set -euo pipefail
cd "$(dirname "$0")/.."

for suite in Core Presentation; do
  ./dev/mac test "tests/Sidebar.$suite.Tests/Sidebar.$suite.Tests.csproj" \
    -c Release --disable-build-servers -warnaserror
done

# Building the native tests also builds the app and compiles every WPF resource.
./dev/mac build tests/Sidebar.Desktop.Tests/Sidebar.Desktop.Tests.csproj \
  -c Release -r win-x64 -p:EnableWindowsTargeting=true --disable-build-servers -warnaserror

target=Release/net10.0-windows10.0.26100.0/win-x64
output="src/Sidebar.Desktop/bin/$target"
test -s "$output/SidebarDiagnostics4.exe"
cmp docs/fixtures/session.json "$output/session.json"
for view in App SidebarWindow GraphWindow; do
  test -s "src/Sidebar.Desktop/obj/$target/$view.baml"
done
test -s "$output/SidebarDiagnostics4.deps.json"
if grep -iE 'LibreHardwareMonitor|WinRing0|PawnIO|Squirrel' "$output/SidebarDiagnostics4.deps.json"; then
  printf '%s\n' 'A legacy driver or updater dependency was found in the replay build.' >&2
  exit 1
fi
printf '%s\n' 'Portable tests and cross-build passed. Run desktop tests and UI checks on Windows 11.'
