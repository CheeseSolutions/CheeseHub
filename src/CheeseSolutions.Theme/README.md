# CheeseSolutions.Theme

The CheeseSolutions suite palette (CheeseHub ADR 0017) as C# values, with no UI toolkit: Avalonia apps, OpenGL
renderers and SDL apps use the same numbers.

```csharp
var p = Tokens.For(PaletteVariant.Dark);          // neutrals, status, code and series colours
var accent = Tokens.Accent(SuiteAccent.Blue, PaletteVariant.Dark);
var selectedRow = Tokens.AccentMedium(SuiteAccent.Blue, PaletteVariant.Dark).Over(p.Surface);  // a solid colour for a renderer
bool readable = Contrast.Ratio(myTint, p.Background) >= Contrast.Text;                       // colours made at run time
```

- `Palette`: background, surface, raised, hover, border, strong border, text, muted, faint; accent foreground;
  danger, warning, success; scrim; `Syntax` (code colours); `Series` (8 colours for lanes and charts).
- `Rgba`: parse and print `#rrggbb[aa]`, `WithAlpha`, `Over` (composite onto a ground).
- `TypeScale`: the UI font, the monospace fallbacks and the type sizes.

The values come from `theme/tokens.json` in CheeseHub; `Tokens.g.cs` is generated from it and a test fails when they
differ. Contrast rules are tested for every variant.
