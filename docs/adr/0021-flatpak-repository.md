# 0021 — Self-hosted Flatpak repository instead of Flathub
**Status:** Accepted (2026-12-11)

## Context
ADR 0008 lists Flathub as the third channel. The P6 spike (`work/spikes/flathub-source-build.md`) showed that an
offline Native AOT source build works. However, Flathub's Generative AI policy (read 2026-12-11) bans AI-written or
AI-assisted manifests and AI-opened or AI-described submission PRs. It also asks for disclosure of AI-generated app
code, which reviewers judge case by case. The suite is developed with Claude, so a Flathub listing would need a
manifest and a submission written by the maintainer, and could still be rejected.

The user chose a self-hosted repo (2026-12-11, option B). Flathub stays possible later as a separate, hand-written
submission by the user.

## Decision

### Where
- A new public repo **`CheeseSolutions/flatpak`**, with Pages built by Actions:
  `https://cheesesolutions.github.io/flatpak/`. It is separate from `packages` because each Pages site is limited to
  1 GB and `packages` already uses about 500 MB. The Flatpak repo is estimated at about 300 MB (newest version, two
  architectures).
- The site has an OSTree repo (`repo/`), one `<app-id>.flatpakref` per app, `cheesesolutions.flatpakrepo`, the public
  key, `state.json` and an index page with the install commands.

### What is built
- **The release tarball, not the source.** The distro tarball (`<app>-<v>-linux-<arch>.tar.gz`, built with
  `distroProperties`, so the updater is NoticeOnly) is repackaged. This is what the deb, rpm and AUR packages already
  ship. There is no NuGet source list to maintain, and the native parts of CheeseFM (FFmpeg) and CheeseCAD (C++)
  come built. Flathub's from-source rule does not apply to our own repo.
- Each app owns its manifest template, `packaging/flatpak/<app-id>.yml.in`: runtime, finish-args and extra modules
  (CheeseGit bundles git, with `NO_RUST=1`). The tokens are the same as for `cheese manifests` (`@VERSION@`,
  `@SHA256_LINUX_X64@`, `@SHA256_LINUX_ARM64@`). CheeseCAD's source-build manifest is replaced by a tarball one.
- Runtime `org.freedesktop.Platform` (26.08) comes from Flathub: the `.flatpakrepo` and `.flatpakref` files set
  `RuntimeRepo=https://dl.flathub.org/repo/flathub.flatpakrepo`, so Flatpak adds Flathub for the runtime
  automatically.

### Pull, rebuild, sign (as ADR 0020)
- The workflow runs every 6 hours and by hand. *(ADR 0026: a stable release also starts it.)* `cheese flatpak check` compares each app's newest stable release
  (from `fleet.json`, skipping apps on hold) with the live `state.json`.
- When something changed, `cheese flatpak build` runs once per architecture, on `ubuntu-24.04` (x86_64) and
  `ubuntu-24.04-arm` (aarch64). It fetches each app's template from its default branch, fills in the version and the
  checksums from the release asset digests, and runs `flatpak-builder --repo`.
- A final job merges both architectures into one repo, signs the commits and the summary (`flatpak build-sign`,
  `build-update-repo --gpg-sign`), writes the site files and deploys to Pages. *(Changed by ADR 0027: only apps with a new
  release are built; the others keep their live build.)* The repo is rebuilt from scratch every
  time, keeping only the newest version and no static deltas. Clients see a new commit and update.
- **Key:** the suite key from ADR 0020. Its secrets move from `packages`-only to **org secrets limited to
  `packages` and `flatpak`** (user, 2026-12-11), so one key has one place to rotate.
- **Verification:** after deploy, a job in a `fedora:latest` container runs `flatpak remote-add` from the live
  `.flatpakrepo` and installs every app (x86_64). It fails on an unsigned or bad repo.

### Tool and docs
- `cheese flatpak check|build|publish` in `CheeseSolutions.Build` (next hub release). `flatpak` pins the tool in
  `dotnet-tools.json`, as `packages` does.
- `cheese.json` → `channels.flatpak` (the app id) feeds the README's Linux row, recommended next to the AppImage.
  `flathub` stays a separate channel for a possible later listing.

## Consequences
- ADR 0008's channel 3 becomes "the CheeseSolutions Flatpak repo"; Flathub moves to "optional, maintainer-written".
- Users get Flatpak updates (`flatpak update`) and sandboxing, but not store discoverability (GNOME Software and
  Discover show the app only after the remote is added).
- The manifests are ours, written with Claude. They must never be reused for a Flathub submission
  (`work/spikes/flathub-source-build.md`).
- About 300 MB more on a second Pages site, with the same 100 GB/month soft bandwidth limit and the same escape routes
  as ADR 0020.
