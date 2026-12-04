# Open decisions

Never act on an open decision; ask the user. Once one is decided, move it to **Decided** and record it in an ADR or standard.

| # | Decision | Options / recommendation | Blocks |
|---|---|---|---|
| D3 | Accent policy | A: one amber accent for every app · **B (recommended): curated per-app accents, amber kept as the suite brand colour** · C: free choice. Details are in the 2026-12-04 discussion summary below | theme tokens (P4), icon palettes |
| D6 | Windows signing | ship unsigned now; **recommended:** apply to the SignPath Foundation once the repos are public under the org with a release workflow; fallback: a Certum open-source certificate. See `docs/guides/signing.md` | Windows release polish (P6) |
| D10 | Icons for CheeseCAD and CheeseFM | pick from `design-icon` concepts | each app's first public release |
| D11 | CheeseCAD CLI name | rename `cheese` → `cheesecad` (recommended: avoids clashing with the `dotnet cheese` tool) or keep | CheeseCAD P1 |

### On hold: RiffRind (formerly FretBuzz)
**Postponed by the user (2026-12-04)** until they are at their main work PC. Do not touch the RiffRind repo or its items until the user resumes.
- D7: legal review of the Rocksmith PSARC decryption and `rocksmith-keys.json`.
- D9: license for the plugin SDK (MIT recommended) plus a GPL plugin exception.
- The mechanical rename, relicensing, repo move and icon.

### Accent policy: options in detail (D3)
- **A. One suite accent (amber `#f59e0b`) everywhere.** The apps look most alike, and only the icon and name tell them apart. Two problems:
  - the accent equals the warning colour, which CheeseGit already shows (dark warning `#f59e0b`), so warnings and primary actions look the same;
  - a music player and a CAD tool would both be orange-heavy.
- **B. Curated per-app accent from a suite palette (Microsoft Office model: Word blue, Excel green).**
  - **Shared:** neutrals, semantic colours, typography and layout. The hub defines 6–8 accents, each checked for contrast in light, dark and high contrast. Each app picks one, and the amber family stays the brand colour (icons, website, CheeseGit's accent).
  - **Example:** CheeseGit amber, CheeseCAD blue (`#5AAAFF` family, already in use), CheeseFM rose (`#E0567A` family, already in use, with album tinting as a documented dynamic mode).
  - **Change needed:** warning moves to a distinct orange or yellow so it never matches an accent.
- **C. Free choice per app.** This leads to drift and is not recommended.

## Decided
| Date | Decision | Where recorded |
|---|---|---|
| 2026-12-04 | Org `CheeseSolutions`, GitHub primary, Codeberg dropped | ADR 0001 |
| 2026-12-04 | GPL-3.0-or-later, DCO, no CLA | ADR 0002 |
| 2026-12-04 | C# `cheese` dotnet tool for build logic | ADR 0003 |
| 2026-12-04 | Changelog fragments, trunk, nightly + manual stable | ADR 0004 |
| 2026-12-04 | AI workflow: both app and hub sessions | ADR 0009 |
| 2026-12-04 | FretBuzz → RiffRind (work on hold) | fleet.json |
| 2026-12-04 | D1: LocalFM → **CheeseFM** | fleet.json, docs/apps/cheesefm.md |
| 2026-12-04 | D2: CheeseCAD `.cheese` → **`.cheesecad`** | docs/apps/cheesecad.md |
| 2026-12-04 | D4: **drop** `this.` qualification suite-wide | docs/standards/coding.md |
| 2026-12-04 | D5: no Apple Developer Program for now; macOS ships ad-hoc signed and not notarized | docs/standards/packaging-distribution.md |
| 2026-12-04 | D8: package maintainer contact = Peter Lenkefi \<lenkefi.peti@gmail.com\> until a role address exists | docs/standards/naming-branding.md |
