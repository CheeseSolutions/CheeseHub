# 0001 — CheeseSolutions org and the hub repo
**Status:** Accepted (2026-12-04)

## Context
The `CheeseHub` GitHub org name was taken long ago. The apps live under a personal account and on Codeberg. Codeberg's terms do not suit AI-driven projects, and CI already runs on GitHub.

## Decision
- Every app moves to `github.com/CheeseSolutions`. Repos that already exist on GitHub are **transferred**, so redirects keep old update checks working.
- Codeberg remotes are dropped.
- The suite keeps the name **CheeseHub**. The hub repo is `CheeseSolutions/CheeseHub`.
- App ids are `io.github.CheeseSolutions.<Name>`.

## Consequences
- Every app id changes, but only CheeseGit has releases. Its Velopack packId (`CheeseGit`) stays the same, so in-app updates continue.
- Flathub verification goes through the org.
