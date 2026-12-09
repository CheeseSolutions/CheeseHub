# CheeseSolutions.Avalonia

The CheeseSolutions suite theme and icons for Avalonia apps (CheeseHub ADR 0016, 0017, 0018). Shared controls follow.

```csharp
public override void OnFrameworkInitializationCompleted()
{
    Theme = new CheeseTheme(this, SuiteAccent.Blue, settings.Theme, new Dictionary<string, VariantColor>
    {
        ["AxisX"] = new(Rgba.Parse("#f05252"), Rgba.Parse("#d02525"), Rgba.Parse("#ff6b6b")),   // app colours
    });
    ...
}
```

```xml
<Border Background="{DynamicResource Surface}" BorderBrush="{DynamicResource Border}">
  <TextBlock Foreground="{DynamicResource TextMuted}" />
</Border>
```

- **Keys** (`ThemeKeys`): `Background`, `Surface`, `Raised`, `Hover`, `Border`, `BorderStrong`, `Text`, `TextMuted`,
  `TextFaint`; `Accent`, `AccentForeground`, `AccentSoft` / `Medium` / `Strong`; `Danger`, `Warning`, `Success`, each
  with `Soft` / `Medium` / `Strong`; `Scrim`; `SyntaxKeyword` … `SyntaxPunctuation`; `Series1` … `Series8`.
- **Switch**: `Choices` (System, Light, Dark, High contrast), `Select`, `Preview` (hover a menu entry), `Changed`.
  System follows the OS, high contrast included. A switch cross-fades every brush (`TransitionDuration`, 250 ms);
  custom-drawn controls redraw on `Tick`.
- **Fluent** text boxes, menus, flyouts, tooltips, combo boxes, check boxes and scroll bars use the same brushes.
- **Accent override** (`SetAccentOverride`): a colour made at run time, such as an album tint, replaces the accent;
  the accent foreground follows it.
- **Code**: `Brush(key)`, `Color(key)`, `Palette` (the current `CheeseSolutions.Theme` values), `Rgba.ToColor()`.

## Icons
```xml
<Button xmlns:cs="using:CheeseSolutions.Avalonia" ToolTip.Tip="Delete">
  <cs:Icon Data="{x:Static cs:Icons.Trash2}" />
</Button>
<cs:Icon Data="{x:Static cs:Icons.Play}" Filled="True" Width="20" Height="20" />
```

- `Icons.<Name>`: the suite's generic glyphs, [Lucide](https://lucide.dev) 1.89.0 on a 24×24 grid (PascalCase of the
  Lucide name: `ChevronDown`, `Trash2`). `Icons.Find("chevron-down")` looks one up by name at run time. Lucide's
  licence ships in the package (`lucide-LICENSE.txt`); list it in the app's third-party notices.
- `Icon`: draws a geometry from a 24-unit box, scaled and centred, in the inherited `Foreground` (or `Stroke`);
  `StrokeThickness` 2 (grid units), `Filled` for solid glyphs, 16 px by default. Domain glyphs drawn on the same grid
  use it too.
