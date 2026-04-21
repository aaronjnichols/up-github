Review the current branch against `origin/main` using the repo review workflow.

Workflow:
1. Ensure you are at repo root.
2. Run `.\scripts\review-codex-branch.ps1`.
3. If the script reports that `origin/main` is missing, run `git fetch origin main` and rerun the script.
4. Use the generated review context and review command to inspect the branch diff against `origin/main`.
5. Report findings first:
- bugs
- behavioral regressions
- missing or inadequate tests
- risky assumptions or rollout issues
6. Keep summaries brief and secondary.
7. Reference files and line numbers whenever possible.
8. If there are no findings, say that explicitly and mention any residual risk or testing gaps.
