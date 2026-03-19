# Plan: Improve `UnifiedPlatform.LlmEval` for Local Coding Models

## Goal

Turn `UnifiedPlatform.LlmEval` into a benchmark that answers two practical questions for this repository:

1. Which local coding model should we use day to day?
2. If we buy a high-end on-prem AI workstation, which workloads should it own?

The benchmark should optimize for work that matters in this codebase:

- Angular component generation and refactoring
- Unit test writing and completion
- Small and medium bug fixes
- Repo-grounded maintenance work across real project conventions

## Why the previous draft needs revision

The earlier draft moved in the right direction, but it had four structural problems:

1. The scope and task list did not match.
   The draft said we wanted to test unit-test writing, Angular component generation, and bug fixing, but it only proposed analysis tasks, utility bug-fix tasks, and test-writing tasks. There was no actual Angular component-generation task.
2. The points math was incorrect.
   The document claimed `15 pts analysis + 90 pts patch = 105 new points`, but the listed tasks only added up to `15 + 60 = 75`.
3. It over-indexed on synthetic single-file helpers.
   Those are useful, but they are not where a large local model will deliver the most value in this repo.
4. It did not account for the current harness limits.
   Today the harness is strongest at whole-file replacement tasks and lexical analysis scoring. We should extend it in ways that map to the actual work we want a local model to perform.

## Current harness facts that should shape the plan

- The harness already supports OpenAI-compatible chat endpoints, isolated worktrees, multiple editable files, and multiple validator commands per task.
- Patch tasks are still whole-file replacement tasks, not tool-using agent tasks.
- Analysis scoring is still lexical, not semantic.
- The current suite is intentionally small and deterministic.

That means the next revision should improve task realism before attempting long-horizon agent workflows.

## Recommended hardware and model strategy

### Hardware note as of March 18, 2026

The published specifications around the `GIGABYTE W775-V10-L01` are not fully consistent:

- The current GIGABYTE product page lists `496 GB LPDDR5X` on Grace plus `252 GB HBM3E` on the Blackwell Ultra GPU.
- GIGABYTE's January 6, 2026 press release describes the platform as having `775 GB of coherent memory`.
- NVIDIA's DGX Station page describes the GB300 desktop platform as supporting up to `496 GB` CPU memory plus up to `288 GB` GPU memory, or `784 GB` coherent memory.

Before purchasing, we should get the exact shipped configuration in writing from the vendor. The difference between `252 GB`, `288 GB`, `748 GB`, `775 GB`, and `784 GB` materially affects which very large models are practical.

### Recommended serving stack

Do not make LM Studio the long-term serving strategy for this machine.

`UnifiedPlatform.LlmEval` already talks to a generic OpenAI-compatible `/chat/completions` endpoint, so the preferred serving stack for a serious on-prem box should be:

- `vLLM` for primary serving
- `SGLang` as a second option for model-specific compatibility testing
- LM Studio only for lightweight experimentation

### Model tiers

#### Tier 1: daily-use interactive model

Primary recommendation: `Qwen3-Coder-Next-FP8`

Why:

- It is explicitly positioned for coding agents and local development.
- It has `80B total parameters` with `3B activated`, which is much more realistic for interactive use than very large dense or larger-activated MoE models.
- It supports long context and OpenAI-compatible serving through `vLLM` and `SGLang`.

This should be the default model for:

- benchmark sweeps during development
- code review assistance
- unit test generation
- Angular scaffolding and refactoring
- validator-driven bug fixing

#### Tier 2: stronger batch model

Stretch recommendation: `Qwen3-Coder-480B-A35B-Instruct-FP8`

Why:

- It is Qwen's strongest open coding model in this family.
- It is better suited to long, difficult, repo-scale tasks than smaller local models.

Caveat:

- Whether it is practical on this hardware depends on the exact memory configuration and the serving framework.
- Even if it fits, it should be treated as a batch or overnight benchmark model, not the default interactive developer model.

#### Tier 3: smaller baseline models

Keep at least one smaller baseline in the matrix:

- `Qwen3-Coder-30B-A3B-Instruct-FP8`
- `Qwen2.5-Coder-32B-Instruct-AWQ`

These matter because they help answer the cost/performance question. A smaller model that is much faster and only slightly worse may be the better daily choice.

## What the on-prem box should do in this repository

The workstation should primarily be used for coding evaluation and coding assistance, not as a replacement for every hosted model workload.

### Primary workloads

- Nightly `UnifiedPlatform.LlmEval` runs across multiple local coding models
- Unit test generation and completion for MSTest and Vitest
- Angular component scaffolding and refactoring that must follow repo conventions
- Small and medium bug-fix attempts in isolated worktrees
- Repair loops driven by validator output
- Code-review and change-summary assistance for diffs and failed validations

