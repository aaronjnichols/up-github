Review the current branch or pull request using the repository's findings-first review workflow.

Expectations:
- prioritize bugs, regressions, missing tests, and risky assumptions
- keep summaries brief and secondary
- cite file paths and line numbers whenever possible
- if there are no findings, say so explicitly and mention residual testing gaps or risk

Suggested local workflow:
1. Ensure you are at repo root.
2. If you are working locally, use `pwsh -File ./scripts/review-codex-branch.ps1` to prepare review context against `origin/main`.
3. If `origin/main` is missing locally, run `git fetch origin main` and retry.
4. Review the resulting diff context against `origin/main`.

Suggested hosted workflow:
1. If running in GitHub-hosted Copilot, review the current PR diff or `git diff origin/main...HEAD` directly.
2. Keep output findings-first and concise.

References:
- [Root AGENTS](../../AGENTS.md)
- [Copilot Instructions](../copilot-instructions.md)
