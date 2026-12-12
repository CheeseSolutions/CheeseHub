#!/usr/bin/env bash
# Builds tests/sdk-smoke against the packed CheeseSolutions.Sdk (artifacts/packages), the way an app consumes it:
# global.json msbuild-sdks + a package source. Checks the settings, the metadata and IconGen's outputs. Then installs
# the packed cheese tool (CheeseSolutions.Build) from a tool manifest, runs doctor on the smoke app, and packages it for
# this machine's RID (cheese package: Velopack, plus the distro tarball, .deb and .rpm on Linux, the .dmg on macOS).
# Usage: tools/sdk-smoke.sh   (after: dotnet pack of src/CheeseSolutions.Sdk, .Build, .Platform, .Theme, .Updater and
#        .Updater.Velopack -c Release)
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
  <!-- The hub's packages only from the local packs: their version can also be on nuget.org (the default
       CheeseHubVersion, or a release), and NuGet would take either. -->
  <packageSourceMapping>
    <packageSource key="local"><package pattern="CheeseSolutions.*" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
XML
# A fresh package cache: a rebuilt package keeps its version, and a cached copy would hide the change.
export NUGET_PACKAGES="$(native "$work/.packages")"
# The CLI caches where a local tool version lives (<DOTNET_CLI_HOME>/.dotnet/toolResolverCache); a shared cache would
# still point at an earlier run's deleted package folder for the same version.
export DOTNET_CLI_HOME="$(native "$work")"
# A build server would keep an older copy of the SDK files of the same version.
export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0

# The smoke app's folders (AppPaths): its log goes here.
export CHEESESMOKE_HOME="$(native "$work/home")"

cd "$work"
echo "== build with CheeseSolutions.Sdk $version"
dotnet build -c Release -nologo -v q --disable-build-servers
for ext in ico icns png; do
    [ -s "obj/cheesesmoke.$ext" ] || { echo "FAIL: IconGen wrote no obj/cheesesmoke.$ext" >&2; exit 1; }
done
expected_meta="CheeseSmoke|CheeseSolutions|Copyright © CheeseSolutions contributors|CheeseSmoke|io.github.CheeseSolutions.CheeseSmoke|CheeseSolutions/CheeseSmoke|1.0.0|The CheeseHub's \"smoke\" test|Smoke test|Development;|smoke;smoke test;|11|#f59e0b|None"
actual=$(dotnet bin/Release/net11.0/cheesesmoke.dll | tr -d '\r')
[ "$actual" = "$expected_meta" ] || { echo "FAIL: metadata '$actual', expected '$expected_meta'" >&2; exit 1; }
ls home/data/logs/cheesesmoke-*.log > /dev/null 2>&1 || { echo "FAIL: CheeseSolutions.Platform wrote no log in home/data/logs" >&2; exit 1; }
grep -q "Smoke test on .NET 11" home/data/logs/cheesesmoke-*.log || { echo "FAIL: the log line is missing" >&2; exit 1; }

echo "== a build the package manager updates (-p:CheeseUpdater=false) only gets the notice; CheeseApp.Version follows -p:Version"
dotnet build -c Release -nologo -v q --disable-build-servers -p:CheeseUpdater=false -p:Version=2.3.4-nightly.20261212
actual=$(dotnet bin/Release/net11.0/cheesesmoke.dll | tr -d '\r')
expected=$(echo "${expected_meta%|None}|NoticeOnly" | sed 's/|1\.0\.0|/|2.3.4-nightly.20261212|/')
[ "$actual" = "$expected" ] || { echo "FAIL: with CheeseUpdater=false and a version the app printed '$actual', expected '$expected'" >&2; exit 1; }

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

