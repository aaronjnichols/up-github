Codex is the primary harness for this repository. Treat the repo `AGENTS.md` files and `.codex` configuration as the source of truth, and keep Copilot behavior aligned to them rather than inventing separate rules.

Start with the root `AGENTS.md`, then apply `client/AGENTS.md` or `server/AGENTS.md` when working in those areas. Use the nearest `AGENTS.md` file as authoritative project guidance.

Prefer the repo workflows that Codex already uses:
- keep review output findings-first
- use `finalize` for full branch validation
- use `ef-model-regeneration` only after SQL project changes
- ask clarifying questions one at a time when planning if material ambiguity remains

Local-only workflows such as `db-update`, WorktreeManager-managed database rebuilds, and any command that depends on a developer's local SQL Server or local worktree state are not cloud-agent baselines. In GitHub-hosted Copilot environments, favor cloud-safe validation and code changes unless the task explicitly targets a local workflow.

This repository is Windows-first for local development, but GitHub-hosted Copilot coding agent typically runs in a GitHub Actions environment. Prefer cross-platform commands in hosted runs, and rely on `.github/workflows/copilot-setup-steps.yml` for deterministic environment setup.
