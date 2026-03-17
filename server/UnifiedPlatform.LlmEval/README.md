# UnifiedPlatform LLM Eval

This directory contains a local-model evaluation harness for coding models that target this repository. It is designed for LM Studio's OpenAI-compatible server, creates an isolated git worktree for every task attempt, and scores both:

- executable coding tasks that must pass validators
- fixed repo-grounding benchmark tasks scored against expected signals

## What It Tests

The initial suite has 10 tasks:

- 4 repo-grounding analysis tasks based on real repository conventions and files
- 3 synthetic .NET tasks using MSTest and .NET 10
- 3 synthetic frontend TypeScript tasks validated with Node against the repo's installed client toolchain

The patch tasks are intentionally small and deterministic. The harness copies a broken seed into a fresh worktree, prompts the model for whole-file replacements in a strict JSON schema, writes those files, runs validators, and optionally gives the model one repair round with validator output.

## Why This Design

This implementation follows practical evaluation guidance from:

- OpenAI eval guidance: use task-specific evals, automate grading where possible, and keep evaluation data/versioning explicit. https://platform.openai.com/docs/guides/evals
- SWE-bench: use repository-realistic software tasks and executable validation instead of subjective grading. https://arxiv.org/abs/2310.06770
- HumanEval: report repeated-sampling style performance rather than a single lucky sample. https://arxiv.org/abs/2107.03374
- HELM: separate metrics instead of collapsing everything into one vague score. https://arxiv.org/abs/2211.09110
- LM Studio local server docs for OpenAI-compatible model serving. https://lmstudio.ai/docs/app/api/endpoints/openai

Applied here, that means:

- every run is pinned to an exact git revision
- every attempt gets its own git worktree
- executable tasks are validator-driven
- repo-grounding tasks are fixed and repeatable
- artifacts are logged under `.llm-eval-runs/<timestamp>-<model>/` by default
- you can run multiple attempts per task to approximate pass@k-style behavior

## Prerequisites

- LM Studio running with the local server enabled
- .NET 10 SDK
- client dependencies installed in `client`
- server restore/build available in `server`

Recommended first-time setup:

```powershell
Set-Location C:\Users\amay\Code\Atwell.UnifiedPlatform\client
npm ci
Set-Location ..\server
dotnet restore UnifiedPlatform.sln
```

## Running It

List tasks:

```powershell
Set-Location C:\Users\amay\Code\Atwell.UnifiedPlatform
dotnet run --project server\UnifiedPlatform.LlmEval -- list-tasks
```

Run the full suite against a local LM Studio model:

```powershell
Set-Location C:\Users\amay\Code\Atwell.UnifiedPlatform
dotnet run --project server\UnifiedPlatform.LlmEval -- run --model qwen2.5-coder-14b
```

Run a single task:

```powershell
Set-Location C:\Users\amay\Code\Atwell.UnifiedPlatform
dotnet run --project server\UnifiedPlatform.LlmEval -- run --model qwen2.5-coder-14b --task dotnet-slugify
```

Run with multiple samples per task:

```powershell
Set-Location C:\Users\amay\Code\Atwell.UnifiedPlatform
dotnet run --project server\UnifiedPlatform.LlmEval -- run --model qwen2.5-coder-14b --attempts 3
```

Override the LM Studio endpoint:

```powershell
Set-Location C:\Users\amay\Code\Atwell.UnifiedPlatform
dotnet run --project server\UnifiedPlatform.LlmEval -- run --model kimi-dev-72b --endpoint http://127.0.0.1:1234/v1
```

Increase the request timeout for slower local models:

```powershell
Set-Location C:\Users\amay\Code\Atwell.UnifiedPlatform
dotnet run --project server\UnifiedPlatform.LlmEval -- run --model omnicoder-9b --request-timeout-minutes 20
```

Keep worktrees for inspection:

```powershell
Set-Location C:\Users\amay\Code\Atwell.UnifiedPlatform
dotnet run --project server\UnifiedPlatform.LlmEval -- run --model nemotron --keep-worktrees
```

## Outputs

Each run writes:

- `.llm-eval-runs/<run-id>/reports/report.json`
- `.llm-eval-runs/<run-id>/reports/report.md`
- `.llm-eval-runs/<run-id>/artifacts/<task>/attempt-<n>/response.txt`
- validator logs and applied file manifests

If `--keep-worktrees` is set, the worktrees remain under `.llm-eval-runs/<run-id>/w/`.

## Scoring

- Analysis tasks: required-term match plus a small preferred-term bonus.
- Patch tasks: validator pass ratio for the best attempt.
- Run summary: total score, task pass rate, patch-task pass rate, and analysis subtotal.

For model comparisons, use the same:

- suite version
- git revision
- endpoint settings
- temperature
- max tokens
- attempts

## Extending The Suite

Add a new task in `suite.json`.

For a new patch task:

1. Add a broken seed under `Assets/Seed/<task-id>/`.
2. Point `seedDirectory` to that seed.
3. Choose a `workspaceDirectory` that lives inside the worktree.
4. Restrict `editableFiles` to only the files the model should replace.
5. Add one or more validator commands.

For a new repo-grounding task:

1. Add the prompt.
2. Add concrete `contextFiles`.
3. Add `requiredTerms` that represent the minimum acceptable answer.

## Recommended Evaluation Practice

- Use `--attempts 3` or higher for coding models if you want a pass@k-like view.
- Keep temperature stable across comparisons.
- Compare models on the same commit.
- Start with this fixed suite, then add a second private suite of real internal tasks to reduce overfitting.
- Review validator logs for false negatives before trusting a leaderboard.
- Track latency and token usage separately if you care about operating cost.

## Current Limits

- Patch tasks use whole-file JSON replacements rather than tool-using agents.
- Analysis scoring is lexical, not semantic.
- The first version focuses on small deterministic tasks, not long-horizon agent workflows.