echo "== cheese package"
case "$(uname -s)" in Linux) os=linux ;; Darwin) os=osx ;; *) os=win ;; esac
case "$(uname -m)" in arm64|aarch64) arch=arm64 ;; *) arch=x64 ;; esac
rid=$os-$arch
cp "$root/LICENSE" LICENSE
dotnet tool install vpk --version 1.2.161 > /dev/null
dotnet cheese package -r "$rid" --version 1.0.0 > package.log 2>&1 || { cat package.log >&2; echo "FAIL: cheese package -r $rid" >&2; exit 1; }
releases="artifacts/package/$rid/releases"
expected=("CheeseSmoke-1.0.0-$rid-full.nupkg")
case "$os" in
    linux) expected+=("CheeseSmoke-$rid.AppImage" "cheesesmoke-1.0.0-linux-$arch.tar.gz" "cheesesmoke_1.0.0_$( [ "$arch" = x64 ] && echo amd64 || echo arm64 ).deb") ;;
    osx) expected+=("CheeseSmoke-$rid-Portable.zip" "CheeseSmoke-1.0.0-$rid.dmg") ;;
    win) expected+=("CheeseSmoke-$rid-Setup.exe" "CheeseSmoke-$rid-Portable.zip") ;;
esac
# The Native AOT binary must run on this machine (osx-x64 once failed to link: UseLdClassicXCodeLinker in the SDK).
exe="artifacts/package/$rid/publish/cheesesmoke"; [ "$os" = win ] && exe="$exe.exe"
[ ! -e "artifacts/package/$rid/publish/cheesesmoke.dll" ] || { echo "FAIL: the publish is not Native AOT" >&2; exit 1; }
actual=$("$exe" | tr -d '\r')
[ "$actual" = "$expected_meta" ] || { echo "FAIL: the AOT binary printed '$actual'" >&2; exit 1; }
for f in "${expected[@]}"; do
    [ -s "$releases/$f" ] || { cat package.log >&2; ls -la "$releases" >&2; echo "FAIL: cheese package wrote no $f" >&2; exit 1; }
done
if [ "$os" = linux ]; then
    ls "$releases"/*.rpm > /dev/null || { echo "FAIL: no .rpm" >&2; exit 1; }
    # The listing first: grep -q stops early, and tar would then fail on SIGPIPE under pipefail.
    listing=$(tar tzf "$releases/cheesesmoke-1.0.0-linux-$arch.tar.gz")
    grep -q "^cheesesmoke-1.0.0/share/metainfo/" <<< "$listing" || { echo "FAIL: the tarball has no metainfo" >&2; exit 1; }
    # The desktop file takes Name, Comment, Categories and Keywords from the metainfo (R31).
    desktop=$(tar xzf "$releases/cheesesmoke-1.0.0-linux-$arch.tar.gz" -O cheesesmoke-1.0.0/share/applications/io.github.CheeseSolutions.CheeseSmoke.desktop)
    for line in 'Name=CheeseSmoke' 'Comment=The CheeseHub'"'"'s "smoke" test' 'Categories=Development;' 'Keywords=smoke;smoke test;' 'GenericName=Smoke test'; do
        grep -qxF "$line" <<< "$desktop" || { echo "$desktop" >&2; echo "FAIL: the packaged desktop file has no '$line'" >&2; exit 1; }
    done
    # nfpm's description: the summary, then the paragraphs (YAML single quotes, the apostrophe doubled).
    dpkg-deb -f "$releases"/cheesesmoke_1.0.0_*.deb Description 2>/dev/null | grep -qF 'Builds, packages and checks a tiny app. Second paragraph.' \
        || ! command -v dpkg-deb > /dev/null || { echo "FAIL: the .deb description is not the metainfo's" >&2; exit 1; }
fi
dotnet cheese manifests --version 1.0.0 --allow-missing "$releases" > /dev/null
grep -q "^pkgver=1.0.0$" "$releases/manifests/aur/PKGBUILD" || { echo "FAIL: cheese manifests did not fill PKGBUILD" >&2; exit 1; }
# The summary in shell single quotes: the apostrophe closes, escapes and reopens them.
grep -qxF "pkgdesc='The CheeseHub'\\''s \"smoke\" test'" "$releases/manifests/aur/PKGBUILD" || { cat "$releases/manifests/aur/PKGBUILD" >&2; echo "FAIL: pkgdesc is not the metainfo's summary" >&2; exit 1; }
echo "OK: cheese package $rid (${expected[*]})"
