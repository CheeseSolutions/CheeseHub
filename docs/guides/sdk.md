# CheeseSolutions.Sdk

The suite's MSBuild SDK ([ADR 0012](../adr/0012-sdk-package.md)). One NuGet package holds:
- `Sdk/Sdk.props`: the build settings of [coding.md](../standards/coding.md) and the metadata of [naming-branding.md](../standards/naming-branding.md);
- `Sdk/Sdk.targets`: metadata derived from `CheeseAppName`, the generated `CheeseApp` class, the licence files of the app, symbols out of the publish, and IconGen;
- `Sdk/CheeseSolutions.Packages.props`: the package baseline (CPM);
- `tools/icongen/`: IconGen, run by the build.

Source: `src/CheeseSolutions.Sdk/` and `src/CheeseSolutions.IconGen/` in the hub.

## Using it in an app (MUST once an app is on the SDK)
`global.json` pins the version (Renovate bumps it):
```json
{
  "sdk": { "version": "11.0.100", "rollForward": "latestFeature" },
  "test": { "runner": "Microsoft.Testing.Platform" },
  "msbuild-sdks": { "CheeseSolutions.Sdk": "0.1.0" }
}
```
`Directory.Build.props`: the SDK first, then the app's own settings, which override it:
```xml
<Project>
  <Import Project="Sdk.props" Sdk="CheeseSolutions.Sdk" />
  <PropertyGroup>
    <CheeseAppName>CheeseGit</CheeseAppName>
  </PropertyGroup>
</Project>
```
`Directory.Build.targets`:
```xml
<Project>
  <Import Project="Sdk.targets" Sdk="CheeseSolutions.Sdk" />
</Project>
```
`Directory.Packages.props`: the baseline, then the app's own packages:
```xml
<Project>
  <Import Project="CheeseSolutions.Packages.props" Sdk="CheeseSolutions.Sdk" />
  <ItemGroup>
    <PackageVersion Include="TextMateSharp.Grammars" Version="2.0.4" />
  </ItemGroup>
</Project>
```
- The baseline pins the hub's runtime packages (`CheeseSolutions.Platform`, `.Updater`, `.Updater.Velopack`, `.Theme`,
  `.Avalonia`, `.Avalonia.Desktop`) to the SDK's own version (`$(CheeseSolutionsVersion)`, written into the package at
  pack time): an app adds
  `<PackageReference Include="CheeseSolutions.Platform" />` without a version.
- `-p:CheeseUpdater=false` (cheese.json `distroProperties`, for builds a package manager updates) defines `NO_UPDATER`
  and stamps assembly metadata that `CheeseSolutions.Updater` reads, so the build only shows the update notice.
- A package in the baseline MUST NOT get its own `PackageVersion Include` (duplicate, NU1506). To deviate, use `PackageVersion Update="X" Version="…"` and write the reason next to it.
- An override of an SDK setting after the import is an exception: give the reason in a comment and as an exception in `cheese.json` (`cheese doctor` reports it; [cheese-tool.md](cheese-tool.md)).

## What it sets
| Property | Value |
|---|---|
| `TargetFramework` | `net11.0` |
| `ImplicitUsings`, `Nullable` | `enable` |
| `TreatWarningsAsErrors`, `EnforceCodeStyleInBuild` | `true` |
| `AnalysisLevel` | `latest-recommended` |
| `InvariantGlobalization` | `true` |
| `DebugType` | `embedded` |
| `ManagePackageVersionsCentrally` | `true` |
| `CopyOutputSymbolsToPublishDirectory` | `false`, and no `.pdb` in the publish (from 0.10.1): the folder is packaged as is, so the size budget measures what ships. On Windows, NuGet's native assets (`libSkiaSharp.pdb`, 82 MB) and Native AOT's program `.pdb` added ~100 MB |
| `UseLdClassicXCodeLinker` | `false`: Native AOT on macOS uses Apple's current linker; `ld_classic` fails osx-x64 on .NET 11 |
| `StripSymbols` | `true` (from 0.15.0): Native AOT binaries without their symbol table |
| `AvaloniaUseCompiledBindingsByDefault`, `BuiltInComInteropSupport` | `true`, `false` (from 0.15.0): compiled bindings, no built-in COM interop (Native AOT); nothing without Avalonia |
| Licence files | from 0.15.0, the app (`WinExe`, not a test project) gets the repo root's `LICENSE` and `THIRD-PARTY-NOTICES.md` in its output and publish folders (R3). A copy the csproj still lists is replaced, not doubled; `CheeseShipLicenses=false` turns it off. The repo root is the folder of `global.json` (`CheeseRepoRoot`) |
| `Company`, `Authors`, `PackageLicenseExpression` | `CheeseSolutions`, `CheeseSolutions contributors`, `GPL-3.0-or-later` |
| `Product`, `Copyright`, `RepositoryUrl` | from `CheeseAppName` (`RepositoryUrl` from `CheeseAppRepository`), unless the project sets them |
| `CheeseAppId`, `CheeseAppRepository` | `io.github.CheeseSolutions.<CheeseAppName>`, `CheeseSolutions/<CheeseAppName>` (from 0.16.0), unless `Directory.Build.props` sets them |

CA1707 (underscores in test names) is off for `tests/**` in the managed `.editorconfig`, not in the SDK.

