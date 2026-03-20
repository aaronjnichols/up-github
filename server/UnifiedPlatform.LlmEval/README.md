# UnifiedPlatform LLM Eval

This directory contains a local-model evaluation harness for coding and vision models that target this repository. It is designed for OpenAI-compatible local servers such as LM Studio, vLLM, or SGLang, renders a live Spectre.Console TUI while a run is in progress, uses isolated git worktrees for repository-mutating tasks and direct execution for vision benchmarks, and scores:

- executable coding tasks that must pass validators
- fixed repo-grounding benchmark tasks scored against expected signals
- multimodal vision-extraction tasks scored against structured truth datasets

## What It Tests

The current suite has 21 tasks:

- 7 repo-grounding analysis tasks based on real repository conventions and files
- 4 synthetic .NET patch tasks
- 6 synthetic frontend patch tasks
- 3 repo-style generation and test-writing tasks targeting Angular and MSTest/Vitest workflows
- 1 multi-page vision benchmark for title-research extraction

The patch tasks are intentionally small to medium in scope and deterministic. The harness copies a broken seed into a fresh worktree, prompts the model for whole-file replacements in a strict JSON schema, writes those files, runs static file assertions and validator commands, and optionally gives the model one repair round with validator output.

Vision tasks treat one logical document as one case with an ordered list of page images. The model sees all pages for that case in one multimodal request and returns one document-level JSON object. The harness scores the response with reusable field matchers such as normalized string, date, number, and unordered set F1.

The harness also records token telemetry from LM Studio's OpenAI-compatible `usage` payload when available. Finished runs show:

- average completion tokens per second across tasks
- peak completion tokens per second
- score per second
- score per 1k tokens
- prompt/completion/total token counts
- per-task tokens per second in the final score table

During a live run the TUI now exposes:

- a compact run header with elapsed time, ETA, current task, and pending queue preview
- a queue board showing what is running now and what is coming up next
- prompt and response previews for the selected task
- validator trace details with command, family, phase, subcommand, silence gap, live output preview, and final exit code
- a scrolling event timeline so you can see what the harness has been doing
- hotkeys for switching views and expanding the prompt/response panes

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

- An OpenAI-compatible local model server running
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

Launch the interactive TUI:

```powershell
Set-Location C:\Users\amay\Code\Atwell.UnifiedPlatform\server\UnifiedPlatform.LlmEval
dotnet run
```

The default screen lets you:

- start a new run
- edit defaults
- inspect the task catalog
- inspect the leaderboard
- clean up previous preserved runs
- view help

The home screen keeps the larger hero banner, but run and submenu screens use a compact header so the terminal is mostly data.

## Live Run Hotkeys

While a run is active:

- `1` Overview
- `2` Queue
- `3` Model I/O
- `4` Validators
- `5` Task Detail
- `Tab` Cycle views
- `Left` / `Right` Move focus between panels
- `Up` / `Down` Scroll the focused panel
- `Page Up` / `Page Down` Jump-scroll the focused panel
- `Home` / `End` Jump to the start or end of the focused pane
- `P` Expand/collapse the prompt preview
- `R` Expand/collapse the response preview
- `L` Toggle concise vs verbose timeline
- `X` or `Esc` Cancel the run

Anything exposed as a CLI parameter for `run` is also configurable in the TUI, including:

- model name
- endpoint URL
- API key
- attempts
- repair rounds
- temperature
- max tokens
- request timeout
- vision image root
- keep worktrees
- repo root
- suite path
- run root
- task selection

When you start a run interactively, the TUI now asks for the model name first, then shows the full default configuration and lets you choose only the fields you want to edit. The default `max tokens` is `128000`.

List tasks from the command line:

```powershell
Set-Location C:\Users\amay\Code\Atwell.UnifiedPlatform
dotnet run --project server\UnifiedPlatform.LlmEval -- list-tasks
```

Show the saved-run leaderboard:

```powershell
Set-Location C:\Users\amay\Code\Atwell.UnifiedPlatform
dotnet run --project server\UnifiedPlatform.LlmEval -- leaderboard
```

Sort the leaderboard by efficiency:

```powershell
Set-Location C:\Users\amay\Code\Atwell.UnifiedPlatform
dotnet run --project server\UnifiedPlatform.LlmEval -- leaderboard --leaderboard-sort score-per-1k-tokens
```

Filter the leaderboard to matching model names:

```powershell
Set-Location C:\Users\amay\Code\Atwell.UnifiedPlatform
dotnet run --project server\UnifiedPlatform.LlmEval -- leaderboard --leaderboard-model qwen
```

Run the full suite against a local model:

```powershell
Set-Location C:\Users\amay\Code\Atwell.UnifiedPlatform
dotnet run --project server\UnifiedPlatform.LlmEval -- run --model qwen2.5-coder-14b
```

Run the checked-in fixture title-research vision benchmark:

