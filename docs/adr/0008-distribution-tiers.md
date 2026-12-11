# 0008 — Distribution tiers
**Status:** Accepted (2026-12-04)

## Context
We build deb and rpm packages but no repository serves them. Getting into the official Debian or Fedora archives needs source builds with offline NuGet restore and a distro maintainer, which is not realistic for us.

## Decision
The channels, in priority order:
1. GitHub Releases.
2. winget.
3. Flathub. *(Changed by ADR 0021, 2026-12-11: our own signed Flatpak repo, `CheeseSolutions/flatpak`; Flathub only as
   an optional listing written and submitted by the maintainer.)*
4. AUR `-bin`.
5. Homebrew tap.
6. A self-hosted signed apt/dnf repo (`CheeseSolutions/packages`, GitHub Pages).
7. Optionally, Fedora COPR.

Installs through a package manager use the NoticeOnly updater. Details are in `docs/guides/linux-distribution.md`.

## Consequences
- A suite GPG key is needed, with a documented rotation process.
- Flathub needs flatpak-dotnet-generator sources for each app.
