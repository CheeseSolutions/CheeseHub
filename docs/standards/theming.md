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
- **Accent**: suite cheese amber `#f59e0b` (high contrast `#fbbf24`). The accent foreground on dark is `#18181b`. Soft, medium and strong are the accent at 10%, 20% and 40% alpha.
- **Semantic** colours: danger `#ef4444`, warning `#f59e0b` / `#d97706` (light), success `#22c55e`.
- **Type**: Inter for UI at a 13 px base, with sizes small 11.5, tiny 10.5, h2 16, h1 20. The mono font is chosen from installed fonts (Cascadia Mono, JetBrains Mono, Consolas, Menlo, …).
- **Icons**: one stroked 24×24 icon set (based on Lucide, ISC) drawn by the shared `Icon` control. No icon fonts and no emoji in chrome.
- **Layout language**: a custom title bar (`WindowChrome`), left nav or sidebar where the domain fits, a status/update banner area, and a consistent settings dialog structure.

## Deviations
- **Accent**: an app may use a different accent only as a documented exception (open decision on accent policy). Dynamic accent such as LocalFM's album tint is allowed, with the suite accent as the fallback.
- **Domain colours** (syntax highlighting, note and string colours, CAD selection) are app tokens under `app.*` in the app, still defined centrally in that app's theme file.
- **UX**: follow the conventions of the domain's familiar tools (shortcuts, layouts) rather than inventing new ones (R12).