```powershell
Set-Location C:\Users\amay\Code\Atwell.UnifiedPlatform
dotnet run --project server\UnifiedPlatform.LlmEval -- run --model gpt-4.1-mini --task vision-title-research-v1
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

Verify patch seeds:

```powershell
Set-Location C:\Users\amay\Code\Atwell.UnifiedPlatform
dotnet run --project server\UnifiedPlatform.LlmEval -- verify-seeds
```

Validate the checked-in vision benchmark package:

```powershell
Set-Location C:\Users\amay\Code\Atwell.UnifiedPlatform
dotnet run --project server\UnifiedPlatform.LlmEval -- validate-vision-benchmark --task vision-title-research-v1
```

Build a local runsheet dataset manifest from a spreadsheet:

```powershell
Set-Location C:\Users\amay\Code\Atwell.UnifiedPlatform
dotnet run --project server\UnifiedPlatform.LlmEval -- build-vision-dataset --vision-benchmark server\UnifiedPlatform.LlmEval\Assets\Vision\title-research-runsheet-v1\benchmark.json --vision-mapping server\UnifiedPlatform.LlmEval\Assets\Vision\title-research-runsheet-v1\spreadsheet-mapping.json --vision-spreadsheet C:\title-research\truth.xlsx --vision-image-root C:\title-research\png --vision-output server\UnifiedPlatform.LlmEval\Assets\Vision\title-research-runsheet-v1\dataset.local.json
```

Relative paths passed to `build-vision-dataset` and ad hoc `validate-vision-benchmark` commands are resolved from the current working directory. Paths stored in `suite.json` stay relative to the `UnifiedPlatform.LlmEval` project.

For the longer-term external-data workflow, keep the real PNG corpus outside the repo and generate `server\UnifiedPlatform.LlmEval\Assets\Vision\title-research-runsheet-v1\dataset.local.json`. That file is gitignored, the checked-in `dataset.local.example.json` shows the expected shape, and the dataset may use environment variables such as `%LLM_EVAL_TITLE_RESEARCH_IMAGE_ROOT%` in `defaultImageRoot`. The suite exposes this benchmark as the opt-in task `vision-title-research-runsheet-v1`, so the TUI can select it by task without changing CLI paths each time.

Run the local runsheet benchmark after generating `dataset.local.json`:

```powershell
Set-Location C:\Users\amay\Code\Atwell.UnifiedPlatform
dotnet run --project server\UnifiedPlatform.LlmEval -- run --model gpt-4.1-mini --task vision-title-research-runsheet-v1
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
- `.llm-eval-runs/<run-id>/reports/events.jsonl`
- `.llm-eval-runs/<run-id>/reports/runtime-summary.json`
- `.llm-eval-runs/<run-id>/artifacts/<task>/attempt-<n>/response.txt`
- validator logs, completion metrics, and applied file manifests
- for vision tasks: per-case prompts, responses, parsed JSON, score JSON, and a task summary under `.llm-eval-runs/<run-id>/artifacts/<task>/attempt-<n>/cases/`

If `--keep-worktrees` is set, the worktrees remain under `.llm-eval-runs/<run-id>/w/`.

If a run aborts with an exception, the harness now cleans up the created worktrees before exiting, even when `--keep-worktrees` was supplied.

`events.jsonl` is a chronological record of the run lifecycle, including task status changes, model requests, response parse failures, and validator completions. `runtime-summary.json` is a compact aggregate snapshot derived from that event stream.

Patch-task validators now run through a structured wrapper that emits machine-readable phase transitions while still preserving the raw validator output in the log. For existing suite commands the harness infers validator families from the command text, so `.NET` and `node` validators can surface phases such as `restore`, `build`, `test`, or `run` without requiring a full suite rewrite.

While a run is active in the TUI, press `X` or `Esc` to request cancellation. The harness will cancel the in-flight model/validator step, clean up created worktrees, and return you to the shell.

## Cleanup

Clean up preserved worktrees from all prior runs:

```powershell
Set-Location C:\Users\amay\Code\Atwell.UnifiedPlatform
dotnet run --project server\UnifiedPlatform.LlmEval -- cleanup
```

Clean up preserved worktrees for one run id:

```powershell
Set-Location C:\Users\amay\Code\Atwell.UnifiedPlatform
dotnet run --project server\UnifiedPlatform.LlmEval -- cleanup --run-id 20260317-045907-omnicoder-9b
```

## Scoring

- Analysis tasks: required-term match plus a small preferred-term bonus.
- Patch tasks: validator pass ratio for the best attempt.
- Vision tasks: weighted average structured extraction score across cases.
- Run summary: total score, binary-task pass rates, patch-task pass rate, analysis subtotal, and vision subtotal.

For model comparisons, use the same:

- suite version
- git revision
- endpoint settings
- temperature
- max tokens
- attempts

The leaderboard supports these sort keys:

- `overall`
- `patch`
- `analysis`
- `vision`
- `throughput`
- `score-per-second`
- `score-per-1k-tokens`
- `newest`

## Extending The Suite

Add a new task in `suite.json`.

For a new patch task:

1. Add a broken seed under `Assets/Seed/<task-id>/`.
2. Point `seedDirectory` to that seed.
3. Add `canonicalDirectory` if you want `verify-seeds` coverage.
4. Choose a `workspaceDirectory` that lives inside the worktree.
5. Restrict `editableFiles` to only the files the model should replace.
6. Add any `contextFiles`, per-task token/time overrides, static `fileAssertions`, and validator commands needed for the task.

For a new repo-grounding task:

1. Add the prompt.
2. Add concrete `contextFiles`.
3. Add `requiredTerms` that represent the minimum acceptable answer.

For a new vision-extraction task:

1. Add a benchmark package under `Assets/Vision/<benchmark-id>/`.
2. Define `benchmark.json` with `promptTemplate` and `fields`.
3. Define or compile `dataset.json` with document cases and ordered page images.
4. Add a `vision-extraction` task in `suite.json` that points to `benchmarkPath` and `datasetPath`.
5. Use `validate-vision-benchmark` before trusting leaderboard results.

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
- The suite now covers more realistic Angular and repo-style maintenance tasks, but it still does not benchmark long-horizon tool-using agents.
