# App icons and branding

**Status:** only **CheeseGit** has a permanent icon, and it is the style reference. CheeseCAD, CheeseFM (formerly LocalFM) and RiffRind need real icons designed (P1). Each one is a gate before that app's first public release.

## Icon language (MUST)
- **Concept**: a **cheese motif** (wedge, slice with holes, wheel, rind) combined with **one** domain glyph (a git branch, a CAD wireframe or caliper, a sound wave or note, a guitar pick or fret). There must be one clear idea per icon. Use no text and no letters, except a single initial if it is essential.
- **Palette**: the cheese amber family `#f7d774` / `#f59e0b` / `#e9b93c` / `#c9952a` for the cheese, with the domain glyph in a single contrasting tone (dark zinc `#27272a` or white) or the app's documented accent.
- **Shape**: a 1024×1024 canvas with an 80 px safe margin. Use simple shapes, flat fills and at most one subtle gradient. Do not use photorealism or drop shadows on the master.
- **Legibility**: the icon must be recognizable at **16 and 32 px** and must read on both light and dark backgrounds. Check it at 16/32/64/256 before sign-off.
- **Consistency**: the same perspective and stroke weight as CheeseGit's icon, so the icons look like one family side by side.
- **Don't**: no emoji as an icon (CheeseCAD's 🧀 title-bar logo goes), no third-party logos (Git logo, Rocksmith, guitar brands), no stock art.

## Files
- Per app: a master `packaging/icon/icon.svg` (plain SVG, no embedded raster images). For now `icon.png` (1024) can be exported from the SVG; later the SDK IconGen task creates `.ico`, `.icns`, the PNG sizes and the Linux hicolor set at build time. Generated sizes are not committed.
- Hub `branding/`: `cheesegit-reference.png` (copied from CheeseGit), `icon-template.svg` (grid, safe area, placeholder), and the suite mark (later).
- In-app: the window icon and About dialog use the app icon. The title bar may use a monochrome version.

## Process
1. Run the `design-icon` skill, which creates 3–4 concepts in `work/icons/<app>/` with previews.
2. The user picks one or asks for changes. **The user's sign-off is required.**
3. Put the final file in the app's `packaging/icon/icon.svg`, then update the README header and `fleet.json` `icon: "permanent"`.
