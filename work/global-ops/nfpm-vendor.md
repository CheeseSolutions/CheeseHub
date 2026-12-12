# Global op: nfpm-vendor

- **Goal:** the .deb/.rpm vendor names the project, not a person (audit 2026-12-11 §2; naming-branding).
- **Exact change:** `packaging/linux/nfpm.yaml` `vendor: Peter Lenkefi` → `vendor: CheeseSolutions contributors`
  (the template already had it since hub 0.15.0). The maintainer contact is unchanged.
- **How:** `sed` in the three clones, `cheese fleet pr --branch hub/nfpm-vendor`, label `no-changelog`.
- **Done 2026-12-12.**
- **Verification:** PR CI green; the next release's .deb/.rpm show the new vendor.
- **Flatpak sockets** (same audit item, decided 2026-12-12): sockets follow the backend; the apps already match
  (CheeseFM `x11`; CheeseCAD `wayland` + `fallback-x11`; CheeseGit both, the user picks), so only the template changed
  (`x11` only; hub commit).

| App | Branch | PR | Notes |
|---|---|---|---|
| CheeseGit | `hub/nfpm-vendor` | CheeseGit#69 | merged `bb38e5c` |
| CheeseFM | `hub/nfpm-vendor` | CheeseFM#55 | merged `eea4201` |
| CheeseCAD | `hub/nfpm-vendor` | CheeseCAD#51 | merged `b54aca7` |
