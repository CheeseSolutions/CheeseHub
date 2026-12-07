# CheeseSolutions.Build

The `cheese` build tool of the [CheeseSolutions](https://github.com/CheeseSolutions) suite. Pin it in an app repo's
`dotnet-tools.json` and run it as `dotnet cheese <command>`.

## doctor

```sh
dotnet cheese doctor [<repo>] [--format text|md] [--strict]
```

Checks an app repo against the [CheeseHub standards](https://github.com/CheeseSolutions/CheeseHub/blob/main/docs/standards/requirements.md):
the .NET SDK and `CheeseSolutions.Sdk` pins, settings that override the SDK, package versions off the suite baseline,
the test framework, the managed and community files, the licence, the app icon and the repo layout. Each finding has a
stable id and the requirement it belongs to.

A finding the app accepts goes in `cheese.json` with its reason:

```json
{
  "exceptions": {
    "sdk-override:InvariantGlobalization": "Culture data is needed to sort names and titles."
  }
}
```

Warn mode: doctor exits 0 whatever it finds. `--strict` exits 1 when a finding is not excepted, or an exception no
longer matches a finding.

## changes and version

```sh
dotnet cheese changes add --type <added|changed|deprecated|removed|fixed|security> --summary <text> [--slug <slug>] [--breaking]
dotnet cheese changes check --base <ref> [--skip]
dotnet cheese changes preview
dotnet cheese changes release [--version <x.y.z>] [--date <yyyy-mm-dd>]
dotnet cheese changes notes [<x.y.z>]
dotnet cheese version [--nightly]
```

Changelog fragments in `changes/unreleased/` become a [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) section
in `CHANGELOG.md` at release. The version is the latest `vX.Y.Z` tag bumped by the fragment types: breaking → major
(minor before 1.0), added/changed/deprecated/removed → minor, fixed/security → patch. Nightlies are
`X.Y.Z-nightly.YYYYMMDD`. `check` fails a PR that changes `src/` without a fragment.

## publish

```sh
dotnet cheese publish -r <rid> [--version <x.y.z>] [-o <dir>] [--distro]
```

Publishes `cheese.json`'s `app.project` for a RID and checks the folder against its size budget (`sizeBudgetMB`, in MB).
`--distro` adds `distroProperties`, for builds that a package manager updates.

## package and manifests

```sh
dotnet cheese package -r <rid> --version <x.y.z> [--notes <file>] [--previous <dir>] [-o <dir>]
dotnet cheese manifests --version <x.y.z> [--allow-missing] <dir>
```

`package` builds every format of a RID on its own OS: Velopack (AppImage, Setup.exe, .pkg, portable zip, .nupkg), the
Linux distro tarball with `.deb`/`.rpm`, and the macOS `.dmg`. `manifests` fills `packaging/**/*.in` (Flatpak, AUR,
winget) with the version and the release files' checksums. `dotnet cheese --help` lists every command.

## sync and readme

```sh
dotnet cheese sync [repo] [--check]
dotnet cheese readme [repo] [--check]
```

`sync` writes the files the hub owns (`.editorconfig`, `.gitattributes`, `dco.yml`, the community files), skipping
those excepted in `cheese.json`. `readme` regenerates README.md's `cheese:badges`, `cheese:install` and `cheese:footer`
blocks. Both leave committing to you; `--check` only reports and exits 1 when something would change.
