# P8 plan: shared app core

Status: **approved 2026-12-11** (Q1 A, Q2 A, Q3 A: the AppStream metainfo is the metadata source, Q4 A, Q5 A).
**In progress.** Steps 1 and 2 **done** (hub 0.16.0, rolled out 2026-12-12: CheeseGit #64, CheeseFM #50, CheeseCAD
#46). Steps 3 and 4 **done** (hub 0.17.0, rolled out 2026-12-12: CheeseGit #65, CheeseFM #51, CheeseCAD #47). Step 5 **done**
(hub 0.18.0 with the `AppIcon(Assembly)` follow-up and `AppPaths.IsRedirected`; rolled out 2026-12-12: CheeseGit
#66, CheeseFM #52, CheeseCAD #48). Steps 1–8 **done** (hubs 0.16.0–0.20.0; 0.20.0 rolled out 2026-12-12: CheeseGit #68, CheeseFM #54, CheeseCAD #50).
Only step 9 (low priority) is left. Every repo pins hub 0.20.0.
Follow-up (done with step 5): `AppIcon.Uri/Open/Bitmap/Png(Assembly)` overloads, and `AppIcon.Png()` for the bytes.

Goal: move what the three apps still write three times into the hub (audit `work/audit-2026-12-11.md` §3), so a new
app needs less glue and the apps cannot drift. Each step ships in a hub release and reaches the apps through Renovate
plus one global op (`cheese fleet pr`) that deletes the app copies.

Exit criterion (proposed): each app's identity, update settings and packaging metadata come from the hub; the app
repos lose their copies; doctor checks the rest for consistency.

## Steps (proposed order: cheap and independent first)
1. **SDK-generated identity** (S–M): `Sdk.targets` generates `CheeseApp.{Name, Id, Repository, Version}` from
   `CheeseAppName` and a new `CheeseAppId` (one property instead of CheeseFM's `CheeseFMAppId`, CheeseCAD's
   `Program.AppId`, CheeseGit's `AppIdentity`). `UpdaterOptions.For(CheeseApp…)` as the default. Apps: delete
   `AppIdentity.cs` / `AppInfo.cs` / the three CheeseCAD constants; the template loses its `AppInfo.cs`.
   - Done in the hub: `CheeseAppId` / `CheeseAppRepository` (defaults `io.github.CheeseSolutions.<Name>`,
     `CheeseSolutions/<Name>`), `obj/.../CheeseApp.g.cs` in the `RootNamespace` (`CheeseAppInfo` = `internal` by
     default in non-test executables, `public` for a shared library, `false`), doctor `app-id`. No
     `UpdaterOptions.For`: `new UpdaterOptions(CheeseApp.Name, CheeseApp.Repository, CheeseApp.Version)` is one line.
   - Rolled out with 0.16.0 (commits on the Renovate branches): CheeseGit: `AppIdentity.Name/AppId`, `App.AppVersion()` and `Updates.Repository` →
     `CheeseApp`; CheeseFM: `CheeseFMAppId` and `AppInfo.AppId/Version` gone, `CheeseAppInfo=public` in
     `CheeseFM.Core` (`false` in the executables), `AppInfo.Legacy` stays; CheeseCAD: `Program.AppId`,
     `AppFolders.AppName`, `AppUpdates.Version` and the repository string → `CheeseApp`.
2. **Embedded app icon** (S): `Sdk.targets` embeds IconGen's `obj/<Asm>.png` as `avares://<Asm>/Assets/icon.png`;
   an `AppIcon.Png()` helper. Apps delete the committed `icon.png` (3 different places today).
   - Done in the hub: target `CheeseEmbedAppIcon` (replaces a project's own `Assets/icon.png` resource, so the bump
     builds before the app op), `AppIcon.Bitmap/Open/Uri` in `CheeseSolutions.Avalonia`, template's own target gone.
     Checked on scratch clones: CheeseGit and CheeseCAD embed the SDK's PNG, not their copy.
   - Rolled out with 0.16.0: CheeseGit deletes `src/CheeseGit.App/Assets/icon.png`; CheeseCAD deletes
     `packaging/icon/icon.png` and its `AvaloniaResource` (check packaging templates don't read it), `MainWindow.AppIcon`
     → `AppIcon.Bitmap()`; CheeseFM deletes the `AvaloniaResource` line and keeps `Assets/icon.png` for
     `CheeseFM.Android` (`AndroidResource`; not buildable here), `AssetLoader.Open(...)` ×3 → `AppIcon`.
3. **Updater settings** (S): `CheeseSolutions.Updater` ships `UpdateSettings` (implements `IUpdateState`, saved with
   the app's settings) and `CannedUpdateService` (snapshots, tests). Apps delete `SettingsUpdateState` ×2,
   `HostUpdateState`, the canned services ×2.
   - Done in the hub: `UpdateSettings` (+ `Bind`, `MoveFromTopLevel`), `KeyValueUpdateState` (CheeseFM's keys),
     `CannedUpdateService`, `JsonSettingsStore.Load(..., migrate:)` (writes a migrated file back). Template on
     `UpdateSettings`, with a banner test on `CannedUpdateService`.
   - Rolled out with 0.17.0: CheeseGit `Updates` object, 0.10 files move once (old names `PendingChangelog*`; checked on a copy
     of a real settings file); CheeseCAD `updates` (camelCase), 0.3 files move once; CheeseFM `KeyValueUpdateState`,
     same keys, nothing moves. All fakes and snapshot services → `CannedUpdateService` (`on-quit` → `on-exit`).
4. **Desktop startup** (S): `CheeseSolutions.Avalonia` `UseCheeseDesktop(appId)`: X11 WmClass, Wayland AppId,
   Wayland-with-fallback behind the app's setting/env var.
   - Done in the hub: new package `CheeseSolutions.Avalonia.Desktop` (user's choice: keeps Avalonia.Desktop and
     Wayland out of CheeseFM's Android app), `UseCheeseDesktop(appId, nativeWayland, overlayPopups)`; baseline, CI,
     publish (and its nuget.org wait, a new package id lists slowly) and the template use it.
   - Rolled out with 0.17.0: CheeseGit (setting/env native Wayland, snapshot overlay popups), CheeseCAD (`CHEESECAD_X11`),
     CheeseFM (X11 only, snapshot overlay popups). WM_CLASS checked with xprop. CheeseFM gains ~0.8 MB (Wayland
     backend), ~59.2 of its 60 MB linux-x64 budget.
5. **AppImage "add to applications menu"** (M): a `DesktopEntryViewModel` in `CheeseSolutions.Avalonia` from
   CheeseGit's and CheeseFM's copies; CheeseCAD gains the feature.
   - Done in the hub: `DesktopEntryViewModel` in `CheeseSolutions.Avalonia` (which now depends on
     `CheeseSolutions.Platform`): `Check()` (an older entry for this file is rewritten quietly), `CanRegister`,
     `Prompt`, `ActionText`, `RegisterCommand`; asking on start, once, stays the app's choice. Packaging standard:
     an AppImage MUST offer it.
   - Rolled out with 0.18.0: CheeseGit (info bar asked once until dismissed + options menu; 849 tests), CheeseFM (hint once +
     Sources → Updates; the `AppMenuViewModel` is gone), CheeseCAD gains it (Help ▸ Add to applications menu, hint
     once, changelog fragment; checked under Xvfb, entry passes `desktop-file-validate`).
   - With it (user's OK, 2026-12-12): `AppPaths.IsRedirected(app)`; no earlier folder moves while `<APP>_HOME` or
     `CHEESEHUB_HOME` is set (config-paths MUST). CheeseGit now honours it (a test run had moved the real
     `~/.config/CheeseGit`), CheeseFM also for `CHEESEHUB_HOME`, CheeseCAD uses the helper.
6. **One source for packaging metadata** (M): summary, description, keywords and categories once (Q3), and
   `cheese manifests`/`package` fill winget, PKGBUILD, nfpm and the desktop entry from it; doctor checks the rest.
   - Done in the hub (for 0.19.0): `Metainfo` in the cheese tool; `package` writes the packaged desktop file's
     Name/Comment/Categories/Keywords and fills `nfpm.yaml`; `manifests` gains `@SUMMARY@`, `@DESCRIPTION@`, `@TAGS@`
     (escaped per file type); doctor `metadata`/`metadata-copy` (R31); the SDK's `CheeseApp` gains `Summary`,
     `GenericName`, `Categories`, `Keywords` (MSBuild turns `\` into `/` in item text on Unix: verbatim strings).
     Template on tokens, and its Avalonia variant now offers the menu entry (R30 had left it out). The description
     token keeps lists in order (CheeseGit's first paragraph leads into one).
   - Rolled out with 0.19.0: metainfo `<keywords>` = the desktop file's and winget's tags together; the desktop file loses
     Name/Comment/Categories/Keywords; winget/PKGBUILD/nfpm on tokens; `cheese.json` `app.categories` gone; launcher
     entries from `CheeseApp`. CheeseCAD's launcher comment was a drifted copy and now is the metainfo summary.
     Checked: doctor clean (bar the dev pin), CheeseGit packaged (desktop file passes `desktop-file-validate`, rpm
     summary/description, winget YAML parses).
7. **Workflow inputs** (S–M): `app-ci` gets `test-suites:` (replaces the copied test loop in CheeseFM and CheeseCAD)
   and owns the label filter; `app-release` defaults `winget-id` to `CheeseSolutions.<repo>`.
8. **`cheese.json` defaults** (S): `distroProperties.CheeseUpdater=false` and the apt/flatpak channel ids by default.
   - Steps 7–8 done in the hub (for 0.20.0): `app-ci` `test-suites:` (one project per line with its minimum;
     `--long-running 300 --xunit-diagnostics on`, `--timeout 10m` unless the line sets one), `xvfb:`, `test-command`
     after the suites; `app-release` winget id `CheeseSolutions.<repo>` (`none` opts out); cheese.json
     `distroProperties` defaults to `CheeseUpdater=false`, `channels` to apt (Linux name) and flatpak (app id, when
     `packaging/flatpak/<id>.yml.in` exists), `""` opts out; README and site both. **Not moved:** the label filter
     stays in each app's `ci.yml`: a job skipped inside app-ci reports "skipped", which branch protection counts as
     passed, so a label event would unblock a PR whose CI failed.
9. Later, low priority: the snapshot capture core (CheeseGit, CheeseFM) and a hub screenshot job option.

Not moving (keep in the apps): `cheese-native` actions, legacy data migrations, converters and theme keys,
CheeseGit's problem reports, single-platform extras (Android, webOS, `native.yml`), each app's updater host.

## Questions for the user
- **Q1 Scope:** (A) steps 1–8 as one phase, a hub release every 1–2 steps (recommended) or (B) only 1–4 now.
- **Q2 API changes in hub packages:** the hub is below 1.0, so a breaking change is a minor bump. (A) Break freely
  and migrate every app in the same op (recommended: three apps, all ours) or (B) keep old APIs `[Obsolete]` one
  release.
- **Q3 Metadata source (step 6):** (A) the AppStream metainfo the apps already have (richest; the other formats
  derive from it) or (B) new fields in `cheese.json`.
- **Q4 CheeseCAD gets the AppImage menu entry (step 5):** a user-visible feature for CheeseCAD. (A) yes or (B) only
  move the code for CheeseGit and CheeseFM.
- **Q5 CheeseGit's settings file (step 3):** its update fields have their own names (`PendingChangelog`). (A) A
  one-time migration on load (recommended) or (B) keep CheeseGit's adapter.
