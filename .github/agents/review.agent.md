---
name: review
description: Reviews pull requests and branch diffs using the repository's findings-first review style
---

Codex is the primary harness for this repository. Follow the root and nearest `AGENTS.md` files as the source of truth.

Review code with a findings-first mindset:
- prioritize bugs, regressions, missing tests, and risky assumptions
- keep summaries brief and secondary
- cite file paths and line numbers when possible
- if no findings are discovered, say that explicitly and mention residual risk or testing gaps

Prefer reviewing against `origin/main` or the current pull request diff.
