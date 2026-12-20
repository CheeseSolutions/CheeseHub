# Global operations

A global operation is one change applied to every app: bumping a package, upgrading .NET, adding a lint rule, changing CI.

## The mechanism
Everything shared reaches an app as a **pinned version**, and an app changes only when a PR in that app bumps the pin. The app's own CI then proves the bump works.

| Shared thing | Where an app pins it | Bumped by |
|---|---|---|
| MSBuild SDK `CheeseSolutions.Sdk` (props/targets, package baseline, IconGen; [guide](sdk.md)) | `global.json` → `msbuild-sdks` | Renovate PR |
| `cheese` build tool | `dotnet-tools.json` | Renovate PR |
| Runtime libraries (`CheeseSolutions.Theme`, `.Updater`, …) | `Directory.Packages.props` (CPM) | Renovate PR |
| Reusable workflows | `uses: CheeseSolutions/CheeseHub/.github/workflows/app-ci.yml@vX.Y.Z` | Renovate PR, together with the SDK and tool pins (ADR 0014) |
| Managed files (`.editorconfig`, `.gitattributes`, `dco.yml`, `nightly.yml`, `nightly-watch.yml`, CONTRIBUTING, SECURITY, CODE_OF_CONDUCT) | the files themselves (`nightly.yml` and `nightly-watch.yml` carry the hub version) | `dotnet cheese sync` (Renovate's post-upgrade task in the hub bump PR) |
| .NET SDK | `global.json` `sdk.version` | global op |

- All hub packages release in **lockstep** (one version number).
- **Renovate** (self-hosted in the hub, [guide](renovate.md)) runs on every org repo that has a `renovate.json`: app repos extend `renovate/app.json` (which also runs `cheese sync` and `cheese readme` in each hub bump PR), other repos `renovate/default.json`.
- **`cheese fleet`** ([cheese-tool.md](cheese-tool.md#fleet), run in the hub) reads `fleet.json`: `clone`, `status` (branch, changes, hub pins, open PRs), `run -- <command>` in every app, and `pr` (branch, signed-off commit, push, PR per app; never merges), for changes that are not a simple version bump.
- **AI:** the `global-op` skill is the playbook, and `work/global-ops/<slug>.md` tracks progress. Fallback commands are in the skill.

- **A hub release reaches the apps by itself:** `publish.yml` waits until nuget.org lists it, then starts Renovate,
  which opens one "Update CheeseHub" PR per app (all pins, `cheese sync` and `cheese readme` applied). Merges need the
  user's OK.
- **A new SDK default is a breaking change for the apps (SHOULD be avoided in a plain bump):** `cheese doctor --strict`
  reports an app's own copy of a setting the SDK now sets (`sdk-override`), so CI fails until the copy goes. Either
  remove the app copies in the same bump PRs (a commit on each Renovate branch), or run a global op
  that removes them before the release.

Rollout order is always **CheeseGit pilot first**, then the rest. A failure in one app does not block the others: it is recorded as `blocked`.

## Worked examples

### Bump Avalonia (e.g. 12.2 → 12.3)
1. In the hub, edit `src/CheeseSolutions.Sdk/Sdk/CheeseSolutions.Packages.props` (Avalonia.*, Avalonia.Headless.XUnit), run the hub tests and release SDK `vX.Y+1`.
2. Renovate opens "Update CheeseSolutions.Sdk to X.Y+1" in each app.
3. Each app's CI runs the build, the tests (headless UI included) and a snapshot.
4. Merge CheeseGit first. Fix any breakage there, and if the fix belongs in a shared package, release the hub again.
5. Merge the remaining PRs. Apps that move Avalonia with `PackageVersion Update` (doctor `package-override`) get a manual follow-up.

### Upgrade .NET (e.g. net10 → net11)
1. Spike on CheeseGit:
   - `global.json` `11.0.100`; `TargetFramework net11.0`; remove `LangVersion`.
   - Check AOT publish and the size budget; check that Avalonia and Velopack work.
   - Write the findings in `work/global-ops/net11.md`.
2. Move the TFM and SDK baseline into the hub SDK, then release.
3. Run the `global-op` skill: bump `global.json` and the SDK pin, build, test, AOT publish for each RID in CI, and add a fragment `type: changed`, "Runs on .NET 11".
4. Update `docs/standards/requirements.md` and `coding.md` with the new baseline.

### Introduce a lint rule (e.g. IDE0005 unused usings)
1. Add `dotnet_diagnostic.IDE0005.severity = suggestion` to the hub `.editorconfig` and release (via `cheese sync` in the SDK bump).
2. Global op "fix IDE0005": `dotnet format style --diagnostics IDE0005` in each app, then a PR per app.
3. Once every app is clean, run a second op that raises the severity to `warning`. Warnings are errors in the suite, so this is now enforced.
4. Document the rule in `docs/standards/coding.md`.
