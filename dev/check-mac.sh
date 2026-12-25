#!/usr/bin/env bash
# Run through ./dev/mac so the generated files stay inside the disposable environment.
set -euo pipefail

sdk=$(dotnet --version)
printf 'Checking .NET SDK %s on %s\n' "$sdk" "$(uname -sm)"
if [[ $sdk != 10.* ]]; then
  printf '%s\n' 'Expected .NET 10. Run ./dev/mac from the checkout.' >&2
  exit 1
fi

scratch=$(mktemp -d "${TMPDIR:?Run ./dev/mac from the checkout.}/sidebar-check.XXXXXXXX")
trap 'rm -r -- "$scratch"' EXIT
cd "$scratch"

# Use the SDK templates in a fresh directory, independent of all application code.
dotnet new xunit --no-restore -f net10.0 -n TestProbe
dotnet test TestProbe/TestProbe.csproj -c Release --disable-build-servers \
  --results-directory "$scratch/results" --logger 'trx;LogFileName=probe.trx'
if ! grep -q 'passed="[1-9]' "$scratch/results/probe.trx"; then
  printf '%s\n' 'No passing test was recorded by the xUnit runner.' >&2
  exit 1
fi

# Set the SDK target before restore so NuGet and MSBuild see the same framework.
target=net10.0-windows10.0.26100.0
dotnet new wpfusercontrollib --no-restore -f net10.0 -n MarkupProbe
project=MarkupProbe/MarkupProbe.csproj
sed "s|net10.0-windows<|$target<|" "$project" > "$project.tmp"
mv "$project.tmp" "$project"
dotnet build "$project" -c Release -r win-x64 -p:EnableWindowsTargeting=true --disable-build-servers
if [[ ! -s MarkupProbe/obj/Release/$target/win-x64/UserControl1.baml ]]; then
  printf '%s\n' 'The template XAML did not produce compiled markup for the Windows target.' >&2
  exit 1
fi
printf '%s\n' 'xUnit ran on macOS and the Windows x64 WPF template compiled. Native Windows tests are pending.'
