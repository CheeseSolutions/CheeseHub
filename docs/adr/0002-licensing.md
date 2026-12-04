# 0002 — GPL-3.0-or-later, DCO, no CLA
**Status:** Accepted (2026-12-04)

## Context
The suite rule is "once open source, always open source". Today the apps are MIT (CheeseGit, LocalFM, FretBuzz) and LGPL-2.1+ (CheeseCAD). Their dependencies include LGPL FFmpeg, LGPL OCCT and LGPL PlaneGCS.

## Decision
- Apps are licensed **GPL-3.0-or-later**.
- Libraries meant for third parties (plugin SDKs) use LGPL-3.0-or-later or MIT. A host app that loads plugins adds a GPLv3 §7 plugin exception.
- Contributions use a DCO sign-off. There is **no CLA**.

## Consequences
- The sole author relicenses each app during its migration.
- LGPL dependencies stay dynamically linked.
- Binaries ship THIRD-PARTY-NOTICES.
- CheeseCAD's ADR 0006 must be updated.
