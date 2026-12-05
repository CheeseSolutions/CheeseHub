# Licensing

Goal: once a CheeseHub app is open source, it stays open source.

- **MUST**: apps are licensed **GPL-3.0-or-later**. The `LICENSE` file contains the verbatim GPL-3.0 text, and the README and package metadata say `GPL-3.0-or-later`.
- **MUST**: libraries meant for third parties to link against (plugin SDKs, theme tokens if published for others) use **LGPL-3.0-or-later** or **MIT**. When an app loads plugins in-process, it adds a **GPL plugin exception** (an additional permission under GPLv3 §7) so plugins built only on the SDK may use any license.
- **MUST**: suite libraries consumed only by our apps (CheeseSolutions.*) are GPL-3.0-or-later unless an ADR says otherwise.
- **MUST**: contributions use a **DCO** sign-off (`git commit -s`). **No CLA.** A CLA would let someone relicense the code as closed source later.
- **MUST**: the managed `dco.yml` workflow checks every PR, and branch protection requires its `dco` check ([ADR 0011](../adr/0011-dco-check.md)).
- **SHOULD**: source files carry `// SPDX-License-Identifier: GPL-3.0-or-later`, added through the template and `cheese sync`, never by hand.
- **MUST**: dependencies are GPL-3.0-compatible (MIT, BSD, Apache-2.0, ISC, MPL-2.0, LGPL, OFL for fonts). **No** GPL-2.0-only code and no proprietary or no-commercial licenses.
- **MUST**: distributed binaries include a `THIRD-PARTY-NOTICES` file listing every bundled component and its license text. LGPL components (FFmpeg, OCCT) stay dynamically linked and replaceable.

## Relicensing an existing app
- Only the copyright holders can relicense. Today every app has a single author, so relicensing needs only that author's decision, recorded in the migration's PR.
- MIT → GPL-3.0 and LGPL-2.1-or-later → GPL-3.0-or-later are both allowed for the author. Third-party MIT or LGPL code keeps its own notice.
- Steps:
  1. Replace `LICENSE`.
  2. Update the package metadata.
  3. Update the README badge and section.
  4. Add `THIRD-PARTY-NOTICES`.
  5. Update ADRs that mention the license (CheeseCAD ADR 0006).
  6. Note the change in the changelog.
