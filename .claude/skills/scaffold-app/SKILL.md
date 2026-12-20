---
name: scaffold-app
description: Create a brand-new CheeseHub application repo that conforms to the standards from day one. Use when asked to start, scaffold, bootstrap or create a new Cheese app/tool, or "set up a new repo for X".
---

# Scaffold a new CheeseHub app

New apps start from the app template, `dotnet new cheese-app` (ADR 0019). The reference is
`docs/guides/template.md`; this skill is the order of work and the gates. Do one step at a time and report after each.

## 1. Name (gate: the user confirms)
- The name must relate to cheese (a cheese variety, dairy pun or cheese verb) unless the user gives a good reason; write it in
  `docs/apps/<app>.md` (`docs/standards/naming-branding.md`).
- Check that it is free:
  - `gh repo view CheeseSolutions/<App>` (should fail: not found)
  - nuget.org `CheeseSolutions.<App>` / `<App>`
  - Flathub `io.github.CheeseSolutions.<App>`
  - winget and AUR search
  - a quick web search for trademark clashes
- Show the forms the template derives: PascalCase `<App>`, binary `<app>`, env prefix `<APP>_`, app id
  `io.github.CheeseSolutions.<App>`, and the file extension if any.

## 2. Choices (gate: the user confirms)
- `--ui`: `avalonia`, or `custom` for another toolkit (SDL, Silk.NET, ...). Never pick it for the user.
- `--cli` (default true), `--accent` (a suite accent not yet taken in `fleet.json`, or the user's choice),
  `--categories`.
- Public or private at first (default private), and whether to create the GitHub repo now (`--repo false` if not).

## 3. Generate (the user runs it)
Creating an org repo is the user's step. Give them the exact command, run from the folder that holds the app repos
(`fleet.json` `localPath` is relative to the hub, so normally the hub's parent folder):
```sh
dotnet new install CheeseSolutions.Templates::<current hub version>
dotnet new cheese-app -n <App> --ui <ui> [--accent <Accent>] [--categories <Category>] [--public]
```
Then check the result:
- the first commit is signed off; `git status` is clean;
- `gh api repos/CheeseSolutions/<App>` exists with the expected visibility; `dotnet cheese repo check` passes;
- `dotnet build -c Release`, `dotnet test`, `dotnet cheese doctor --strict`.

## 4. Fill in and register (app repo changes: ask before each commit or push)
- Fill the `TODO`s (`grep -rn TODO`): summaries and descriptions, `CLAUDE.md`, `docs/architecture.md`.
- In the hub: add the app to `fleet.json` (`ui`, `accent`, `localPath`, `status`), write `docs/apps/<app>.md`, record the
  name and choices in `work/decisions.md`.

## 5. Protect (the user runs it)
Once the repo is public and the first CI on `main` is green (a private repo may get no macOS runners), the user runs
`dotnet cheese repo protect --exclude macos` then `dotnet cheese repo check`. macOS jobs are not required checks
(`docs/guides/repo-settings.md`). Compare with an existing app if anything looks off.
The user also adds the repo to the installation of two GitHub Apps: CheeseSolutions Renovate (`docs/guides/renovate.md`; the
template already has `renovate.json`) and CheeseSolutions Release (`docs/guides/release-app.md`).

## 6. Icon
Start the `design-icon` skill when the user is ready; the placeholder icon must be replaced before the first public
release.

## 7. First release (gates: access, merging, releasing and winget need the user's approval, each time)
Work through `docs/guides/template.md`, "Before the first public release", as a checklist in `work/migrations/<app>.md`:
access to the release App's variable and secret, complete third-party notices, real test minimums, store texts, a release dry
run, a nightly the user tested. Afterwards: the repo's description and homepage, the org profile, `fleet.json`, winget.

## If the template cannot do something
Do not hand-build an app beside the template. Change the template (`docs/guides/template.md`, "Changing the template"),
release it with the hub, and generate again; or ask the user to record an exception.
