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
