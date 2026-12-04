# 0005 — xUnit v3 on Microsoft.Testing.Platform
**Status:** Accepted (2026-12-04); TUnit spike pending

## Context
Today the suite uses a mix: xUnit v2 (LocalFM, FretBuzz, CheeseGit.Core.Tests) and xUnit v3 (CheeseGit.App.Tests, CheeseCAD). TUnit is faster and AOT-friendly, but has no Avalonia headless integration as of 2026-12.

## Decision
- The suite uses xUnit v3 on MTP, with Avalonia.Headless.XUnit for UI.
- A time-boxed spike ports CheeseGit.Core.Tests to TUnit. A future ADR can adopt TUnit for non-UI projects if it clearly wins.

## Consequences
- The v2 → v3 migration is mechanical.
- Each app uses one framework everywhere.
