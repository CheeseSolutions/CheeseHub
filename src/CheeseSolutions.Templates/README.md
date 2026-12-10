# CheeseSolutions.Templates

`dotnet new` templates for apps of the [CheeseSolutions](https://github.com/CheeseSolutions) suite
(CheeseHub ADR 0019).

```sh
dotnet new install CheeseSolutions.Templates
dotnet new cheese-app -n CheeseThing --ui custom
```

| Option | Default | |
|---|---|---|
| `--ui` | required | `custom`: a plain executable with the suite startup wired up; bring your own UI toolkit |
| `--cli` | `true` | add `src/<App>.Cli` |
| `--accent` | `Amber` | the suite accent: Amber, Rose, Blue, Violet, Teal |
| `--categories` | `Utility` | the freedesktop main category |

The generated repo pins this package's hub version everywhere (`CheeseSolutions.Sdk`, the `cheese` tool, the reusable
workflows) and builds, tests and passes `dotnet cheese doctor --strict` as generated.
