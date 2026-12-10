# 0018 — CheeseSolutions.Avalonia: icon set, update UI, MarkdownView, window chrome, window placement
**Status:** Accepted (2026-12-09). Implemented in hub `v0.9.0` and `v0.9.1` (2026-12-10); all three apps use it and
ship it in their stable releases (CheeseGit 0.10.0, CheeseFM 0.4.0, CheeseCAD 0.2.0). Changes found while rolling out:
`Icon.Filled` fills and strokes; `IUpdateHost.RestartFailed`; `AsyncCommand` is public; the start-up check never
throws; `CaptionButtons` carry Avalonia's caption element roles, so Windows 11 shows snap layouts on maximize.

## Context
ADR 0016 step 3 puts the shared Avalonia pieces into `CheeseSolutions.Avalonia`, next to the theme (step 2, done in
all three apps on hub 0.8.0). A survey of the apps on 2026-12-09 found the following.

- **Icons:** each app has its own set.
  - CheeseGit: 29 stroked glyphs on a 16×16 grid as `Icon*` resources, 4 more in code.
  - CheeseFM: 41 on 24×24 as `Ico*` resources.
  - CheeseCAD: 57 layered icons in `Icons.cs`, with up to 10 colour roles each (outline, accent, dashed, fill, red,
    green, …). 43 of them are CAD tools and constraints.
  - Both `Icon` controls come from one original and have diverged. CheeseGit's control inherits `Foreground` and
    centres the glyph. CheeseFM's adds a fill mode for play and pause.
  - About 25 glyphs exist in two apps or more, each drawn differently (close, plus, trash, search, up/down, chevrons,
    save, import, settings, …).
- **MarkdownView:** CheeseGit's copy (215 lines) and CheeseFM's (216 lines) differ only in `StringComparison`, the
  mono font and the code-block brush. CheeseCAD shows its release notes as a URL in a status message.
- **Update UI:** all three call `UpdateFlow` (hub 0.7.0), but the UI around it differs.
  - CheeseGit: `UpdaterViewModel` (169 lines), a top banner strip, and What's new in a dialog.
  - CheeseFM: `UpdaterViewModel` (305 lines) with `IUpdaterHost`. The host warns before a restart that would
    interrupt music or a vibe, prepares the restart, and stores settings. The banner sits under the player; What's new
    is a side panel.
  - CheeseCAD: status-bar messages only.
  - Since hub 0.7.0, all three use the wording "Restart now" / "When I quit" (D26).
- **Window chrome:** each app does it differently.
  - CheeseFM `WindowChrome` (155 lines): borderless with native border and snapping; a fix for windows changing size
    when dragged between monitors with different scaling on Windows; title-bar drag and double-click; resize grips; a
    1 px outline on Linux. Its own `CaptionButtons` control.
  - CheeseGit: drag and buttons in `MainWindow` XAML through Avalonia 12's `WindowDecorationProperties.ElementRole`.
    On Linux it handles title-bar presses itself, because the window manager otherwise swallows double-clicks.
  - CheeseCAD `TitleBar`: a code-built bar that leaves space for platform-drawn caption buttons.
