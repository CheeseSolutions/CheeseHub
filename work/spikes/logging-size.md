# Spike: logger size on CheeseGit (D27, 2026-12-09)

CheeseGit `b227561`, `dotnet publish -c Release -r win-x64` (Native AOT, .NET 11.0.100), one probe that logs an info
line and an error with an exception through a rolling file (10 files, 8 MB). Windows host, so win-x64 stands in for
linux-x64 (the size budget's RID); the managed code added to the AOT image is about the same.

| Variant | Packages | `CheeseGit.exe` | Added | AOT/trim warnings | Log written (AOT) |
|---|---|---|---|---|---|
| base | — | 38.82 MB | — | — | — |
| mel-core | Microsoft.Extensions.Logging 11.0.1 + a 20-line file provider | 39.20 MB | +0.38 MB | 0 | yes |
| mel-console | + Microsoft.Extensions.Logging.Console | 39.35 MB | +0.53 MB | 0 | — |
| mel-serilog | MEL + Serilog.Extensions.Logging 11.0.1 + Serilog.Sinks.File 8.0.0 | 40.18 MB | +1.36 MB | 0 | yes |
| serilog | Serilog 4.4.2 + Serilog.Sinks.File 8.0.0 | 39.74 MB | +0.92 MB | 0 | yes |

- MEL log calls use `[LoggerMessage]` source generation: the suite analyzers (CA1848, CA1873) require it anyway.
- CheeseGit linux-x64 is at 56.8 of its 60 MB budget, so mel-serilog leaves about 1.8 MB.
