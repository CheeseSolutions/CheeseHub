# 0015 — Native prerequisites in the reusable workflows: a local `cheese-native` action
**Status:** Accepted (2026-12-08)

## Context
`app-ci.yml` and `app-release.yml` (ADR 0014) build an app with `dotnet` alone. CheeseGit needs nothing more, but
CheeseFM needs FFmpeg and its own native library for each RID before tests, the size check or packaging, and CheeseCAD
needs OCCT (vcpkg on Windows). `docs/standards/ci.md` promised `cheese.json` `prebuild` hooks, cached by input hash;
they were never built. A command run by `cheese` cannot use what these builds need from Actions: the Android NDK
action, the MSVC developer shell, MSYS2, `actions/cache` and artifacts. CheeseFM already has most of the answer: a
local composite action (`.github/actions/native`) that fetches FFmpeg and runs `native/build.sh` for a RID.

## Decision
The user chose a fixed convention (option B, 2026-12-08) over `prebuild` commands in `cheese.json` (option A).

- An app with native code has a local composite action **`.github/actions/cheese-native/action.yml`** with one input,
  `rid`. After it runs, a plain `dotnet build`/`publish` for that RID finds everything it needs in the repo (e.g.
  `native/out/<rid>`).
- Every hub job that builds runs it right after `actions/setup-dotnet`, before any `dotnet` command, only when the file
  exists:
  ```yaml
  - name: Native prerequisites
    if: hashFiles('.github/actions/cheese-native/action.yml') != ''
    uses: ./.github/actions/cheese-native
    with:
      rid: ${{ <the job's RID> }}
  ```
  - `app-ci.yml` `test`: the RID of the runner (from `runner.os` and `runner.arch`: `linux-x64`, `win-arm64`, …).
  - `app-ci.yml` `size` and `app-release.yml` `build`: the matrix RID.
  - Not in `checks` (format, doctor, fragments), `plan`, `prepare` or `publish`: they build nothing native.
- The action owns its caching (`actions/cache` keyed on its build scripts and pinned versions) and its tools. The hub
  knows nothing about FFmpeg or OCCT.
- A job's `timeout-minutes` must cover a cold native build. The test timeout is already an input; `size` and release
  `build` get a `native-timeout-minutes`-style input only when an app needs it (CheeseCAD later), not now.
- What stays outside the hub: jobs the hub does not have (CheeseFM's Android APK and screenshot smoke test) live in
  the app's own workflow files next to the thin `ci.yml`/`release.yml`. They are not required checks unless the app
  says so in its repo settings.

## Consequences
- CheeseFM renames its `native` action to `cheese-native` and folds the FFmpeg build into it (cache hit: download
  nothing; miss: build FFmpeg for the RID), replacing the separate `ffmpeg.yml` job and artifact.
- An app's native build logic stays in the app, where it is tested with the app; a hub release is needed only for
  changes to the hook itself.
- The `uses:` path is static, so the name is fixed suite-wide; doctor can check it later (an app with `native/` but no
  `cheese-native` action).
- CheeseCAD can adopt the hook when its release pipeline is designed; its cold Windows OCCT build (~4 h) needs a warm
  cache or a longer timeout first. (Done 2026-12-08: vcpkg on every OS with release-only triplets, cold OCCT 24 min to
  1 h 15 min per RID; `native.yml` fills the cache; `docs/standards/ci.md`.)
- Ships in hub 0.5.0.
