---
name: assess-app
description: Assess an existing or candidate application against the CheeseHub standards and write work/assessments/<app>.md. Use when asked to assess, audit, evaluate or "check conformance" of an app, before migrating software into CheeseHub, or when docs/apps/<app>.md looks stale.
---

# Assess an app against CheeseHub standards

Output: `work/assessments/<app>.md` in the **hub** repo. Read-only on the app repo.

## 0. Locate things (no memory needed)
1. Hub root = the repo containing `fleet.json` and `docs/standards/`. If you run from an app repo with the hub plugin, the hub is usually `../CheeseHub`; if it isn't there, ask the user for the path.
2. App repo = the app's `localPath` in `fleet.json` (relative to the hub), or the path the user gives you. For a new candidate that isn't listed in `fleet.json` yet, use the path the user gives you.
3. Read `docs/standards/requirements.md` first. It is the list of areas and their MUST/SHOULD/MAY. Then read each topic file when you assess that area.
4. Run `dotnet cheese doctor --format md` in the app (if `dotnet tool list` there shows `cheesesolutions.build`), otherwise from the hub: `dotnet run --project src/CheeseSolutions.Build -- doctor <localPath> --format md`, and use its output as the starting point. Doctor checks only what the files show; the inspection below covers the rest.

## 1. Inspect each area
| Area | Look at | Grep / commands |
|---|---|---|
| Name/branding | README, csproj `AssemblyName`, window titles | `grep -rIi "<oldname>" --exclude-dir={.git,bin,obj} \| wc -l`; break counts down by file type |
| License | `LICENSE`, `*.props` `PackageLicenseExpression`, SPDX headers, third-party dirs | `grep -rl "SPDX-License-Identifier"`; `ls third_party native/*/` |
| Remote/org | `.git/config` | `git -C <app> remote -v` |
| App id | packaging `*.desktop`, `*.metainfo.xml`, flatpak yml, props | `grep -rE "io\.github\.\|[a-z]+\.[a-z]+\.[A-Z][A-Za-z]+" packaging *.props` |
| Platforms | CI matrix, RIDs, platform-specific projects | `grep -rE "RuntimeIdentifier\|runs-on\|-r (linux\|win\|osx)"` |
| .NET / C# | `global.json`, `Directory.Build.props`, csproj `TargetFramework`, `LangVersion` | `grep -r "TargetFramework\|LangVersion" --include=*.props --include=*.csproj` |
| AOT / size | `PublishAot`, `IsAotCompatible`, `PublishTrimmed`, size budget files | `grep -r "PublishAot\|IsAotCompatible\|PublishTrimmed"` |
| CPM / props | `Directory.Packages.props`, `Version=` in csproj | `grep -r 'PackageReference.*Version=' --include=*.csproj` (inline versions = gap) |
| Layering / headless API | `.slnx` project list, ProjectReferences | Domain must not reference UI: `grep -r "Avalonia" src/*Core*/*.csproj` |
| Repo layout | top-level tree | compare with `docs/standards/repo-layout.md` |
| Coding conventions | `.editorconfig`, `TreatWarningsAsErrors`, `AnalysisLevel`, `Nullable`, analyzers | `dotnet format --verify-no-changes` (report the count, don't fix) |
| Tests | test csproj packages | `grep -rh "xunit\|TUnit\|MSTest\|NUnit\|Headless" tests/**/*.csproj Directory.Packages.props` |
| Theme | XAML resources, palette code, hard-coded colours | `grep -rEn "#[0-9A-Fa-f]{6}\b\|Color\.FromRgb\|new Vector4\(" src --include=*.cs --include=*.axaml \| wc -l` |
| Icon | `packaging/icon/icon.svg`, `Assets/icon.*` | Is it permanent (user-confirmed), a placeholder, or missing? Only the user can tell you it's final. |
| README | `README.md` | Check sections in order against `docs/standards/readme.md` |
| Updater | Velopack refs, update code | `grep -rn "Velopack\|UpdateManager"` |
| CI / release | `.github/workflows/*` | list triggers, matrix, artifacts, signing, release creation |
| Changelog / versioning | `CHANGELOG.md`, `changes/`, `<Version>` | `git tag --list \| tail`, `grep -r "<Version>"` |
| Config location | settings/paths code | `grep -rn "SpecialFolder\|XDG_\|APPDATA\|Application Support"` |
| Custom identifiers | file extensions, MIME, URL schemes, env vars, native ABI prefixes, analyzer ids, IPC/audio client names | `grep -rhoE "[A-Z][A-Z0-9]+_[A-Z_]+" --include=*.cs \| sort \| uniq -c \| sort -rn \| head`; `grep -rn "\.Extensions\|FileTypeFilter\|mime"` |
| Docs | `docs/`, build/run/test instructions per OS | Are Linux, Windows and macOS each covered? |
| AI docs | `CLAUDE.md`, `.claude/` | Size; is it permanent knowledge or transient status? |
| Metadata | Authors, Company, Copyright, icon, desktop file | `grep -r "Authors\|Copyright\|Company"` |

## 2. Write the assessment
Use this template:

```markdown
# Assessment: <App> (<old name if renaming>)
App · repo path · remote · date (YYYY-MM-DD) · assessor (model/session)

<one-line summary>

| Area | Current state | Target | Severity |
|---|---|---|---|
| … | concrete facts with paths | link to docs/standards/<topic>.md | Blocker / Major / Minor / OK |

## Immediate actions (identity — do first)
## Migration backlog (ordered)
## Documented exceptions to propose
## Risks (legal, technical, user data)
```

Severity guide:
- **Blocker**: identity, license or legal issues; anything that gets more expensive after the next release.
- **Major**: a missing MUST.
- **Minor**: a missing SHOULD or MAY.
- **OK**: conforms.

## 3. Follow-ups
- If the assessment is new, also create or refresh `work/migrations/<app>.md` (a checklist grouped by phase P1–P6, one PR per item) and `docs/apps/<app>.md` (a short, permanent profile).
- Add any decision only the user can make to `work/decisions.md`.
- Do not edit the app repo during an assessment.
