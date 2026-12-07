# 0012 — CheeseSolutions.Sdk: one MSBuild SDK package
**Status:** Accepted (2026-12-07)

## Context
ADR 0010 delivers shared build settings as a pinned MSBuild SDK. Each app had its own copy of the settings, of the package versions and (CheeseGit) of an IconGen tool built as a project reference.

## Decision
- One package, `CheeseSolutions.Sdk`, holds `Sdk.props`, `Sdk.targets`, the package baseline (`CheeseSolutions.Packages.props`) and IconGen. Apps import it from `Directory.Build.props`, `Directory.Build.targets` and `Directory.Packages.props` with `Sdk="CheeseSolutions.Sdk"`, pinned once in `global.json` → `msbuild-sdks`. The app keeps using `Microsoft.NET.Sdk` in its projects.
- The baseline lists only packages that several apps share. Apps deviate with `PackageVersion Update`, with a reason.
- IconGen renders the master `icon.svg` with SkiaSharp (the version Avalonia uses), not a general SVG library. It accepts only the plain form of the icon standard and fails the build on anything else. It ships framework-dependent, with Skia natives for five build-host RIDs (about 26 MB package).
- The hub's own projects build with the SDK files by path, so the hub is the first consumer.
- Hub CI builds and tests on Linux, Windows and macOS and builds a smoke app against the packed SDK.

## Consequences
- A settings, baseline or IconGen change reaches an app only through an SDK bump PR, which that app's CI proves.
- Apps need nuget.org for the SDK: until it is published, an app can only try it locally.
- Svg.Skia was rejected: it needs SkiaSharp 4 and HarfBuzz, which would put a second Skia next to Avalonia's.
