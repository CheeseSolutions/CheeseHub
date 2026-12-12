---
name: global-op
description: Perform one change across every CheeseHub app repo — package/Avalonia bump, .NET/C# upgrade, new lint or analyzer rule, managed-file update, CI change. Use when asked to do something "for all apps", "suite-wide", "across the fleet", or to roll out a hub SDK/tool/workflow version.
---

# Run a suite-wide operation

Run this from a **hub session** (the CheeseHub repo open, apps as siblings).

## 1. Define the op
- Pick a slug, e.g. `avalonia-12.3`, `net11`, `lint-ide0005`.
- Create `work/global-ops/<slug>.md` with:
  - **Goal**
  - **Exact change** (files, versions, rule ids)
  - **Verification** per app
  - **Rollout order**
  - **Per-app status table** (App | Branch | Build | Tests | PR | Notes)
- If the change belongs in the hub itself (the SDK package baseline, the `.editorconfig` master, reusable workflows), make it there first. Then each app's job is just to bump its pin (see `docs/guides/global-ops.md`).

## 2. Get the fleet
- Read `fleet.json` and take the apps whose `status` is not `archived`.
- In the hub: `dotnet run --project src/CheeseSolutions.Build -- fleet clone`, then `… fleet status --fetch`
  (`docs/guides/cheese-tool.md` → fleet). Every app must be on `main`, clean, not behind. **Fallback**, for each app:
  ```
  test -d ../<repo> || gh repo clone CheeseSolutions/<repo> ../<repo>
  git -C ../<repo> switch main && git -C ../<repo> pull --ff-only
  git -C ../<repo> status --short   # must be clean; stop and report if not
  ```

## 3. Apply, pilot first
Order: **CheeseGit** (the pilot, with the broadest tests), then the other apps in `fleet.json` order. Don't move past the pilot until it is green.

For each app:
1. `git -C ../<repo> switch -c hub/<slug>`
2. Apply the change.
   - Prefer bumping a pin: SDK version in `global.json`, `dotnet-tools.json`, CPM in `Directory.Packages.props`, workflow `@vN`.
   - Managed and community files: `dotnet cheese sync` (tool ≥ 0.4.0), then review the diff. **Fallback** for an app on an older tool: copy the file from the hub, keeping its `managed by CheeseHub` marker.
   - README blocks (badges, install, footer): `dotnet cheese readme` (tool ≥ 0.4.0). A hub-version bump PR runs both, so `doctor --strict` stays green.
3. Verify with `dotnet build -c Release` and `dotnet test`, plus the app-specific checks listed in its CLAUDE.md (snapshot mode, size budget).
4. If the change is visible to users (a runtime upgrade, a UI library bump), add `changes/unreleased/<slug>.md` with `type: changed`.
5. Commit with the message `<Op title> (CheeseHub global op <slug>)` and a DCO sign-off.
6. Update that app's row in the status table.

For a change that is the same in every app, skip the per-app branch and commit: make the edit on `main` in each
clone (by hand or with `… fleet run -- <command>`), verify, and let `fleet pr` (step 4) branch, commit and push.

## 4. Publish (approval gate)
After the user agrees, from the hub:
`dotnet run --project src/CheeseSolutions.Build -- fleet pr --branch hub/<slug> --title "<Op title>" --body-file <md>`
(the body links `work/global-ops/<slug>.md`; add `--trailer` lines for attribution). It opens one PR per app with
changes and never merges. New files are committed only when named with `--include <path>`; an app with any other
untracked file is skipped. Record the PR URLs. **Fallback:** `git push -u origin hub/<slug>` and `gh pr create` per app.

## 5. Close out
- Once every PR is merged, mark the op done.
- If the op set a new permanent rule, update the relevant `docs/standards/*.md` (or add an ADR).
- Prune `work/global-ops/<slug>.md` after a release cycle.

## Rolling out a hub release
A hub version bump is **not** a fleet op: after the user pushes the tag, `publish.yml` starts Renovate, which opens
"Update CheeseHub" in each app with `cheese sync` and `cheese readme` applied. Check each PR's diff and CI, then
merge with the user's OK. If the release added an **SDK default**, `doctor --strict` fails (`sdk-override`) until the
app's own copy is gone: commit the removal on each Renovate branch (`renovate/cheesehub`), build, and push with the
user's OK.

## Rules for specific op types
- **Lint rule:** introduce it in the hub `.editorconfig` at `suggestion` severity, fix every app, then raise it to `warning` (which becomes an error) in a second op.
- **Breaking upgrade:** spike it on the pilot first and write up the findings in the op file before touching the other apps.
- **Failure in one app:** don't block the rest. Mark that app `blocked` with the reason and continue.
