# winget

winget is the Windows package manager (`winget install CheeseSolutions.CheeseGit`). Its catalogue is the GitHub repo
`microsoft/winget-pkgs`: every version of every package is a set of YAML manifests added there by pull request, which
automated checks and a Microsoft moderator approve. Our manifests point at the Velopack `Setup.exe` assets of the
GitHub release, so winget installs the same per-user build as a manual download and Velopack keeps updating it.

## Files
- App repo: `packaging/winget/<WingetId>.yaml.in`, `.installer.yaml.in`, `.locale.en-US.yaml.in` (MUST for apps
  that ship on Windows). `cheese manifests` fills `@VERSION@`, `@DATE@`, `@SHA256_WIN_X64@`, `@SHA256_WIN_ARM64@`.
- App `release.yml`: `winget-id: <WingetId>` (the package identifier, `CheeseSolutions.<App>`).
- Hub `app-release.yml`: after a stable release, `winget-releaser` opens the update PR. Skipped without
  `WINGET_TOKEN` or `winget-id`, and never for nightlies.

## One-time setup (org, done once)
1. **Token.** As the maintainer: GitHub → Settings → Developer settings → Personal access tokens → **Tokens
   (classic)** → Generate. Scopes `public_repo` and `workflow`. Expiry 1 year; note the renewal date in
   `work/roadmap.md`. Fine-grained tokens and GitHub App tokens are not supported by `winget-releaser`
   (exception to ADR 0014).
2. **Secret.** `CheeseSolutions` → Settings → Secrets and variables → Actions → New organization secret
   `WINGET_TOKEN`, repository access limited to the app repos.
3. **Fork.** Fork `microsoft/winget-pkgs` into the `CheeseSolutions` org (the action's default `fork-user` is the
   repository owner). The action syncs the fork itself; with the `workflow` scope that never needs a hand.

## First version of each app (by hand, once per app)
`winget-releaser` only updates a package that is already in `winget-pkgs`; it copies the newest version's manifests.
So the first version is submitted by hand:
1. Fill the templates for the current stable release (the `manifests-v<version>` artifact of its release run, or
   `dotnet cheese manifests --version <v> <dir>` over the downloaded `Setup.exe` files).
2. Copy them to `manifests/c/CheeseSolutions/<App>/<version>/` in a branch of the fork and open a PR to
   `microsoft/winget-pkgs` (or use `wingetcreate submit`/`komac`). Optional local check on Windows:
   `winget validate <folder>` and `winget install --manifest <folder>`.
3. Wait for the checks and the moderator (usually days). Fix what the bot reports in the same PR.
4. Once merged, add `"winget": "<WingetId>"` to `cheese.json` → `channels` and run `cheese readme`.

From then on every stable release opens the next PR automatically.

## Updating behaviour
winget installs with Velopack's `Setup.exe` (per user, no admin), so the in-app updater stays on; `winget upgrade`
also works. Both see the same versions.
