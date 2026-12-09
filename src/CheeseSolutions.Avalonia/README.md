# CheeseSolutions.Avalonia

The CheeseSolutions suite theme for Avalonia apps (CheeseHub ADR 0016, 0017). Icons and shared controls follow.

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
