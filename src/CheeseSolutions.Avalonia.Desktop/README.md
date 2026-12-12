# CheeseSolutions.Avalonia.Desktop

The desktop start of a CheeseSolutions Avalonia app (CheeseHub P8). Only the desktop executable references it; an
Android head shares `CheeseSolutions.Avalonia` without this package's backends.

```csharp
public static AppBuilder BuildAvaloniaApp() =>
    AppBuilder.Configure<App>()
        .UsePlatformDetect()
        .UseCheeseDesktop(CheeseApp.Id, nativeWayland: settings.NativeWayland)
        .LogToTrace();
```

- **App id as window identity:** the X11 WM_CLASS and the Wayland app id become `CheeseApp.Id` (CheeseSolutions.Sdk),
  so launchers match the windows to the desktop file and show its icon.
- **`nativeWayland`:** native Wayland when a compositor is running, else X11; off keeps X11 (XWayland).
- **`overlayPopups`:** popups in the window's overlay layer, for snapshot runs that capture the window's visual tree.
