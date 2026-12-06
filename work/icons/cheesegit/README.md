# CheeseGit icon: traced SVG (signed off by the user 2026-12-06; delete this folder once CheeseGit's icon PR is merged)

- `icon.svg`: CheeseGit's 512 px icon (`branding/cheesegit-reference.png`, = the app's `Assets/icon.png`), upscaled
  to `branding/sources/cheesegit.png` and traced with `branding/trace-icon.py` (2026-12-06). 17 paths, 4 roles
  (body, rim, hole, highlight; the original has no shadow tone).
- What changes against the PNG: the shapes match; the colours snap to the suite roles. The body is a touch less
  saturated (`#fdcd30` → `#fccc41`), and the hole highlights go from bright yellow (`#fde87b`) to the suite's cream
  (`#f9e5ba`), as in CheeseCAD and CheeseFM. Mean difference 7.6 (others: ~1.9), almost all of it that colour shift.
- `compare.png`: PNG (left) and SVG (right) on light and dark. `sizes.png`: 16/32/64/256 px, rows: PNG and SVG on
  light, then on dark.
- After sign-off: move to `branding/` as needed, put `icon.svg` in CheeseGit (master icon; IconGen renders from it
  once the SDK task exists, step 6), update `docs/standards/icons-branding.md` ("no SVG yet").
