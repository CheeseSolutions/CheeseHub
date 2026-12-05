# Repo layout and project structure

## Layout (SHOULD)
```
<Name>/
  <Name>.slnx                 # solution at the root, .slnx format
  global.json                 # SDK pin (+ msbuild-sdks once CheeseSolutions.Sdk exists)
  Directory.Build.props       # suite settings (later: a single import of CheeseSolutions.Sdk)
  Directory.Build.targets
  Directory.Packages.props    # CPM; later imports CheeseSolutions.Packages.props
  dotnet-tools.json           # vpk, later the cheese tool
  cheese.json                 # app manifest for the cheese tool (ids, RIDs, size budget, exceptions)
  .editorconfig .gitattributes .gitignore   # managed by cheese sync
  LICENSE  README.md  CLAUDE.md  CHANGELOG.md  THIRD-PARTY-NOTICES
  CONTRIBUTING.md  SECURITY.md  CODE_OF_CONDUCT.md   # from the hub's templates/ ({{App}} replaced)
  src/        <Name>.Core, <Name>.App, <Name>.Cli, other libraries
  tests/      <Name>.<Project>.Tests
  tools/      dev-only tools (IconGen until the SDK ships it, probes, benches)
  native/     native sources and build scripts (if any)
  packaging/  icon/icon.svg, linux/, flatpak/, aur/, winget/, homebrew/, macos/, windows/
  changes/unreleased/         # changelog fragments
  docs/       permanent docs (architecture.md, adr/, guides, screenshots/)
  work/       transient docs (plans, status, hand-overs)
  .github/    managed workflow wrappers, PR/issue templates
```
Put nothing else at the root. One-off scripts go in `tools/`, and the per-repo package and size scripts are replaced by the `cheese` tool.

## Projects (MUST)
- `<Name>.Core`: the headless domain, AOT-compatible (`IsAotCompatible`), no UI references. **This is the app's API** (R7). Larger apps split it into several domain libraries (`<Name>.Library`, `<Name>.Playback`), all with no UI references.
- `<Name>.App`: the UI. It only does composition, views and view models. Its `AssemblyName` is the product name (`CheeseGit`) or the lowercase executable name, consistently across the suite (the SDK will set this).
- `<Name>.Cli` (SHOULD): a command-line front end to the Core, used for scripting, automation and headless checks.
- Tests: one test project per production project that contains logic.
- Dependencies point inward only: App → Core, never the reverse. Each app's `docs/architecture.md` holds its layer diagram.

## Build settings (MUST)
- Central Package Management. No `Version=` on a `PackageReference`.
- Shared settings live in `Directory.Build.props`, not in each csproj: TFM, Nullable, warnings, AOT/trim warnings as errors, metadata, version (from the release tool).
- `global.json` pins the SDK with `rollForward: latestFeature`.
- `Version` is set only by the release tool (`-p:Version=`). The csproj keeps `0.0.0-dev`.