## The app's identity in code (from 0.16.0)
The build generates `obj/.../CheeseApp.g.cs`: a static class `CheeseApp` in the project's `RootNamespace` with these
constants, so no app writes them by hand (MUST: use them instead of copies):

| Member | From |
|---|---|
| `Name` | `CheeseAppName` |
| `Id` | `CheeseAppId`: desktop file, AppStream, macOS bundle id, X11 `WM_CLASS`, Wayland app id |
| `Repository` | `CheeseAppRepository` (`owner/name`) |
| `Version` | `Version` without build metadata (`1.2.3`, `1.2.3-nightly.20261212`; `1.0.0` in a local build) |
| `Summary`, `Categories`, `Keywords` | the AppStream metainfo (`packaging/linux/<CheeseAppId>.metainfo.xml`, or `CheeseMetainfo`), from 0.19.0; categories and keywords each end in `;` |
| `GenericName` | the desktop file's `GenericName=` (`packaging/linux/<CheeseAppId>.desktop`, or `CheeseDesktopFile`), from 0.19.0 |

The last four are empty without those files. An AppImage's own launcher entry is
`new DesktopEntryInfo(CheeseApp.Id, CheeseApp.Id + ".desktop", CheeseApp.Name, CheeseApp.GenericName, CheeseApp.Summary, CheeseApp.Categories, CheeseApp.Keywords)`,
the same text as its packages (R31).

`CheeseAppInfo` picks where: `internal` (the default in `Exe`/`WinExe` projects that are not test projects), `public`
(a shared library the other projects read it from; set `false` in the executables then) or `false`. The updater's
options are one line: `new UpdaterOptions(CheeseApp.Name, CheeseApp.Repository, CheeseApp.Version)`.
`cheese doctor` reports a `cheese.json` `app.id` that differs from `CheeseAppId` (`app-id`).

## IconGen
Set `CheeseAppIcon` in the project that produces the app's executable:
```xml
<PropertyGroup>
  <CheeseAppIcon>$(MSBuildThisFileDirectory)../../packaging/icon/icon.svg</CheeseAppIcon>
</PropertyGroup>
```
Before `CoreCompile` (and Avalonia's resource step), the build writes `obj/<AssemblyName>.ico`, `.icns` and `.png` (512 px), and sets `ApplicationIcon` to the `.ico` unless the project sets one. The files are build outputs: do not commit them.
- From 0.16.0 the `.png` is also an Avalonia resource, `avares://<AssemblyName>/Assets/icon.png` (`CheeseSolutions.Avalonia` `AppIcon.Bitmap()` / `Open()` / `Uri()`, or that URI in XAML). It replaces an `Assets/icon.png` the project lists itself; an app MUST NOT commit a rendered copy for its UI. `CheeseEmbedAppIcon=false` turns it off.
- The source is the master `icon.svg` in the plain form of [icons-branding.md](../standards/icons-branding.md): a square `viewBox`, one `<style>` block of `.role { fill: #rrggbb; }` rules, and `<path d class>` elements. Anything else fails the build (`CHEESE0002`), so a master that strays from the standard is caught. A `.png` source also works (never upscaled), for apps without an SVG master yet.
- IconGen runs on the `dotnet` that runs the build. The package carries Skia natives for linux-x64, linux-arm64, osx, win-x64 and win-arm64 build hosts.

## Developing the SDK
```sh
dotnet build CheeseHub.slnx
dotnet test --project tests/CheeseSolutions.IconGen.Tests
dotnet pack src/CheeseSolutions.Sdk -c Release     # artifacts/packages/
dotnet pack src/CheeseSolutions.Build -c Release   # the cheese tool (cheese-tool.md)
tools/sdk-smoke.sh                                 # builds tests/sdk-smoke against the package, runs the packed tool
```
The hub's own projects build with `Sdk.props`, `Sdk.targets` and the baseline, imported by path.

To try an unpublished SDK in an app, add a `nuget.config` with the hub's `artifacts/packages` folder as a source and set the version in `global.json` (do not commit either). A package rebuilt under the **same version** is not picked up: NuGet keeps the cached copy (`~/.nuget/packages/cheesesolutions.sdk/<version>`) and the MSBuild build server keeps the imported files. Delete that folder, run `dotnet build-server shutdown`, then `dotnet restore --force`.

## Releasing
Hub packages (`CheeseSolutions.Sdk`, `CheeseSolutions.Build`) share one version. A `v<semver>` tag on `main` runs `.github/workflows/publish.yml`: build, test, pack both with `-p:CheeseHubVersion=<tag version>`, smoke test, push to nuget.org. `CheeseHubVersion` in `Directory.Build.props` is only the default for local builds; raise it after a release.

Publishing uses nuget.org **trusted publishing** (no stored API key). Setup, done once:
- nuget.org organization `CheeseSolutions`, with the publishing user as a member.
- A trusted publishing policy owned by that organization: repository owner `CheeseSolutions`, repository `CheeseHub`, workflow file `publish.yml`, no environment. A new policy is temporary for 7 days until the first publish makes it permanent.
- Repository secret `NUGET_USER`: the nuget.org profile name of a member of the organization (not an email address).

The `CheeseSolutions.*` ID prefix is not reserved yet (user, 2026-12-07): reserve it once several packages are published.
