# Theme and UI

## Source of truth
- `theme/tokens.json` in the hub (written in P4) holds every colour, type size, radius and spacing value.
- It is generated into three forms:
  - `CheeseSolutions.Theme`: C# constants, independent of any UI toolkit (also usable from SDL/OpenGL renderers).
  - `CheeseSolutions.Theme.Avalonia`: a ResourceDictionary, brushes with `DynamicResource` keys, palette switching, Fluent key mapping, and a C# API for apps that build their UI in code.
  - CSS for the website.
- **MUST NOT**: apps hard-code colours. Every colour comes from a token or from a documented app-specific token.

## Baseline (from CheeseGit, the reference)
- **Variants**: Dark (default), Light, High contrast. Every app supports at least Dark and Light (SHOULD: all three).
- **Neutrals** follow a zinc scale. Dark: bg `#18181b`, surface `#27272a`, hover `#3f3f46`, fg `#fafafa`, muted `#a1a1aa`, border `#3f3f46`.
- **Accent**: per app, from the suite palette (see the accent policy below). The brand amber is `#f59e0b` (high contrast `#fbbf24`). The accent foreground on dark is `#18181b`. Soft, medium and strong are the accent at 10%, 20% and 40% alpha.
- **Semantic** colours: danger `#ef4444`, warning `#f59e0b` / `#d97706` (light), success `#22c55e`.
- **Type**: Inter for UI at a 13 px base, with sizes small 11.5, tiny 10.5, h2 16, h1 20. The mono font is chosen from installed fonts (Cascadia Mono, JetBrains Mono, Consolas, Menlo, …).
- **Icons**: one stroked 24×24 icon set (based on Lucide, ISC) drawn by the shared `Icon` control. No icon fonts and no emoji in chrome.
- **Layout language**: a custom title bar (`WindowChrome`), left nav or sidebar where the domain fits, a status/update banner area, and a consistent settings dialog structure.

## Accent policy (decided 2026-12-04: per-app accent from a curated suite palette)
- The hub defines a set of **6–8 suite accents** in `theme/tokens.json`. Each has light, dark and high-contrast values that pass WCAG AA contrast against the neutrals and the accent foreground.
- **Each app picks exactly one accent** and records it in `fleet.json` (`accent`) and `docs/apps/<app>.md`. Two apps should not share an accent unless the user approves it.
- **Amber is the suite brand colour.** It is used in app icons, the website and the suite mark. CheeseGit also uses it as its UI accent.
- **Initial assignments** (exact values are finalized in P4):

  | App | Accent | Seed |
  |---|---|---|
  | CheeseGit | amber | `#f59e0b` |
  | CheeseCAD | blue | `#5aaaff` |
  | CheeseFM | rose | `#e0567a` |
  | RiffRind | (on hold) | — |

- **Warning never equals an accent.** The semantic warning colour moves to a distinct yellow-orange that is checked against every suite accent. This fixes CheeseGit's current accent = warning clash.
- **Dynamic accents** (CheeseFM's album-cover tint) are a documented app mode. They must fall back to the app's suite accent and keep its contrast guarantees.
- Adding a new accent to the palette is a hub change (tokens + contrast check); an app never invents an accent of its own.

- **Domain colours** (syntax highlighting, note and string colours, CAD selection) are app tokens under `app.*` in the app, still defined centrally in that app's theme file.
- **UX**: follow the conventions of the domain's familiar tools (shortcuts, layouts) rather than inventing new ones (R12).