- **Window placement:** only CheeseGit restores the window size and position (`WindowPlacement.Fit`: the title bar
  must land on a connected screen; the size is clamped to that screen's working area). CheeseFM and CheeseCAD open at
  a fixed size every time.

## Decision

### Icons
- **Source:** generic glyphs come from [Lucide](https://lucide.dev) (ISC licence), drawn on a 24×24 grid with
  stroke 2, round caps and joins. The hub keeps the chosen SVGs in `icons/lucide/<name>.svg`, with the Lucide version
  in `icons/README.md`. A generator writes `src/CheeseSolutions.Avalonia/Icons.g.cs` from them, the way
  `Tokens.g.cs` is made from `tokens.json`: same regenerate flag, and a test that fails when the two differ.
- **The shared set:** the generic glyphs the apps use today, mapped to Lucide names (about 45: navigation,
  add/remove/edit, file, media transport, volume, search, settings, eye, lock, refresh, …).
  - Domain glyphs stay in the apps on the same grid and are drawn by the same control: CheeseGit's stage/unstage,
    stash and cherry-pick; CheeseFM's vibe and lyrics; all of CheeseCAD's layered CAD and constraint icons.
  - An app adds a glyph to the shared set only when it is generic. That is a hub PR adding one more Lucide SVG.
- **API:** `Icons.<Name>` static `Geometry` properties (PascalCase of the Lucide name: `Icons.ChevronDown`,
  `Icons.Trash2`), used as `{x:Static cs:Icons.Play}`. They are checked at compile time, need no resource lookup and
  are AOT-safe.
- **`Icon` control:** CheeseGit's control with CheeseFM's fill mode.
  - It draws `Data` from a 24-unit box, scaled to its size and centred, in its inherited `Foreground`. An explicit
    `Stroke` wins over it.
  - `StrokeThickness` defaults to Lucide's 2 (1.33 px at 16 px), and `Filled` fills instead of stroking.
  - Default size 16 px; 20 px for primary toolbar buttons (SHOULD).
- **Licence:** Lucide's licence (ISC, with Feather's MIT notice) ships in the package (`lucide-LICENSE.txt`) and is
  listed in each app's notices.

### MarkdownView
CheeseGit's control with CheeseFM's fixes. Its brushes come from `ThemeKeys`; code uses
`Tokens.MonoFonts`. It renders exactly what release notes need: headings, paragraphs, bullet lists, emphasis, inline
code, code blocks and links. It doesn't grow into a general Markdown renderer.

### Update UI
- **`UpdateBannerViewModel`** (plain `INotifyPropertyChanged`, no MVVM toolkit dependency) on top of `UpdateFlow`.
  It starts from CheeseFM's view model, the most complete one.
  - Commands: check now, restart now, when I quit, release notes (distro builds), skip this version, remind me
    later.
  - State: available, downloading with progress, ready on exit.
  - "Nightly builds" setting logic.
- **`IUpdateHost`**, implemented by the app:
  - `ConfirmRestartAsync()`: CheeseFM warns about interrupting music or a vibe; CheeseCAD asks to save.
  - `PrepareRestartAsync()`.
  - `OpenUrl`.
  - `Notify`.

  Storage stays in `IUpdateState` (hub 0.7.0).
- **Controls:**
  - `UpdateBanner`: a strip in the suite wording (D26) with the theme's accent-soft background.
  - `WhatsNewView`: a title, a `MarkdownView` and "Got it".

  The app places them: CheeseGit at the top of the window, CheeseFM under the player and in its side panel,
  CheeseCAD above the status bar. The banner uses only stock controls and theme keys, so it fits each app's own
  button styles.

### Window chrome
- **`CheeseWindowChrome`**, from CheeseFM's `WindowChrome`:
  - `MakeBorderless(window)`: native border, shadow and snapping kept; includes the Windows fix that keeps a window's
    size when it is dragged between monitors with different scaling.
  - `TitleBar(window, area)`: drag and double-click to maximize, with CheeseGit's handling of title-bar presses on
    Linux.
  - `ResizeGrips`.
  - `Outline`: the 1 px Linux border in `ThemeKeys.Border`.
- **`CaptionButtons`** control (minimize, maximize/restore, close), with the hover colours from the theme and Danger
  on close (as CheeseFM since 0.8.0). On macOS the system's traffic lights stay and the control hides itself. The
  apps' title-bar layout (menu, document name, logo) stays in the apps.

### Window placement
CheeseGit's `WindowPlacement`, a plain record the app stores in its settings. It comes with
`WindowPlacement.Track(window, saved, save)`, which restores the window through `Fit` when it opens and saves its
normal (not maximized) bounds and maximized state when it closes. All three apps use it, CheeseFM for the main window
and the miniplayer.

### Brand mark
Not a package control. Each app shows its own icon, as rendered by the SDK (`CheeseAppIcon`), in the title bar at
20 px (icons-branding.md). CheeseFM replaces LocalFM's note glyph with it.

### Order
1. Hub: icon generator and set, `Icon`, `MarkdownView`, `WindowPlacement`, `CheeseWindowChrome` and
   `CaptionButtons`, update view model and controls. Headless Avalonia tests (icon rendering, Markdown blocks,
   `Fit`, banner states), then preview `0.9.0-preview.1`.
2. **CheeseFM** pilots. It already has 24×24 icons, the chrome, the Markdown copy and the richest updater, so the
   move is mostly deleting code.
3. **CheeseGit**: its 16×16 glyphs are replaced (the biggest visual change), its dialog becomes `WhatsNewView`, and
   `MainWindow`'s chrome code is removed.
4. **CheeseCAD**: it gains the banner and What's new; its file/edit glyphs come from the set; `WindowPlacement`;
   the caption buttons (see Consequences).
5. Hub `v0.9.0`, then the re-pin PRs.

## Consequences
- The apps lose about 1,000 lines of copied code: two `Icon` controls, two `MarkdownView`s, two updater view models,
  the chrome code in CheeseGit's and CheeseFM's windows, and CheeseGit's `WindowPlacement`.
- CheeseGit's icons change shape (Lucide on 24×24 instead of its own 16×16 glyphs), and its graph-corpus images don't
  change. CheeseFM's icons change slightly where Lucide draws a glyph differently.
- CheeseCAD's caption buttons switch from the platform's to `CaptionButtons`, so all three apps look the same on
  Windows and Linux. CheeseCAD keeps its Fusion-style bar layout.
- CheeseCAD's 43 CAD and constraint icons stay layered and multi-coloured in the app. Its colour roles use theme
  keys since 0.8.0.
- The hub gains `icons/` and a generator. Hub CI renders the set headlessly once, so a broken path fails the build.
