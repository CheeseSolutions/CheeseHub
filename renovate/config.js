// Self-hosted Renovate: global settings for the hub's Renovate workflow (ADR 0023, docs/guides/renovate.md).
// Repo settings live in each repo's renovate.json, which extends renovate/default.json or renovate/app.json.
module.exports = {
  platform: "github",
  // Every org repo that has a renovate.json; no onboarding PRs (a repo opts in by a PR of ours).
  autodiscover: true,
  autodiscoverFilter: ["CheeseSolutions/*"],
  requireConfig: "required",
  onboarding: false,
  // Commits through the GitHub API: authored by the App ([bot], so the DCO check skips them) and verified.
  platformCommit: "enabled",
  // Post-upgrade tasks run the runner's own dotnet (set up by the workflow), nothing else.
  binarySource: "global",
  allowedCommands: ["^dotnet tool restore$", "^dotnet cheese sync$", "^dotnet cheese readme$"],
};
