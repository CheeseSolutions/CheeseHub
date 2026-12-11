# Spike: Flathub source build of a Native AOT app (CheeseGit), 2026-12-11

**Question (P6 Q3):** can Flathub build our apps from source, offline, with Native AOT, or must we submit
binary-repackaging manifests?

**Answer: yes, from source works** (x86_64 tested locally; aarch64 not tested, Flathub builds it natively).

## Setup
- User-level Flatpaks: `org.flatpak.Builder`, `org.freedesktop.Sdk//26.08`,
  `org.freedesktop.Sdk.Extension.dotnet11//26.08` (exists on Flathub for 26.08 only).
- `flatpak-dotnet-generator.py --dotnet 11 --freedesktop 26.08 --runtime linux-x64 linux-arm64` on
  `src/CheeseGit.App/CheeseGit.App.csproj`: 55 packages, including `microsoft.dotnet.ilcompiler`,
  `runtime.linux-{x64,arm64}.microsoft.dotnet.ilcompiler` and both runtime packs. Run it from `~` with an absolute
  project path, from a folder the sandbox can see (not `/tmp`). It took 15 min, mostly an MSBuild server timeout.
- **Added by hand:** `CheeseSolutions.Sdk` (an MSBuild SDK from `global.json`, not a package reference, so the
  generator misses it). The build writes a `nuget.config` with `<clear/>` and the local `nuget-sources` folder,
  which the MSBuild SDK resolver also uses.
- Build: `dotnet publish src/CheeseGit.App -c Release -r linux-<arch> -p:CheeseUpdater=false -p:Version=<v>`; clang
  and lld from the 26.08 SDK are enough for ILCompiler. Then the desktop file, metainfo (`@RELEASES@` filled) and the
  512 px icon from `obj/`.

## Results
- Offline build of git + CheeseGit: 1 min 19 s, 0 warnings. The binary is the AOT ELF, no `.dll`, 53 MB (= the
  release tarball). `appstreamcli compose` passed.
- Installed as a user Flatpak and run in snapshot mode against a repository: full UI, bundled git 2.56.0 detected.

## Found on the way
- **git ≥ 2.52 needs `NO_RUST=1`** in the Flatpak git module (the SDK has no cargo). CheeseGit's existing
  `packaging/flatpak/*.yml.in` lacks it, so its git module would fail on Flathub today.
- The generator must be re-run whenever package versions change (Renovate PRs): automate in `cheese` (e.g.
  `cheese flatpak sources`) before the first submission.

## Still open before a Flathub PR
- aarch64 build (Flathub's builder does it; or a local qemu run).
- Metainfo for Flathub: screenshots, OARS (`content_rating`), `developer`, release notes; `flatpak-builder-lint`.
- CheeseFM (FFmpeg native) and CheeseCAD (C++/vcpkg/Boost natives) need their native parts as Flatpak modules too.

## Blocker: Flathub's Generative AI policy (read 2026-12-11)
`docs.flathub.org/docs/for-app-authors/requirements` → "Generative AI policy" (summarised; check the page itself):
- "Flathub manifests must not contain AI-generated or AI-assisted content." Disclosure does not exempt manifests.
- "AI tools or agents must not open or automate Flathub submission pull requests, or generate their commit messages,
  descriptions, review comments, or replies."
- AI-generated code, docs or packaging in the app itself must be disclosed (which parts, approximate extent) and is
  judged at the reviewers' discretion; undisclosed use can mean rejection, repeated violations a ban.

Consequences for us: the trial manifest above was written by Claude and must not be submitted or used as a base.
Claude does not write the Flathub manifest, nor open, describe or reply on Flathub PRs. The apps themselves are
largely AI-assisted, which the submitter must disclose. Flathub step is **paused for the user's decision**
(`work/roadmap.md`).
