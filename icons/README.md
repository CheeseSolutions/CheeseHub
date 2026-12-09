# Suite icons

`lucide/`: the generic glyphs of the suite's icon set (ADR 0018), copied unchanged from
[Lucide](https://lucide.dev) **1.89.0** (npm `lucide-static`), with its licence (`lucide/LICENSE.txt`: ISC, and MIT for
the glyphs derived from Feather). 24×24, stroke 2, round caps and joins.

- `src/CheeseSolutions.Avalonia/Icons.g.cs` is generated from these files: one `Icons.<Name>` geometry per file
  (PascalCase of the file name). Regenerate after a change:
  `CHEESE_REGENERATE_ICONS=1 dotnet test --project tests/CheeseSolutions.Avalonia.Tests`; a test fails when they differ.
- **Adding a glyph** (MUST be generic; domain glyphs stay in the app): copy the SVG from the same Lucide release,
  regenerate, and list it in the PR. Moving to a newer Lucide release replaces every file at once and updates the
  version above.
- Only `<path>`, `<circle>` and `<rect>` are converted; the generator fails on any other element.
