---
name: migrate-app
description: Execute (part of) a CheeseHub migration for an app from its work/migrations/<app>.md checklist — renames/rebrands, relicensing, repo transfer, app-id change, layout/SDK/test/CI adoption. Use when asked to migrate, rebrand, rename, relicense or "bring an app into CheeseHub", or to do the next migration item.
---

# Migrate an app into CheeseHub

The checklist is `work/migrations/<app>.md` in the hub. If it is missing, run the `assess-app` skill first. Work **one checklist item = one branch = one PR**, top to bottom: identity items always come first.

## Approval gates: stop and ask the user before
- **Rename or rebrand.** The new name, its spelling and its casing must be confirmed.
- **Relicense** (e.g. MIT/LGPL → GPL-3.0-or-later). Confirm the author is the sole copyright holder, or list the contributors whose consent is needed (`git shortlog -sne`).
- **Repo transfer or creation** under `github.com/CheeseSolutions`. Prefer *transfer* so GitHub redirects keep old update checks and links working.
- **App id change** (`io.github.CheeseSolutions.<App>`). It affects Flatpak, desktop files and the macOS bundle id.
- **Anything that changes user data locations** or installed-package identity (Velopack `packId`, winget id).
- **Pushing, opening PRs, force operations.**

Record each decision in `work/decisions.md` with the date.

## Step loop (per item)
1. In the app's folder (`fleet.json` `localPath`): `git switch main && git pull`, then `git switch -c hub/<item-slug>`.
2. Do the change.
3. Verify:
   - `dotnet build -c Release` with warnings as errors.
   - `dotnet test`.
   - For UI changes, use the app's snapshot or screenshot mode if it has one.
   - `cheese doctor` (`dotnet cheese doctor` in the app, or `dotnet run --project src/CheeseSolutions.Build -- doctor <localPath>` from the hub); a finding the item accepts goes in `cheese.json` with its reason. **Also:** re-check the areas the item touched against `docs/standards/*`.
4. Add a changelog fragment for user-visible changes (`write-changelog-fragment` skill; fallback: write `changes/unreleased/<slug>.md` by hand).
5. Commit (DCO `Signed-off-by:` trailer, plus any attribution lines the session requires). Push and open a PR with `gh pr create` **only after the user agrees**.
6. Tick the item in `work/migrations/<app>.md` and note the PR URL.

## Rename / rebrand procedure (one mechanical commit, nothing else in it)
1. **Inventory first:**
   - `grep -rIn -i "<old>" --exclude-dir={.git,bin,obj,node_modules} > ../rename-inventory.txt`
   - Count by spelling variant: `Old`, `old`, `OLD`, `OLD_`, `old-`, and abbreviations (e.g. `FB`, `fb_`).
2. Map every category below to its new form, and show the mapping table to the user before applying it.

| Category | Example (FretBuzz → RiffRind) | How |
|---|---|---|
| Solution / projects / folders | `Fretbuzz.App/` → `RiffRind.App/` | `git mv` (folders and `.csproj`), then fix `.slnx` paths |
| Namespaces / usings | `namespace Fretbuzz.` | sed over `*.cs`, `*.axaml`, `*.xaml` (`xmlns:` / `using:` too) |
| Assembly / package / tool names | `AssemblyName fretbuzz`, `Fretbuzz.Sdk`, template identity/shortName | csproj, nuspec, `template.json` |
| Env-var prefix | `FRETBUZZ_*` → `RIFFRIND_*` | sed; update docs and CI that set them |
| Native ABI prefix / native lib name | `fb_*`, `fretbuzz_engine` | C headers, `[LibraryImport]` entry points, build scripts, targets |
| Analyzer / diagnostic ids | `FB0001` → `RR0001` | analyzer source, `.editorconfig`, suppressions |
| File extensions / MIME | `.fretbuzz.json`, `.localfm-kb`, `application/x-…` | code, `mime.xml`, desktop file, file pickers |
| Config / data / cache dirs | `~/.config/fretbuzz`, `~/Music/Fretbuzz` | Move to `CheeseHub/<App>` (see `docs/standards/config-paths.md`); add a one-time "move old folder if the new one is missing" |
| App ids | desktop file, metainfo, flatpak, WM_CLASS, bundle id, MPRIS bus name | `io.github.CheeseSolutions.<App>` |
| IPC / audio / window identifiers | PipeWire node, JACK client, Win32 window class, DBus names, thread names | sed plus a manual review |
| URLs / remotes | `codeberg.org/...`, `github.com/LPeter1997/...` | code (host strings, update source), README, packaging |
| User-visible strings | window title, menus, demo content, lessons | grep the UI strings and resources |
| Docs | README, CLAUDE.md, docs/** | sed, then read through |
| Test temp names / fixtures | `fretbuzz-tests-*` | sed |
| Packaging | nfpm, AUR, winget, flatpak templates, vpk `--packId` | Keep the Velopack `packId` if released builds already exist (it is the update identity); otherwise rename it |

3. Apply the changes with a script saved as `work/migrations/<app>-rename.sh` or `.ps1`, so it is reviewable and re-runnable. Avoid blind replacements inside third-party or vendored code (`third_party/`, `native/vendor`).
4. Verify:
   - `grep -rIi "<old>"` returns only intentional hits (history notes, the migration shim).
   - Build and tests pass.
   - The app launches.
   - The old config folder migrates on first run.
5. Rename the GitHub repo or transfer it after the commit lands, and update `fleet.json`.

## Relicense procedure
1. Replace `LICENSE` with the GPL-3.0 text from the hub's `LICENSE`. Plugin SDKs and libraries that third parties link use LGPL-3.0 or MIT; see `docs/standards/licensing.md`.
2. Set `PackageLicenseExpression` and add or refresh `THIRD-PARTY-NOTICES.md` (bundled native libs, fonts, vendored code).
3. Update the README license section, the AppStream `project_license`, nfpm and AUR `license` fields, and any ADRs that mention the old license.
4. Add `CONTRIBUTING.md` with DCO, synced from the hub.

## Adoption items (after identity)
Layout → global.json/SDK/CPM → .editorconfig and analyzers → tests (xUnit v3 on MTP) → theme tokens → updater → CI / `cheese` tool → README standard → icon (`design-icon`, needs sign-off). Each item's target is described in the matching `docs/standards/*.md`.

Managed and community files come from `dotnet cheese sync` (once the app pins the `cheese` tool); README blocks from `dotnet cheese readme`.
