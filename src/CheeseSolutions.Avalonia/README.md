# CheeseSolutions.Avalonia

The CheeseSolutions suite theme and icons for Avalonia apps (CheeseHub ADR 0016, 0017, 0018). Shared controls follow.
The desktop start (`UseCheeseDesktop`: window app id, native Wayland) is in `CheeseSolutions.Avalonia.Desktop`, so
Android heads that share this package take no desktop backend.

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

## MarkdownView
`<cs:MarkdownView Markdown="{Binding Notes}" />`: release notes (What's new). Headings, bullet and numbered lists,
paragraphs, fenced code, bold, italic, inline code and links (their text, underlined); anything else stays plain text.
Code blocks use `Surface` with a `Border` outline and the suite mono fonts.

## AppIcon
The app's own icon, which CheeseSolutions.Sdk renders from `CheeseAppIcon` and embeds as
`avares://<AssemblyName>/Assets/icon.png`: `AppIcon.Bitmap()`, `AppIcon.Open()` (a PNG stream, e.g. for a desktop
notification), `AppIcon.Png()` (its bytes) or `AppIcon.Uri()`. Pass the app's assembly
(`AppIcon.Bitmap(typeof(MainWindow).Assembly)`) or its name; without one the entry assembly is used, which in tests is
the test host.

## DesktopEntryViewModel
"Add to applications menu" for an AppImage, which has no installer (CheeseSolutions.Platform `DesktopEntry` writes the
`.desktop` file and icon under `$XDG_DATA_HOME`):
```csharp
var menuEntry = new DesktopEntryViewModel(info, typeof(MainWindow).Assembly, notify);   // info: DesktopEntryInfo
if (menuEntry.Check() && !settings.DesktopEntryHinted) { /* say so once */ }
```
`Check()` on start rewrites an entry an older version wrote for this same file without asking, and returns true when
there is something to offer. Bind a menu item or a settings line to `CanRegister`, `RegisterCommand`, `Prompt` and
`ActionText`; the result goes to `notify`. Packages and other systems never see it (`Status` is `NotApplicable`).
A library shared with Android passes the app's assembly name instead of the assembly.

## WindowPlacement
```csharp
// In the window's constructor, before it is shown:
WindowPlacement.Track(this, settings.Window, placement => { settings.Window = placement; settings.Save(); });
```
Restores the last normal size, position (only when its title bar lands on a connected screen) and maximized state, and
reports them when the window closes. `WindowPlacement` is a plain class with settable properties for the app's settings
(JSON source generation); `Fit` is the screen logic on its own.

## Window chrome
```csharp
// In the window's constructor: the app draws its own title bar (TitleRow), with CaptionButtons at its right.
CheeseWindowChrome.MakeBorderless(this);
CheeseWindowChrome.TitleBar(this, TitleRow);     // drag to move, double-click to maximize (also on Linux)
CheeseWindowChrome.ResizeGrips(this, RootPanel); // edges and corners, hidden while maximized
CheeseWindowChrome.Outline(this, Frame);         // a 1 px Border outline on Linux, where the WM draws none
TitleRow.Margin = CheeseWindowChrome.TitleBarInset; // room for macOS's traffic lights
```
- `CaptionButtons`: minimize, maximize/restore and close as flat buttons in the theme (close turns `Danger` on hover).
  Maximize hides when the window cannot resize; on macOS the whole control hides and the traffic lights stay.
  On Windows they are caption buttons to the system, so hovering maximize opens Windows 11's snap layouts.
- `MakeBorderless` keeps the native border, shadow and snapping, and on Windows keeps a window's size when it is
  dragged between monitors with different scaling.

## Update banner and What's new
```csharp
// The app implements IUpdateHost (notify, open a URL; optionally CanRestartNow and PrepareRestartAsync)
// and IUpdateState (CheeseSolutions.Updater: its settings).
var flow = new UpdateFlow(AppUpdates.CreateService(), state, AppUpdates.Options.CurrentVersion);
Updates = new UpdateBannerViewModel(AppUpdates.Options, flow, host);
Updates.ShowWhatsNewIfUpdated();
await Updates.CheckOnStartAsync();
```
```xml
<u:UpdateBanner DataContext="{Binding Updates}" />  <!-- xmlns:u="using:CheeseSolutions.Avalonia.Updates" -->
<u:WhatsNewView DataContext="{Binding Updates}" />  <!-- inside the app's side panel or dialog -->
```
- `UpdateBannerViewModel`: "When I quit" (download now, install on exit), "Restart now" (after
  `IUpdateHost.PrepareRestartAsync`, which can cancel), Skip, Remind me later, Release notes for package-manager
  installs, Check now, the Check on start and Nightly builds settings, and What's new once the new version runs.
- `IUpdateHost.CanRestartNow` withholds "Restart now" (CheeseFM during a vibe); call `RestartConditionsChanged()`.
- The controls are built in code and follow the view model without reflection bindings (AOT). Their buttons carry the
  `primary` and `flat` classes, so the app's button styles apply.
