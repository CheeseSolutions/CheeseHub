# CheeseSolutions.Templates

`dotnet new` templates for apps of the [CheeseSolutions](https://github.com/CheeseSolutions) suite
(CheeseHub ADR 0019).

```sh
dotnet new install CheeseSolutions.Templates
dotnet new cheese-app -n CheeseThing --ui avalonia
```

Run it from the folder that will hold the app's folder. The full guide: CheeseHub `docs/guides/template.md`.

| Option | Default | |
|---|---|---|
| `--ui` | required | `avalonia`: Avalonia with the suite theme, window chrome, update banner, What's new and window placement; `custom`: a plain executable with the suite startup wired up, bring your own UI toolkit (SDL, Silk.NET, ...) |
| `--cli` | `true` | add `src/<App>.Cli` |
| `--accent` | `Amber` | the suite accent: Amber, Rose, Blue, Violet, Teal |
| `--categories` | `Utility` | the freedesktop main category |
| `--repo` | `true` | create the GitHub repo `CheeseSolutions/<App>` with the suite settings (`gh` logged in as an org admin); `false`: only the local repo and first commit |
| `--public` | `false` | make that repo public |

The generated repo pins this package's hub version everywhere (`CheeseSolutions.Sdk`, the `cheese` tool, the reusable
workflows) and builds, tests and passes `dotnet cheese doctor --strict` as generated.
