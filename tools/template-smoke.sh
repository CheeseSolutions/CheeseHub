#!/usr/bin/env bash
# Generates an app from the packed CheeseSolutions.Templates (artifacts/packages) for each --ui value given and checks
# it the way an app's CI would (ADR 0019): the post-actions (tool restore, first signed-off commit), build (warnings are errors), tests, cheese doctor --strict, cheese sync and
# readme --check, a changelog fragment round trip, and a Native AOT cheese publish for this machine's RID against the
# size budget. The packages come from artifacts/packages (a local source before nuget.org), as in sdk-smoke.sh.
# Usage: tools/template-smoke.sh [ui...]   (default: custom avalonia; after dotnet pack of every hub package -c Release)
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
packages="$root/artifacts/packages"
version=$(ls "$packages" | sed -n 's/^CheeseSolutions\.Templates\.\(.*\)\.nupkg$/\1/p' | sort -V | tail -1)
[ -n "$version" ] || { echo "no CheeseSolutions.Templates package in $packages: run dotnet pack first" >&2; exit 1; }
uis=("$@")
[ ${#uis[@]} -gt 0 ] || uis=(custom avalonia)

# Git Bash on Windows: dotnet needs Windows paths.
native() { if command -v cygpath > /dev/null; then cygpath -w "$1"; else echo "$1"; fi; }
fail() { echo "FAIL: $*" >&2; exit 1; }

case "$(uname -s)-$(uname -m)" in
    Linux-x86_64) rid=linux-x64 ;; Linux-aarch64) rid=linux-arm64 ;;
    Darwin-arm64) rid=osx-arm64 ;; Darwin-x86_64) rid=osx-x64 ;;
    MINGW*-x86_64 | MSYS*-x86_64) rid=win-x64 ;; *) fail "unknown host $(uname -s)-$(uname -m)" ;;
esac

# The real path: on macOS the temp folder is a symlink (/var → /private/var), and the compiler, which sees the real
# path, would not match the .editorconfig sections (tests/**: CA1707 off) of an app found through the link.
work=$(cd "$(mktemp -d)" && pwd -P)
# Best effort: on Windows a process the build started can still hold a file for a moment.
trap 'rm -rf "$work" 2> /dev/null || true' EXIT
# A fresh package cache: a rebuilt package keeps its version, and a cached copy would hide the change.
export NUGET_PACKAGES="$(native "$work/.packages")"
export DOTNET_CLI_HOME="$(native "$work")"
export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_SKIP_WORKLOAD_INTEGRITY_CHECK=1
# Avalonia's build telemetry (Avalonia.BuildServices) runs a background process that kept a file open on Windows.
export AVALONIA_TELEMETRY_OPTOUT=1
# The post-action's first commit needs an identity (CI runners have none).
export GIT_AUTHOR_NAME=smoke GIT_AUTHOR_EMAIL=smoke@example.invalid GIT_COMMITTER_NAME=smoke GIT_COMMITTER_EMAIL=smoke@example.invalid
# The local packages first (not on nuget.org yet). NuGet reads nuget.config from the folders above the app, so the
# template's post-action (dotnet tool restore) finds them too.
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
hive="$(native "$work/hive")"
dotnet new install "$(native "$packages/CheeseSolutions.Templates.$version.nupkg")" --debug:custom-hive "$hive" > /dev/null

for ui in "${uis[@]}"; do
    app=CheeseSmoke$(tr '[:lower:]' '[:upper:]' <<< "${ui:0:1}")${ui:1}
    lower=$(tr '[:upper:]' '[:lower:]' <<< "$app")
    echo "== dotnet new cheese-app -n $app --ui $ui (templates $version)"
    cd "$work"
    # --repo false: the post-actions restore the tools and make the local repo and first commit, but no GitHub repo.
    dotnet new cheese-app -n "$app" --ui "$ui" --repo false --allow-scripts yes --debug:custom-hive "$hive" > "$work/new.log" 2>&1 \
        || { cat "$work/new.log" >&2; fail "dotnet new failed"; }
    cd "$work/$app"
    git log -1 --format=%B | grep -q "^Signed-off-by: smoke" || { cat "$work/new.log" >&2; fail "the post-action made no signed-off first commit"; }
    [ -z "$(git status --porcelain)" ] || { git status --short >&2; fail "files left out of the first commit"; }
    [ ! -e .template.config ] || fail "the template's config was copied into the app"
    if grep -rIl -i -e CheeseTemplateApp -e CHEESEHUB_VERSION -e AccentPlaceholder -e CategoryPlaceholder -e SIZE_BUDGETS -e '#if (' -e '#endif' -e '{{App}}' \
        --exclude-dir=.git . > leftovers.txt; then
        cat leftovers.txt >&2; fail "placeholders left in the files above"
    fi
    rm leftovers.txt
    grep -q "\"CheeseSolutions.Sdk\": \"$version\"" global.json || fail "global.json does not pin the SDK $version"
    grep -q "app-ci.yml@v$version" .github/workflows/ci.yml || fail "ci.yml does not call the hub workflows at v$version"

    echo "== build and test"
    dotnet build -c Release -nologo -v q --disable-build-servers
    dotnet test --project "tests/$app.Core.Tests" -c Release --no-build --minimum-expected-tests 1
    if [ "$ui" != none ]; then
        dotnet test --project "tests/$app.App.Tests" -c Release --no-build --minimum-expected-tests 1
    fi
    dotnet format "$app.slnx" --verify-no-changes --severity warn

    echo "== cheese tool"
    dotnet cheese doctor . --strict || fail "doctor --strict found warnings in the generated $app"
    dotnet cheese sync --check . || fail "cheese sync --check: the managed files differ from the hub's"
    dotnet cheese readme --check . || fail "cheese readme --check: the README's blocks are stale"
    dotnet cheese changes add --type added --summary "First version" > /dev/null
    dotnet cheese changes preview | grep -q "First version" || fail "the changelog fragment is missing from the preview"

    echo "== cheese publish -r $rid (Native AOT, size budget)"
    dotnet cheese publish -r "$rid" --output "$(native "$work/publish-$lower")"
    # The SDK keeps symbol files out of the publish (Windows: the program's native .pdb, libSkiaSharp.pdb, ...).
    symbols=$(find "$work/publish-$lower" -name '*.pdb' -o -name '*.dbg' -o -name '*.dSYM')
    [ -z "$symbols" ] || fail "symbol files in the publish: $symbols"
    # The SDK ships the licence and the third-party notices next to the app.
    for f in LICENSE THIRD-PARTY-NOTICES.md; do
      [ -f "$work/publish-$lower/$f" ] || fail "$f is not in the publish"
    done
    (cd "$work/publish-$lower" && find . -type f -size +1M -exec ls -l {} + | awk '{printf "  %6.1f MB %s\n", $5/1048576, $9}')
    echo "OK: $app (--ui $ui)"
done
echo "OK: CheeseSolutions.Templates $version (${uis[*]})"
