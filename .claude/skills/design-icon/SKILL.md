---
name: design-icon
description: Draft and iterate on an app icon following the CheeseHub icon language. Use when an app needs an icon (placeholder or missing), when asked to design/redesign/propose an app icon or logo, or before an app's first public release.
---

# Design an app icon

Read `docs/standards/icons-branding.md` first; it is the style guide. Use CheeseGit's icon in the hub `branding/` folder as the style reference.

**The user signs off on every icon.** Never copy a concept into an app as final without an explicit "yes, this one".

## 1. Brief
- Get the app's final name and one-line purpose from `fleet.json` and `docs/apps/<app>.md`.
- Pick one domain glyph (e.g. CAD → caliper or cube, music player → note or vinyl, guitar → pick or fret).
- Combine it with the cheese motif: wedge silhouette, holes, rind.
- Constraints:
  - Start from the shared template `branding/icon-template.svg` (1024 canvas; the artwork fills it edge to edge along its longer side, no margin).
  - Use only the five colour roles of `docs/standards/icons-branding.md` (Palette), each as a role class in one `<style>` block.
  - It must read at 16 px. Avoid text, fine detail and thin strokes below 1/32 of the canvas.

## 2. Concepts
- Write 3–4 distinct SVGs to `work/icons/<app>/concept-<n>.svg`, each with a one-line rationale in `work/icons/<app>/README.md`.
- Vary the composition (glyph inside the wedge, wedge forming the glyph, glyph cut from the holes), not just the colours.
- Use hand-written SVG with plain paths and solid fills. No external fonts, filters or raster images.

## 3. Previews
- Render PNGs at 16, 32, 64 and 256 px on both light (#ffffff) and dark (#18181b) backgrounds.
- Renderer, in order of preference:
  1. `rsvg-convert -w N`
  2. `magick -background none -resize NxN`
  3. `inkscape --export-width=N`
  4. A small `dotnet run` script using SkiaSharp + Svg.Skia
- If none is available, say so and show the SVGs only.
- Build `work/icons/<app>/preview.html` with a grid of every size against both backgrounds, so the user can compare.

## 4. Iterate
- Show the concepts to the user and ask which to pursue. Apply the requested changes as `concept-<n>-v2.svg` and so on.
- Check legibility at 16 px every round.

## 5. Finalize (only after explicit sign-off)
1. Copy the chosen SVG to the app's `packaging/icon/icon.svg`, replacing the placeholder.
2. Remove any old icon assets the IconGen build step now generates (png/ico/icns). Keep only the master.
3. Build the app and check the generated icons and the window and taskbar icon.
4. Record the decision in `work/decisions.md` (date, chosen concept) and update `docs/apps/<app>.md`.
5. Add a changelog fragment: `type: changed`, "New app icon".
