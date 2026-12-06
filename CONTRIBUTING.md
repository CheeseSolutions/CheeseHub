# Contributing to CheeseHub

Thanks for helping. CheeseHub is the hub of the [CheeseSolutions](https://github.com/CheeseSolutions) suite: its
standards, decisions, playbooks and Claude Code plugin. It is not an app; changes to an app go to that app's
repository.

## Before you start
- Open an issue first for anything beyond a typo or a broken link: standards apply to every app, so changes are agreed
  before they are written.
- Be kind: this project follows the [Code of Conduct](CODE_OF_CONDUCT.md).
- Security problems go through [SECURITY.md](SECURITY.md), not public issues.

## Making a change
1. Fork, then create a branch from `main`.
2. Keep `docs/` true and concise: tag each rule MUST / SHOULD / MAY, and link it from
   [`docs/standards/requirements.md`](docs/standards/requirements.md). A new suite-level decision becomes an ADR in
   `docs/adr/` (next free number). `work/` is temporary material.
3. Open a pull request. PRs are squash-merged, so the PR title becomes the commit message.

## Sign your commits (DCO)
Every commit needs a `Signed-off-by:` line (`git commit -s`). By adding it, you certify the
[Developer Certificate of Origin](https://developercertificate.org/): you wrote the change, or otherwise have the
right to submit it under the project's license. There is no CLA.

## License
CheeseHub is licensed under [GPL-3.0-or-later](LICENSE). Your contributions are licensed the same way.
