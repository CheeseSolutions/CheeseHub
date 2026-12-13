# Repo layout and project structure

## Layout (SHOULD)
```
<Name>/
  <Name>.slnx                 # solution at the root, .slnx format
  global.json                 # .NET SDK pin + msbuild-sdks (CheeseSolutions.Sdk)
  Directory.Build.props       # imports CheeseSolutions.Sdk, then app settings
  Directory.Build.targets
  Directory.Packages.props    # CPM; imports CheeseSolutions.Packages.props
  dotnet-tools.json           # the cheese tool (CheeseSolutions.Build) and vpk
  cheese.json                 # app manifest for the cheese tool (ids, RIDs, size budget, exceptions)
  .editorconfig .gitattributes             # managed by cheese sync (.gitignore is the app's own)
  LICENSE  README.md  CLAUDE.md  CHANGELOG.md  THIRD-PARTY-NOTICES
  CONTRIBUTING.md  SECURITY.md  CODE_OF_CONDUCT.md   # from the hub's templates/ ({{App}} replaced)
  src/        <Name>.Core, <Name>.App, <Name>.Cli, other libraries
  tests/      <Name>.<Project>.Tests
  tools/      dev-only tools (probes, benches)
  native/     native sources and build scripts (if any)
  packaging/  icon/icon.svg, linux/, flatpak/, aur/, winget/, homebrew/, macos/, windows/
  changes/unreleased/         # changelog fragments; .gitkeep (hub-managed) keeps the folder
  docs/       permanent docs (architecture.md, adr/, guides, screenshots/)
  work/       transient docs (plans, status, hand-overs, the roadmap)
  .github/    workflow wrappers (ci, release, nightly), actions/cheese-native if the app has native code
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
- Shared settings come from `CheeseSolutions.Sdk` ([guide](../guides/sdk.md)), imported in `Directory.Build.props`; app-wide settings follow the import there, not in each csproj.
- `global.json` pins the SDK with `rollForward: latestFeature`.
- `Version` is set only by the release tool (`-p:Version=`): no csproj or props file sets it (a local build is the .NET default, 1.0.0).
