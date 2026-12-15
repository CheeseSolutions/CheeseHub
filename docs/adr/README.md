# Suite ADRs

Format: `NNNN-kebab-title.md` with the sections **Status**, **Context**, **Decision**, **Consequences**. Status is one of Proposed, Accepted, Superseded by NNNN.
App-specific decisions go in the app repo's own `docs/adr/`.

| # | Title | Status |
|---|---|---|
| 0001 | [CheeseSolutions org and the hub repo](0001-org-and-hub.md) | Accepted |
| 0002 | [GPL-3.0-or-later, DCO, no CLA](0002-licensing.md) | Accepted |
| 0003 | [Build logic in a C# dotnet tool](0003-csharp-build-tool.md) | Accepted |
| 0004 | [Trunk-based, changelog fragments, nightly + manual stable](0004-dev-cycle.md) | Accepted |
| 0005 | [xUnit v3 on Microsoft.Testing.Platform](0005-test-framework.md) | Accepted (TUnit spike pending) |
| 0006 | [.NET 11 / C# 15](0006-dotnet-11.md) | Accepted |
| 0007 | [Shared config root `CheeseHub/<App>`](0007-config-root.md) | Accepted |
| 0008 | [Distribution tiers (Linux repos)](0008-distribution-tiers.md) | Accepted |
| 0009 | [AI workflow: app sessions + hub sessions + plugin](0009-ai-workflow.md) | Accepted |
| 0010 | [Consistency through pinned shared artifacts, doctor and sync](0010-consistency-mechanism.md) | Accepted |
| 0011 | [DCO sign-off checked by our own workflow](0011-dco-check.md) | Accepted |
| 0012 | [CheeseSolutions.Sdk: one MSBuild SDK package](0012-sdk-package.md) | Accepted |
| 0013 | [`cheese doctor` and exceptions in `cheese.json`](0013-cheese-doctor.md) | Accepted |
| 0014 | [Release tooling: `cheese` commands, `cheese.json` and reusable workflows](0014-release-tooling.md) | Accepted |
| 0015 | [Native prerequisites: a local `cheese-native` action](0015-native-prerequisites.md) | Accepted |
| 0016 | [Runtime packages (P4)](0016-runtime-packages.md) | Accepted |
| 0017 | [Suite palette](0017-suite-palette.md) | Accepted |
| 0018 | [CheeseSolutions.Avalonia: icons, update UI, MarkdownView, window chrome, placement](0018-avalonia-controls-and-icons.md) | Accepted |
| 0019 | [App template `dotnet new cheese-app`, UI toolkit as a choice, `cheese repo`](0019-app-template.md) | Accepted |
| 0020 | [Signed apt/dnf repository `CheeseSolutions/packages`](0020-apt-dnf-repository.md) | Accepted |
| 0021 | [Self-hosted Flatpak repository instead of Flathub](0021-flatpak-repository.md) | Accepted |
| 0022 | [Download site: cheesesolutions.github.io](0022-download-site.md) | Accepted |
| 0023 | [Self-hosted Renovate and `cheese fleet`](0023-renovate-and-fleet.md) | Accepted |
| 0024 | [A sixth suite accent, red, for RiffRind](0024-riffrind-red-accent.md) | Accepted |
| 0025 | [One managed set of AI instructions for every app](0025-ai-instructions-in-apps.md) | Accepted |
| 0026 | [Releases start the channel rebuilds; the package-manager notice waits for its channel](0026-release-propagation-and-channel-notice.md) | Accepted |
| 0027 | [One app's failed Flatpak build no longer blocks the others](0027-flatpak-app-isolation.md) | Accepted |
| 0028 | [A publish that keeps failing retries, then opens an issue](0028-publish-failure-notification.md) | Accepted |