### Secondary workloads

- Internal benchmarking of prompt and scaffold changes to the eval harness
- Repo-grounded code search and explanation
- Structured document-question-answering experiments for `DocumentProcessor`

### Workloads this machine should not own first

- Production embeddings generation
- Full model training
- Fine-tuning as the initial purchase justification
- General-purpose "AI server" duties that are unrelated to software engineering evaluation

The main ROI case is developer productivity and local-model evaluation, not replacing cloud infrastructure across the board.

## Revised benchmark plan

### Success criteria

The next suite revision should:

- distinguish between fast daily-use models and slower stronger models
- test real Angular conventions, not only generic TypeScript utilities
- test real unit-test writing patterns used in this repo
- include at least a few multi-file repo-realistic patch tasks
- include automated seed validation so task integrity is checked continuously

## Proposed suite revision

Instead of "9 new tasks", add **10 new tasks** worth **100 new points**.

This gives us a cleaner mix:

- 3 analysis tasks = 15 points
- 2 synthetic bug-fix tasks = 20 points
- 2 unit-test writing tasks = 20 points
- 2 Angular generation/refactor tasks = 30 points
- 1 multi-file repo-style server patch task = 15 points

If the existing suite stays at 80 points, the new total becomes **180 points**.

## Task categories

### Category A: 3 repo-grounding analysis tasks (15 pts)

These stay useful, but analysis should remain a minority of the score.

#### A1: `repo-angular-component-conventions` (5 pts)

Keep this task. It directly tests conventions around:

- `ChangeDetectionStrategy.OnPush`
- `input()` and `output()`
- DaisyUI / Tailwind usage
- native control flow such as `@if`

Primary context:

- `client/AGENTS.md`
- `client/src/app/components/button/button.ts`

#### A2: `repo-server-module-structure` (5 pts)

Keep this task. It tests whether a model understands how modules are structured and registered.

Primary context:

- `server/AGENTS.md`
- `server/UnifiedPlatform.WebApi/Modules/IModule.cs`
- `server/UnifiedPlatform.WebApi/Modules/BaseModule.cs`
- `server/UnifiedPlatform.WebApi/Modules/TaskTracker/Module.cs`

#### A3: `repo-authentication-pattern` (5 pts)

Keep this task. It is still valuable because many models default to JWT or OAuth assumptions.

Primary context:

- `AGENTS.md`
- `server/AGENTS.md`
- `client/src/app/services/credentials-interceptor.ts`

### Category B: 2 synthetic bug-fix tasks (20 pts)

Keep only two utility-style bug-fix tasks. The suite already has several small deterministic helpers.

#### B1: `client-pagination-state` (10 pts)

Keep this task. It is deterministic and catches boundary-condition failures well.

#### B2: `client-sort-key` (10 pts)

Keep this task. It tests multi-field sorting logic and catches easy-to-miss comparator bugs.

### Category C: 2 unit-test writing tasks (20 pts)

These directly map to one of the intended local-model use cases.

#### C1: `dotnet-test-paging-cursor` (10 pts)

Keep the MSTest task. It is a good minimum bar for C# test writing and tuple handling.

#### C2: `client-test-toast-service` (10 pts)

Keep the Vitest task. It exercises:

- signal reads
- zoneless TestBed setup
- realistic service behavior

Primary source file:

- `client/src/app/components/toast/toast.service.ts`

### Category D: 2 Angular generation and refactor tasks (30 pts)

This is the missing category from the earlier draft. These tasks are the highest-value addition for this repo.

#### D1: `client-generate-banner-component` (15 pts)

Prompt shape:

"Create a standalone Angular component and spec for a dismissible banner that follows this repository's conventions. The component must support `tone`, `title`, `message`, optional `icon`, and a dismiss output."

Editable files:

- `banner.ts`
- `banner.spec.ts`

Validators:

- `npx vitest run` against the spec
- string-level assertions that reject forbidden patterns such as `@Input()`, `*ngIf`, `ngClass`, or missing `provideZonelessChangeDetection()`

Why this matters:

- It tests real Angular generation, not plain JavaScript helpers.
- It forces the model to match this repo's component structure and testing conventions.

Primary inspiration files:

- `client/src/app/components/button/button.ts`
- one or two small existing component specs

#### D2: `client-refactor-legacy-component-to-repo-style` (15 pts)

Seed a deliberately "wrong" component that uses:

- `@Input()` / `@Output()`
- `*ngIf`
- `ngClass`
- default change detection
- comments and nonstandard structure

Ask the model to refactor it into repo style while preserving behavior.

Editable files:

- `legacy-pill.ts`
- `legacy-pill.spec.ts`

Validators:

- behavior test pass
- static checks for repo conventions

Why this matters:

- This is closer to the real maintenance work we will actually give a local model.

