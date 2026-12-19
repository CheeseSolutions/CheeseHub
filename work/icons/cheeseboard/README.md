# CheeseBoard icon: draft for sign-off

The user's raster design (2026-12-19): a square slice with a bite, two holes and a chip cut out. **Not signed off and
not in the app yet.** It replaces the four concepts in CheeseBoard's `work/icons/cheeseboard/`.

- `source.png`: the original, cleaned (stray colour in transparent pixels removed, cropped to the artwork, fitted to
  1024 px; the blended rim/shadow seam at the bite's two corners made sharp). Moves to `branding/sources/cheeseboard.png`.
- `icon.svg`: traced with `branding/trace-icon.py`, 13 paths in the five colour roles. CheeseBoard builds with it.
- `preview.png`: on white and dark, beside the other apps' icons (top: the trace fifth, the cleaned source last), then
  CheeseGit and CheeseBoard at 16, 32, 64 and 128 px, then CheeseBoard's 16 and 32 px enlarged.

Against `docs/standards/icons-branding.md`:
- The bite is at the **top right**; the standard and the other four icons have it on the left. Mirroring the image would
  also flip the light (every icon is lit the same way), so it would need a redraw. The user decides.
- Reads as a chip from 32 px up; at 16 px the pins merge into a square hole (16 px is a SHOULD).
