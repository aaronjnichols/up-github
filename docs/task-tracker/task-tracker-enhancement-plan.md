# Task Tracker Enhancement Plan

## Summary

Prioritize individual-contributor productivity, with the first wave centered on capture and triage. Keep the first deliveries quick-win sized where possible, but allow a few AI-heavy additions where the existing mailbox, template, history, and requestor surfaces already give us useful input data.

Recommended order:

1. Persisted saved views and board-card preferences
2. Bulk triage actions in list view
3. Global quick-capture palette
4. AI-assisted task drafting
5. Guided mailbox triage queue
6. Similar-task / duplicate detection
7. Comment and history summarization
8. Personal "Next Up" queue
9. Snooze / follow-up workflow
10. Intake rules and template-backed defaults

## Key Changes

### 1. Persisted saved views and board-card preferences

- Add saved personal views for My Tasks and My Team: filter text, hide-completed, selected columns, sort/group choice, selected assignees, and board/list mode.
- Persist board-card field configuration instead of keeping it client-only.
- Add one default view plus user-managed named views.

### 2. Bulk triage actions in list view

- Add row selection and bulk updates for status, due date, priority, tags, assignees, and project move where allowed.
- Allow bulk complete/uncomplete and bulk archive-like cleanup for completed personal tasks.
- Keep all bulk actions optimistic in the client with rollback on error.

### 3. Global quick-capture palette

- Add a lightweight command-palette style task capture flow reachable from the existing shortcut model.
- Pre-fill from recent project, recent tags, recent assignees, and last-used defaults.
- Support paste-first capture so users can dump an email snippet or rough note, then refine fields inline.

### 4. AI-assisted task drafting

- From free text, comments, or pasted email text, generate suggested title, cleaned summary, priority, due-date hint, tags, and suggested project/template.
- Keep the user in control: AI produces editable suggestions, never auto-saves silently.
- Reuse current requestor and mailbox metadata when available.

### 5. Guided mailbox triage queue

- Build on current mailbox preview/import surfaces so imported emails can be reviewed as "create task", "append comment", "reference only", or "discard".
- Show AI suggestions next to the existing mailbox classification.
- Let users approve multiple queued items in one pass.

### 6. Similar-task / duplicate detection

- During create/import/update, surface likely duplicates based on title, requestor, mailbox thread metadata, recent comments, and project scope.
- Offer "open existing", "append as comment", or "create anyway".

### 7. Comment and history summarization

- Generate short AI summaries for long comment threads and noisy history trails.
- Target the "I reopened this task after a week" use case.
- Keep generated summaries ephemeral or cached separately from the canonical history log.

### 8. Personal "Next Up" queue

- Add a focused queue separate from the full backlog.
- Rank by due date, priority, staleness, recent activity, and optional AI recommendation.
- Allow pinning a few tasks manually so the queue is not fully opaque.

### 9. Snooze / follow-up workflow

- Add a "later" state driven by `snoozeUntilUtc` rather than overloading status.
- Hide snoozed tasks from default active views until the follow-up date arrives.
- Support one-click presets like tomorrow, next week, and custom date.

### 10. Intake rules and template-backed defaults

- Let users define simple rules for mailbox/task intake: route to project, apply default tags/status/priority, set requestor handling, and optionally suggest a template.
- Keep rules deterministic and auditable before adding heavier AI routing.
- Use current template/project structures instead of inventing a separate workflow engine.

## Public API / Type Changes

### Settings and personalization

- Expand `UserSettingsViewModel` to include:
  - saved views
  - persisted board-card config
  - quick-capture defaults
  - preferred "Next Up" settings
- Add endpoints under `/settings` or a sibling `/views` surface for CRUD of saved views.

### Tasks

- Extend task types/view models with:
  - `snoozeUntilUtc`
  - optional `aiSummary`
  - optional `sourceMetadata` for mailbox/paste origin
  - optional `nextUpRank` or derived queue metadata returned by the API
- Add bulk task mutation endpoint, recommended as `POST /tasks/bulk-update`.

### AI assistance

- Add explicit opt-in assistant endpoints rather than baking AI into normal save paths:
  - `POST /tasks/ai-draft`
  - `POST /tasks/similar`
  - `POST /tasks/{id}/summary`
- Extend mailbox preview/triage response to include:
  - AI suggestions
  - confidence
  - recommended action
  - duplicate candidates

### Intake rules

- Add project-scoped mailbox/intake rule types and endpoints, likely under `/projects/{projectId}/mailbox-rules`.
- Rule shape should remain simple in v1: condition set, default field assignments, enabled flag, and audit metadata.

## Test Plan

### Client

- Saved views persist across reloads and route changes.
- Bulk triage updates visible rows and rolls back cleanly on failure.
- Quick capture supports paste-first, recent defaults, and keyboard-only use.
- Mailbox triage queue handles mixed create/comment/reference items.
- Snoozed tasks disappear from default active views and reappear when due.

### Server

- Bulk update enforces project membership and per-field authorization.
- AI endpoints are advisory only and never mutate tasks directly.
- Duplicate detection stays project-aware and does not suppress valid creates.
- Snooze logic does not break completed-task behavior or history.
- Intake rules apply deterministically and write audit/history records.

### Acceptance scenarios

- A user pastes an email into quick capture and gets an editable draft in under a few seconds.
- A user triages 20 tasks from list view without opening 20 separate task forms.
- A user reconnecting after a week can understand a task from summary + history without reading the full thread.
- A mailbox admin can review and approve imported items instead of accepting a blind import.

## Assumptions And Defaults

- Prioritize contributor productivity over manager reporting for this pass.
- Favor quick wins first, but include AI where it plugs into existing mailbox/task/history data.
- Keep AI assistive, reversible, and user-confirmed rather than autonomous.
- Reuse the current Task Tracker module boundaries and route structure instead of creating a separate app.
- Treat the top 3 items as the recommended first delivery slice: saved views/preferences, bulk triage, and quick capture. The first AI-heavy slice should be mailbox triage, because the module already has mailbox preview, classification, and ingestion plumbing.