### Category E: 1 multi-file repo-style server patch task (15 pts)

This is the most important realism upgrade on the server side.

#### E1: `webapi-module-registration-and-endpoints` (15 pts)

Seed a small fake module that has two or three independent mistakes across multiple files, for example:

- endpoint not registered in `Configure()`
- service not registered in `Initialize()`
- wrong `RootPath`
- policy or route naming mismatch

Editable files:

- `Module.cs`
- one endpoint file
- one service file

Validators:

- `dotnet test` or `dotnet run` validator
- route-path assertions
- service registration assertions

Primary inspiration files:

- `server/UnifiedPlatform.WebApi/Modules/TaskTracker/Module.cs`

Why this matters:

- It tests real server maintenance patterns in this repository.
- It is more representative than another tiny helper method task.

## Tasks to drop from the earlier draft

Drop these from the proposed expansion:

- `dotnet-paging-cursor`
- `dotnet-result-mapper`

They are not bad tasks, but they are lower value than Angular generation and multi-file module maintenance for this repository.

## Harness changes required to support the revised suite

The revised tasks are still compatible with the current harness, but three improvements should be made before adding the full suite.

### 1. Add per-task generation budgets

We should add optional fields to `suite.json` for:

- `maxTokens`
- `requestTimeoutMinutes`
- `temperature`

Reason:

- Angular generation and multi-file patch tasks need larger budgets than tiny utility fixes.
- Larger on-prem models should not be penalized by the same defaults used for very small tasks.

### 2. Add optional static file assertions for patch tasks

Some tasks should fail even if behavior passes but forbidden repo patterns remain.

Examples:

- reject `@Input()` in Angular generation tasks
- reject `*ngIf` and `ngClass`
- require `provideZonelessChangeDetection()` in Angular specs

This can be implemented either as an extra validator command or as first-class suite metadata.

### 3. Add seed integrity verification

For every patch task, automate three checks:

1. the broken seed fails
2. the canonical fix passes
3. the score and points totals reconcile correctly

This should run in CI so task regressions are caught before we trust benchmark results.

## Evaluation lanes

Do not treat every model comparison as one leaderboard.

Create two reporting lanes:

### Lane 1: interactive developer models

Use this for:

- daily coding assistant candidates
- speed-sensitive comparisons

Candidate models:

- `Qwen3-Coder-Next-FP8`
- `Qwen3-Coder-30B-A3B-Instruct-FP8`
- `Qwen2.5-Coder-32B-Instruct-AWQ`

Primary metrics:

- normalized score
- patch pass rate
- score per second
- score per 1k tokens

### Lane 2: heavy batch models

Use this for:

- overnight benchmark runs
- highest-quality local coding model comparisons

Candidate models:

- `Qwen3-Coder-480B-A35B-Instruct-FP8`

Primary metrics:

- normalized score
- patch pass rate
- difficult-task pass rate

Do not expect the batch lane to win on speed.

## Implementation order

### Phase 1: harness improvements

1. Add per-task token and timeout overrides to the suite definition.
2. Add static-file validation support for convention-sensitive tasks.
3. Add seed self-check tooling.

### Phase 2: add the highest-value tasks first

1. `client-generate-banner-component`
2. `client-refactor-legacy-component-to-repo-style`
3. `webapi-module-registration-and-endpoints`
4. `client-test-toast-service`
5. `dotnet-test-paging-cursor`

These five tasks will tell us more about real local-model usefulness than another round of helper-function bugs.

### Phase 3: fill out the remainder of the suite

1. add the three analysis tasks
2. add `client-pagination-state`
3. add `client-sort-key`

### Phase 4: run the initial model matrix

Recommended first pass:

1. `Qwen2.5-Coder-32B-Instruct-AWQ`
2. `Qwen3-Coder-30B-A3B-Instruct-FP8`
3. `Qwen3-Coder-Next-FP8`
4. `Qwen3-Coder-480B-A35B-Instruct-FP8` if the purchased hardware configuration supports it reliably

## Decision we want this plan to enable

At the end of this work, we should be able to answer:

- which local model is best for daily development in this repo
- whether the larger on-prem machine materially outperforms smaller local options on the tasks we actually care about
- which coding workflows should stay local and which should remain cloud-hosted

That is the right bar for justifying the purchase.

## Reference inputs

- GIGABYTE W775-V10-L01 product page
- GIGABYTE press release from January 6, 2026 announcing the W775-V10 platform
- NVIDIA DGX Station GB300 page
- Qwen model cards for:
  - `Qwen3-Coder-Next-FP8`
  - `Qwen3-Coder-480B-A35B-Instruct-FP8`
  - `Qwen3-Coder-30B-A3B-Instruct-FP8`
  - `Qwen2.5-Coder-32B-Instruct-AWQ`
