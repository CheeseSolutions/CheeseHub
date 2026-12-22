<div align="center">

# 🧀 CheeseHub

**The home of the CheeseSolutions software suite: standards, shared building blocks and playbooks.**

[![License: GPL-3.0-or-later](https://img.shields.io/badge/license-GPL--3.0--or--later-blue)](LICENSE)

</div>

CheeseHub ties together a family of open-source, on-prem, cross-platform desktop applications published under the
[CheeseSolutions](https://github.com/CheeseSolutions) GitHub organization. The name comes from a developer nicknamed
*Cheese*; the apps have goofy cheese names and icons but are serious, modern tools. **It's yours. Forever.**

## Apps

| App | What it is | Status |
|---|---|---|
| [CheeseGit](https://github.com/CheeseSolutions/CheeseGit) | Fast, native Git client | Released (reference app) |
| [CheeseCAD](https://github.com/CheeseSolutions/CheeseCAD) | Parametric, scriptable CAD | Released |
| [CheeseFM](https://github.com/CheeseSolutions/CheeseFM) *(formerly LocalFM)* | Local-first music player & knowledge base | Released |
| [RiffRind](https://github.com/CheeseSolutions/RiffRind) *(formerly Fretbuzz)* | Guitar amp/effects rig and learn-to-play game | Released |
| [CheeseBoard](https://github.com/CheeseSolutions/CheeseBoard) | Electronics CAD for hobbyists: schematic, layout, simulation, 3D | Released |
| [CheeseCommander](https://github.com/CheeseSolutions/CheeseCommander) | Keyboard-first file manager with split panes and tabs | In development |

The machine-readable list is [`fleet.json`](fleet.json).

## What lives here

| Path | Contents |
|---|---|
| [`docs/standards/`](docs/standards/) | What every CheeseHub app must, should or may do. Start at [`requirements.md`](docs/standards/requirements.md) |
| [`docs/adr/`](docs/adr/) | Architecture decisions for the whole suite |
| [`docs/guides/`](docs/guides/) | How-tos: new apps (template), release, Linux distribution, signing, global operations, AI workflow |
| [`docs/apps/`](docs/apps/) | One permanent profile per app, including documented exceptions |
| [`work/`](work/) | Temporary material: assessments, migration checklists, open decisions, roadmap |
| [`.claude/skills/`](.claude/skills/) | AI playbooks: assess, migrate, scaffold, global op, icon design, changelog fragment |
| `branding/`, `theme/` | Suite brand assets and design tokens |
| [`src/`](src/), [`tests/`](tests/) | Shared packages: [`CheeseSolutions.Sdk`](docs/guides/sdk.md) (build settings, package baseline, IconGen) the [`cheese` build tool](docs/guides/cheese-tool.md), the runtime packages (Platform, Updater, Theme, Avalonia) and the [app template](docs/guides/template.md) (`dotnet new cheese-app`) |
| [`templates/`](templates/) | Managed files `cheese sync` writes into every app (`.editorconfig`, `.gitattributes`, community files, the `dco`, `nightly`, `nightly-watch` and `changelog-label` workflows, `.claude/suite.md` and `.claude/settings.json`, `changes/unreleased/.gitkeep`); the app template takes them from here at pack time |

The roadmap is [`work/roadmap.md`](work/roadmap.md).

## Working with the suite

Clone app repos next to this one (`../CheeseGit`, `../CheeseCAD`, …). Open **this** folder for suite-wide work.
Open an **app** folder for work on that app. See [`docs/guides/ai-workflow.md`](docs/guides/ai-workflow.md).

To use the suite skills from any repo, install the Claude Code plugin with `/plugin install cheesehub --marketplace CheeseSolutions/CheeseHub`.

## Contributing

Contributions are accepted under the project license with a [DCO](https://developercertificate.org/) sign-off
(`git commit -s`). There is no CLA, so contributed code stays open source. See [CONTRIBUTING.md](CONTRIBUTING.md);
report security problems as [SECURITY.md](SECURITY.md) describes.

## License

[GPL-3.0-or-later](LICENSE). Libraries that third parties are meant to link against (such as plugin SDKs) may be
licensed more permissively; see [`docs/standards/licensing.md`](docs/standards/licensing.md).
