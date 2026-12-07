#!/usr/bin/env bash
# Builds tests/sdk-smoke against the packed CheeseSolutions.Sdk (artifacts/packages), the way an app consumes it:
# global.json msbuild-sdks + a package source. Checks the settings, the metadata and IconGen's outputs. Then installs
# the packed cheese tool (CheeseSolutions.Build) from a tool manifest and runs doctor on the smoke app.
# Usage: tools/sdk-smoke.sh   (after: dotnet pack src/CheeseSolutions.Sdk and src/CheeseSolutions.Build -c Release)
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
packages="$root/artifacts/packages"
version=$(ls "$packages" | sed -n 's/^CheeseSolutions\.Sdk\.\(.*\)\.nupkg$/\1/p' | sort -V | tail -1)
[ -n "$version" ] || { echo "no CheeseSolutions.Sdk package in $packages: run dotnet pack first" >&2; exit 1; }

# Git Bash on Windows: dotnet needs Windows paths.
native() { if command -v cygpath > /dev/null; then cygpath -w "$1"; else echo "$1"; fi; }

work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
cp -r "$root/tests/sdk-smoke/." "$work/"
sdk=$(sed -n 's/.*"version": *"\([^"]*\)".*/\1/p' "$root/global.json" | head -1)
cat > "$work/global.json" <<JSON
{
  "sdk": { "version": "$sdk", "rollForward": "latestFeature" },
  "msbuild-sdks": { "CheeseSolutions.Sdk": "$version" }
}
JSON
cat > "$work/nuget.config" <<XML
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="$(native "$packages")" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
XML
# A fresh package cache: a rebuilt package keeps its version, and a cached copy would hide the change.
export NUGET_PACKAGES="$(native "$work/.packages")"
# A build server would keep an older copy of the SDK files of the same version.
export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0

cd "$work"
echo "== build with CheeseSolutions.Sdk $version"
dotnet build -c Release -nologo -v q --disable-build-servers
for ext in ico icns png; do
    [ -s "obj/cheesesmoke.$ext" ] || { echo "FAIL: IconGen wrote no obj/cheesesmoke.$ext" >&2; exit 1; }
done
expected="CheeseSmoke|CheeseSolutions|Copyright © CheeseSolutions contributors|11"
actual=$(dotnet bin/Release/net11.0/cheesesmoke.dll | tr -d '\r')
[ "$actual" = "$expected" ] || { echo "FAIL: metadata '$actual', expected '$expected'" >&2; exit 1; }

echo "== a warning must fail the build"
if dotnet build -c Release -nologo -v q --disable-build-servers -p:SmokeWarning=true > build.log 2>&1; then
    echo "FAIL: a build with a warning succeeded" >&2; exit 1
fi
grep -q "error CS0219" build.log || { cat build.log >&2; echo "FAIL: the build failed, but not on CS0219" >&2; exit 1; }
echo "OK: CheeseSolutions.Sdk $version"

echo "== cheese tool $version"
dotnet new tool-manifest > /dev/null
dotnet tool install CheeseSolutions.Build --version "$version" > /dev/null
actual=$(dotnet cheese --version | tr -d '\r')
[ "$actual" = "$version" ] || { echo "FAIL: cheese --version printed '$actual', expected '$version'" >&2; exit 1; }
# The smoke app is no full app (no tests/, no community files): doctor warns, exits 0, and 1 with --strict.
dotnet cheese doctor . > doctor.log || { cat doctor.log >&2; echo "FAIL: doctor failed in warn mode" >&2; exit 1; }
grep -q "warning tests \[R14\]" doctor.log || { cat doctor.log >&2; echo "FAIL: doctor missed the absent tests/" >&2; exit 1; }
if dotnet cheese doctor . --strict > /dev/null; then echo "FAIL: doctor --strict passed with warnings" >&2; exit 1; fi
echo "OK: cheese $version"
