# App icons and branding

**Status:** every app has a permanent icon. CheeseGit's (a 512 px PNG) was the first and set the style; CheeseCAD, CheeseFM, RiffRind (with an alternate), CheeseBoard and CheeseCommander came from an artist as raster images and were traced to SVG. CheeseGit's was traced too, from its PNG upscaled to 1024 px; tracing snapped it to the five roles (cream highlights instead of bright yellow).

## Icon language (MUST)
- **Concept**: a **cheese motif** (wedge, slice with holes, wheel, rind) combined with **one** domain glyph (a git branch, a CAD wireframe or caliper, a sound wave or note, a guitar pick or fret). There must be one clear idea per icon. Use no text and no letters, except a single initial if it is essential.
- **Palette**: five colour roles, shared by every icon:

  | Role | Colour | Used for |
  |---|---|---|
  | `body` | `#fccc41` | the cheese |
  | `rim` | `#e88a01` | its outline and the outlines of the cut-outs |
  | `shadow` | `#bd6b01` | the cheese's side and the shaded inside of holes |
  | `hole` | `#f69d04` | the holes |
  | `highlight` | `#f9e5ba` | the lit edge of holes and bites |

  The domain glyph is a **cut-out** (transparent), so it shows the background in both light and dark themes.
- **Shape**: a 1024×1024 canvas, **no margin**: the artwork (rim and shadow included) fills the canvas edge to edge along its longer side, centred along the other, so every app's icon looks the same size side by side (every app's does). A cheese silhouette with a rim, a bite on an edge (on the left, except CheeseBoard's at the top right), two to four holes, and the glyph cut out (CheeseCommander's silhouette, a folder, is itself the glyph, so nothing is cut out). Flat fills, no gradients, no photorealism, no drop shadows.
- **Legibility**: the icon must be recognizable at **32 px** (SHOULD at 16 px) and must read on both light and dark backgrounds. Check it at 16/32/64/256 before sign-off.
- **Consistency**: the same rim weight, hole style and palette roles, so the icons look like one family side by side.
- **Don't**: no emoji as an icon (CheeseCAD's 🧀 title-bar logo goes), no third-party logos (Git logo, Rocksmith, guitar brands), no stock art.

## Files
- Per app (MUST): a master `icon.svg`: plain SVG, no embedded raster images, every path's colour set by its role class in one `<style>` block. Where it lives follows the app's build (CheeseFM: `src/CheeseFM.UI/Assets/`; the others: `packaging/icon/`). `CheeseSolutions.Sdk` renders it to `.ico`, `.icns` and a 512 px `.png` at build time (`CheeseAppIcon`, [guide](../guides/sdk.md)) and fails the build if the SVG strays from this form. The SDK also embeds the `.png` as the Avalonia resource `Assets/icon.png`, so a rendered `icon.png` for the UI MUST NOT be committed; one MAY stay committed only where a build cannot take the SDK's output (e.g. Android resources, webOS).
- Hub `branding/`:
  - `sources/<app>.png`: the artist's raster originals, cleaned (opaque body, stray pixels removed) and fitted to 1024 px; `cheesegit.png` is CheeseGit's original 512 px icon upscaled. Keep them: they are what a re-trace starts from.
  - `trace-icon.py`: traces a source into the master SVG with the role palette and prints how far the result is from the source. It tells the roles apart by colour: if the source's rim is much darker than the `rim` role, it merges with `shadow` (CheeseCommander's did). CheeseCommander's SVG was instead redrawn from its source as plain arcs and lines, which also keeps large round corners smooth.
  - `riffrind/`: RiffRind's icons until its repo is migrated.
  - `cheesegit-reference.png` (copied from CheeseGit) and `icon-template.svg` (canvas edge, centre lines, placeholder).
- In-app: the window icon and About dialog use the app icon. The title bar may use a monochrome version.

## Process
1. Either the artist delivers a raster design, or the `design-icon` skill drafts 3–4 concepts in `work/icons/<app>/`.
2. For a raster design: clean it and fit it to 1024 px (`branding/sources/`), then run `branding/trace-icon.py`. Compare the render with the source on light and dark, and up close on fine details.
3. **The user's sign-off is required.**
4. Put the SVG in the app (see Files), point the window, desktop file and README header at it, and set `fleet.json` `icon: "permanent"`.
