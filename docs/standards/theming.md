# Theme and UI

## Source of truth
- `theme/tokens.json` in the hub holds every colour and type size (radius and spacing join it with the Avalonia
  theme). Change values there only.
- It is used in three forms:
  - `CheeseSolutions.Theme` (since hub 0.8.0): C# values, independent of any UI toolkit (also usable from SDL/OpenGL
    renderers). Its `Tokens.g.cs` is generated from `tokens.json`
    (`CHEESE_REGENERATE_TOKENS=1 dotnet test --project tests/CheeseSolutions.Theme.Tests`); a test fails when they
    differ, and the contrast rules below are tested for every variant.
  - `CheeseSolutions.Avalonia` (since hub 0.8.0, ADR 0016): `CheeseTheme` puts one brush per key into the
    application resources (`{DynamicResource Surface}`; keys in `ThemeKeys`, named after `tokens.json`), switches
    System / Light / Dark / High contrast with a cross-fade, points Fluent's keys at the same brushes, and takes the
    app's accent, an accent override and app colours. Apps MUST use these keys, not their own copies of the palette.
  - CSS for the website: `cheese site build` writes the variants as custom properties from `CheeseSolutions.Theme`
    (ADR 0022).
- **MUST NOT**: apps hard-code colours. Every colour comes from a token or from a documented app-specific token.

## Palette (ADR 0017; values in `theme/tokens.json`)
- **Variants**: Dark (default), Light, High contrast. Every app supports at least Dark and Light (SHOULD: all three).
- **Neutrals** (MUST, every app): one zinc scale with background, surface, raised, hover, border, strong border, text,
  muted text and faint. Dark: `#141417`, `#1c1c20`, `#26262b`, `#303036`, `#2c2c32`, `#3f3f46`, `#f4f4f5`, `#a1a1aa`,
  `#71717a`. Faint is for disabled text and hints only.
- **Accent**: per app, from the suite palette (accent policy below). Foreground on the accent: dark text in dark and
  high contrast, white in light. Soft, medium and strong are the accent at 12%, 24% and 40% alpha.
- **Status** colours: danger `#f05252`, warning `#fb923c` (orange, clear of the amber brand), success `#34d399`
  (dark values). MUST come with an icon or a word, never colour alone. Info uses the accent.
- **Code** colours (MUST for any syntax highlighting): keyword, string, number, type, function, comment, meta, plain,
  punctuation, one set for the suite.
- **Series** colours (SHOULD for anything drawn in parallel: graph lanes, charts): 8, in a fixed order.
- **Scrim** behind dialogs and covers, one value per variant; no raw black alphas.
- **Contrast** (MUST, tested in `CheeseSolutions.Theme`): text, muted text, accents, status and code colours reach
  4.5:1 against their grounds in every variant; the accent reaches 4.5:1 against its foreground; series colours 3:1.
- **Type**: Inter for UI at a 13 px base, with sizes small 11.5, tiny 10.5, h2 16, h1 20. The mono font is chosen from installed fonts (Cascadia Mono, JetBrains Mono, Consolas, Menlo, …).
- **Icons**: one stroked 24×24 icon set (based on Lucide, ISC) drawn by the shared `Icon` control. No icon fonts and no emoji in chrome.
- **Layout language**: a custom title bar (`WindowChrome`), left nav or sidebar where the domain fits, a status/update banner area, and a consistent settings dialog structure.

## Accent policy (decided 2026-12-04: per-app accent from a curated suite palette)
- The hub defines **six suite accents** in `theme/tokens.json` (ADR 0017, red: ADR 0024): amber, rose, blue, violet, teal, red. Each has light, dark and high-contrast values that pass WCAG AA contrast against the neutrals and the accent foreground. A sixth is added only when an app needs one.
- **Each app picks exactly one accent** and records it in `fleet.json` (`accent`) and `docs/apps/<app>.md`. Two apps should not share an accent unless the user approves it.
- **Amber is the suite brand colour.** It is used in app icons, the website and the suite mark. CheeseGit also uses it as its UI accent.
- **Assignments** (dark / light / high contrast):

  | App | Accent | Values |
  |---|---|---|
  | CheeseGit | amber | `#f59e0b` / `#b45309` / `#fbbf24` |
  | CheeseFM | rose | `#e0567a` / `#be185d` / `#fb7196` |
  | CheeseCAD | blue | `#5aaaff` / `#1d63d8` / `#8cc4ff` |
  | free | violet | `#a78bfa` / `#6d28d9` / `#c4b5fd` |
  | free | teal | `#2dd4bf` / `#0f766e` / `#5eead4` |
  | RiffRind | red (ADR 0024) | `#f5563d` / `#bb301b` / `#f7806e` |

- **Warning never equals an accent.** Warning is orange (`#fb923c`), not amber; this fixes CheeseGit's accent = warning clash. Red and danger are the closest pair (8° in hue; rose and danger 16°); danger's icon or word tells them apart.
- **Dynamic accents** (CheeseFM's album-cover tint) are a documented app mode. They must fall back to the app's suite accent and keep its contrast guarantees.
- Adding a new accent to the palette is a hub change (tokens + contrast check); an app never invents an accent of its own.

- **Domain colours** (note and string colours, CAD axes and selection) are app tokens in the app's own theme file, taking palette values where one fits (ADR 0017 lists CheeseCAD's). Syntax highlighting is not a domain colour: it uses the suite's code colours.
- **UX**: follow the conventions of the domain's familiar tools (shortcuts, layouts) rather than inventing new ones (R12).
