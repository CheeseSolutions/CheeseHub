# 0017 — Suite palette: one neutral scale, five accents, shared status, code and series colours
**Status:** Accepted (2026-12-09)

## Context
P4 step 2 (`CheeseSolutions.Theme`, ADR 0016) needs the values. A survey of the three apps (2026-12-09) found about
130 distinct colour literals:

- **CheeseGit:** zinc palettes in `ThemeManager` (Dark, Light, High contrast); amber accent **and** amber warning; a
  GitHub-like syntax set per variant; 8 graph-lane colours in `GraphCell`.
- **CheeseFM:** dark only, its own slightly bluer and deeper neutrals (`#111114`, `#18181C`, `#222228`, `#2C2C34`),
  rose accent `#E0567A` with six hand-made shades, a separate delete red `#E5484D`, shadows as raw black alphas.
- **CheeseCAD:** no theme file. Colours in code across about ten files, with near-duplicates: 5 blues, 4 reds,
  4 ambers, 3 greens and 8 bluish greys; a VS Code-like syntax set in the script editor.

The theming standard asked for 6–8 suite accents and a warning colour distinct from every accent, without values. The
user asked for "a small set of tasteful, sensible colors" with consistency across the apps.

The proposal was reviewed as a page with the apps drawn in each variant and contrast computed from the values
(https://claude.ai/artifact/BJDNGTL5Kvrri6VDbHgnzk, private to the user).

## Decision
The values live in `theme/tokens.json`, the single source, with a value per variant (dark, light, highContrast).

1. **One neutral scale** for every app: background, surface, raised, hover, border, strong border, text, muted text,
   faint. Dark sits between CheeseGit's zinc and CheeseFM's deeper grounds (`#141417` / `#1c1c20` / `#26262b`).
2. **Five accents:** amber (CheeseGit, and the suite brand), rose (CheeseFM), blue (CheeseCAD), violet and teal (free).
   More only when an app needs one, through a hub change. Accent foreground: dark text on the accent in dark and high
   contrast, white on a deeper shade in light. Soft, medium and strong are the accent at 12, 24 and 40%.
3. **Status colours** danger, warning, success. **Warning is orange** (`#fb923c`, light `#c2410c`), clear of the
   amber brand. Rose and danger stay 16° apart in hue; danger always carries an icon or a word, never colour alone.
   Info uses the app's accent.
4. **One code palette** (keyword, string, number, type, function, comment, meta, plain, punctuation) for CheeseGit's
   diffs and CheeseCAD's script editor, built from the accent and status hues.
5. **One series palette** of 8 colours for things drawn in parallel (CheeseGit's graph lanes, charts).
6. **Contrast:** text colours (text, muted text, accents, status, code colours) reach 4.5:1 against the grounds they
   sit on in every variant; the accent reaches 4.5:1 against its foreground; series colours reach 3:1 (graphics).
   Faint is for disabled text and hints only. A test in `CheeseSolutions.Theme` enforces this.
7. **App tokens** stay in the app's theme file and take their values from the palette where one fits. CheeseCAD:
   axis X `#f05252` / Y `#4ade80` / Z = blue accent, selection `#facc15`, pre-selection `#fef08a`, construction
   `#fb923c` (dashed), free geometry = accent, fixed = text (dark values; light and high contrast in the app's PR).
   CheeseFM's album tint stays a dynamic accent that falls back to rose. The Windows close button keeps the
   platform red `#c42b1c`.

## Consequences
- CheeseGit's dark grounds get a little darker and its warning turns orange; CheeseFM's a little lighter, and it gains
  Light and High contrast (already required by the standard); CheeseCAD's colours collapse into tokens.
- `docs/standards/theming.md` changes from "6–8 accents" to five.
- Next: the `CheeseSolutions.Theme` package (tokens as C# constants, contrast test), then
  `CheeseSolutions.Avalonia`'s theme resources, then one PR per app.
