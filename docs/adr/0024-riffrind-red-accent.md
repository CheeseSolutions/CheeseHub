# 0024 — A sixth suite accent, red, for RiffRind; its game look stays as domain tokens
**Status:** Accepted (2026-12-12)

## Context
RiffRind joined the suite with a look of its own ("Tolex", RiffRind `docs/ui-facelift.md` §4): near-black grounds,
cream type, one red accent (`#E0382D`), a cream amp control panel under titles, and gear drawn as gear (knobs, metal,
LEDs, pedal enclosures by effect type, string and player colours). ADR 0017 gives every app the zinc neutrals and one
of five accents; violet and teal were free, and none is red. The red of an amp's jewel light is part of RiffRind's
identity. `#E0382D` itself misses the contrast rule in dark (3.4:1 on the background, 4.2:1 under the accent
foreground; 4.5:1 required).

The user chose (2026-12-12, `work/decisions.md`): suite UI, the game look stays, red becomes a suite accent.

## Decision
- **Red** is the sixth suite accent (`theme/tokens.json`, `SuiteAccent.Red`): dark `#f5563d`, light `#bb301b`,
  high contrast `#f7806e` (hue 8°, a tomato red brighter than RiffRind's old one so that it passes ADR 0017's
  contrast rules in every variant, which the tests check). RiffRind uses it; no other app should.
- **Red and danger** are 8° apart in hue (rose and danger: 16°). Danger already MUST come with its icon or word, so
  that remains what tells them apart; RiffRind shows a failure with its word, never with a red mark alone.
- **RiffRind's UI** takes the neutrals, text, status colours, scrim and the accent tints from
  `CheeseSolutions.Theme` (an adapter to its `Vector4` colours). What stays RiffRind's own, as documented domain
  tokens in its `Theme.cs`: the cream panel and its text, the gear materials (knobs, metal, LEDs, readouts, cables,
  grill cloth, trim), the pedal colours by effect type and family, the string palette and the player seats.
- RiffRind has one variant (Dark) today; `theming.md` asks for at least Dark and Light. Whether RiffRind gets a
  Light variant or a recorded exception (a game drawn as dark gear) is **open** (`work/decisions.md`).

## Consequences
- `fleet.json` RiffRind `accent: red`; `theming.md`'s accent table gets the row.
- The hub release after this change carries the token; RiffRind adopts it in P4.
