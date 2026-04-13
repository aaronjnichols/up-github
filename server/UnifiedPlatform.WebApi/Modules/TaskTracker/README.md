# Task Tracker

Canonical inventory of the current Task Tracker feature surface exposed through the Angular routes under `/task-tracker` and the matching Web API module rooted at `/task-tracker`.

This README was checked against the current module registrations in `Module.cs`, the endpoint files under `Endpoints/`, the client routes/services under `client/src/app/modules/taskTracker`, and the checked-in test inventory under `client/e2e/task-tracker` and `server/UnifiedPlatform.Test`.

## Scope

Task Tracker currently covers:

- My Tasks
- My Team
- Project workspaces
- Template management and project creation from templates
- Task comments, history, attachments, requestor metadata, assignees, tags, statuses, custom fields, and list-column settings
- Project notification settings and shared mailbox connection management
- Vision-backed team hierarchy lookup
- Realtime fan-out through SignalR/BroadcastChannel plus internal mailbox-event notifications
- Email-to-task and email-to-comment ingestion through the background mailbox worker

## Route And Workspace Inventory

### Client routes

- `/task-tracker`
  - My Tasks workspace
  - List and Board views
  - Personal filters, hide-completed toggle, keyboard shortcuts, personal settings, and task create/edit flows
- `/task-tracker/tasks/:taskId`
  - Deep-linked task detail view for personal tasks
- `/task-tracker/my-team`
  - Team workspace
  - Team filters, list and board views, quick task actions, and team column/settings flows
- `/task-tracker/projects/:projectId`
  - Project workspace
  - Project list and board views, project settings, mailbox management, template creation, member management, and project-scoped task editing
- `/task-tracker/projects/:projectId/tasks/:taskId`
  - Deep-linked task detail view for project tasks
- `/task-tracker/templates`
  - Template gallery, apply flow, and template editor

### Primary UI surfaces

- Sidebar with My Tasks, My Team, Templates, and project navigation
- Task list/grid
- Kanban board
- Task editor shell and split-pane detail view
- Task comments feed
- Task history panel
- Task attachment manager
- Task sub-task panel
- Project form
- Template gallery and template editor
- Tag manager
- Status manager
- Custom field manager
- Task list column settings
- Mailbox connection manager
- Keyboard shortcuts help and task sync state

## Feature Inventory By Domain

### Tasks

- Create, update, delete, complete, and uncomplete
- Personal tasks, team tasks, and project tasks
- List and board presentation
- Deep-linked task details for personal and project tasks
- Inline edits for common fields
- Reorder single tasks and bulk reorder task sets
- Due date, priority, status, tags, description, requestor, and custom field editing
- Add and remove assignees
- Parent/sub-task relationships
- Task attachments with upload, list, and delete
- Task history retrieval

### Projects

- List my projects
- Create, update, delete, and reorder projects
- Load project tasks with visible-column metadata
- Project member add, role update, and remove
- Project-specific notification preferences
- Project-level task counts and completion counts
- Project settings for sub-task behavior and sub-task assignee overrides
- Project-specific task views and visible columns
- Create a template from a project
- Connect, preview, update, search, and disconnect shared mailbox integrations for a project

### My Tasks

- Personal task list and board
- Search and hide-completed filtering
- Personal statuses
- Personal custom fields
- Personal task list columns
- Personal board-card settings, including personal sub-task behavior

### My Team

- Team task list and board
- Team member metadata returned with the task payload
- Team filters and quick-complete actions
- Team-specific visible columns
- Vision-backed hierarchy lookup for scope resolution

### Templates

- List templates and load a specific template
- Create a template from an existing project
- Update and delete templates
- Apply a template to create a new project
- Template member add, role update, and remove
- Template custom fields and column configuration through the editor experience

### Tags

- List personal tags
- List project tags
- Create, update, and delete tags
- Use tags on tasks

### Statuses

- List personal statuses
- List project statuses
- Create, update, delete, and reorder statuses

### Custom Fields

- List personal custom fields
- List project custom fields
- Create, update, delete, and reorder custom fields
- Add and delete selectable options
- Persist task-level date and employee custom field values

### Comments, History, And Realtime

- List, create, update, and delete task comments
- Task history with task, assignee, custom-field, attachment, template, and mailbox-origin events
- SignalR notifications for project-scoped changes
- BroadcastChannel task sync across browser tabs
- Internal mailbox-event endpoint for realtime fan-out after background email processing

### User, Org, And Mailbox Integration

- Current-user settings lookup and update
- User search for pickers
- User photo lookup and sync
- Vision hierarchy lookup for My Team
- Shared mailbox search through Microsoft Graph
- Background email ingestion that can create tasks, append comments from replies, import attachments, and write task history

## Permissions And Role Differences

### Module roles

- `User`
  - Baseline Task Tracker module access
- `Admin`
  - Baseline module access plus elevated admin-only capabilities
- `ExchangeAdmin`
  - Required by the mailbox-connection service for shared mailbox management

### Project roles

- `Admin`
  - Full project edit access
  - Member management
  - Project settings, statuses, tags, custom fields, columns, mailbox configuration, and template save flows
- `User`
  - Standard project member access
  - Task editing inside allowed project scope

### Special authorization rules

- Shared mailbox endpoints require normal Task Tracker module access at the endpoint layer and an additional `ExchangeAdmin` claim inside `MailboxConnectionService`.
- Internal mailbox event fan-out uses the `TaskTrackerInternalApiKeyVerification` policy rather than normal user roles.

### Task behavior rules

- Personal tasks do not use project membership rules.
- Project tasks can inherit or restrict sub-task assignee behavior based on project settings.
- Parent tasks cannot be completed while incomplete sub-tasks remain.
- Nested sub-tasks are not supported.

## Backing API Surface

All endpoints below are rooted at `/task-tracker`.

### Projects

- `GET /projects`
- `GET /projects/{id}`
- `POST /projects`
- `PUT /projects/{id}`
- `DELETE /projects/{id}`
- `POST /projects/reorder`
- `GET /projects/{id}/tasks`
- `GET /projects/{projectId}/notification-settings`
- `PUT /projects/{projectId}/notification-settings`
- `POST /projects/{id}/members`
- `PUT /projects/{id}/members/{email}`
- `DELETE /projects/{id}/members/{email}`

### Tasks

- `GET /tasks`
- `GET /tasks/team`
- `GET /tasks/{id}`
- `POST /tasks`
- `PUT /tasks/{id}`
- `DELETE /tasks/{id}`
- `POST /tasks/{id}/complete`
- `POST /tasks/{id}/uncomplete`
- `POST /tasks/{id}/assignees`
- `DELETE /tasks/{id}/assignees/{email}`
- `GET /tasks/{id}/history`
- `PUT /tasks/{id}/reorder`
- `PUT /tasks/reorder`
- `GET /tasks/{id}/attachments`
- `POST /tasks/{id}/attachments`
- `DELETE /tasks/{id}/attachments/{attachmentId}`

### Comments

- `GET /tasks/{taskId}/comments`
- `POST /tasks/{taskId}/comments`
- `PUT /tasks/{taskId}/comments/{commentId}`
- `DELETE /tasks/{taskId}/comments/{commentId}`

### Tags

- `GET /tags/my`
- `GET /tags/project/{projectId}`
- `POST /tags`
- `PUT /tags/{id}`
- `DELETE /tags/{id}`

### Statuses

- `GET /statuses/personal`
- `GET /projects/{projectId}/statuses`
- `POST /statuses`
- `PUT /statuses/{id}`
- `DELETE /statuses/{id}`
- `POST /projects/{projectId}/statuses/reorder`
- `POST /statuses/personal/reorder`

### Custom fields

- `GET /custom-fields/personal`
- `GET /projects/{projectId}/custom-fields`
- `GET /custom-fields/{id}`
- `POST /custom-fields`
- `PUT /custom-fields/{id}`
- `DELETE /custom-fields/{id}`
- `POST /projects/{projectId}/custom-fields/reorder`
- `POST /custom-fields/personal/reorder`
- `POST /custom-fields/{fieldId}/options`
- `DELETE /custom-fields/options/{optionId}`

### Task list columns

- `GET /projects/{projectId}/task-list-columns`
- `PUT /projects/{projectId}/task-list-columns`
- `POST /projects/{projectId}/task-list-columns/reset`
- `GET /personal/task-list-columns`
- `PUT /personal/task-list-columns`
- `POST /personal/task-list-columns/reset`
- `GET /team/task-list-columns`
- `PUT /team/task-list-columns`
- `POST /team/task-list-columns/reset`

### Templates

- `GET /templates`
- `GET /templates/{id}`
- `POST /templates/from-project`
- `POST /templates/{id}/apply`
- `PUT /templates/{id}`
- `DELETE /templates/{id}`
- `POST /templates/{id}/members`
- `POST /templates/{id}/members/{email}`
- `PUT /templates/{id}/members/{email}`
- `DELETE /templates/{id}/members/{email}`

### User, org, and settings

- `GET /users/search`
- `GET /users/{entraId}/photo`
- `POST /users/{entraId}/photo/sync`
- `GET /vision/hierarchy`
- `GET /settings`
- `PUT /settings`

### Mailbox integration

- `GET /projects/{projectId}/mailbox-connection`
- `POST /projects/{projectId}/mailbox-connection`
- `PUT /projects/{projectId}/mailbox-connection`
- `DELETE /projects/{projectId}/mailbox-connection`
- `POST /projects/{projectId}/mailbox-preview`
- `GET /projects/{projectId}/shared-mailboxes`
- `POST /internal/mailbox-events`

## Current Automated Coverage

### Client E2E

- `client/e2e/task-tracker/my-tasks.spec.ts`
  - create, edit, complete/uncomplete, filter, and hide-completed flows
- `client/e2e/task-tracker/project-workflow.spec.ts`
  - project task create/edit, board move, drag payload handling, and deep-link close fallback
- `client/e2e/task-tracker/essential-settings.spec.ts`
  - personal board settings, project settings, and project notification preferences
- `client/e2e/task-tracker/create-project.spec.ts`
  - blank project creation from the sidebar modal

### Client unit/spec coverage

- Route specs exist for `task-tracker.routes.ts`.
- View specs exist for layout, My Tasks, My Team, and Project flows.
- Component specs exist for board, board columns, cards, list, task editor shell, task form/header/property grid/sub-task panel/history/attachments, comments feed, sidebar, project form, template editor, mailbox connection manager, tag picker/item/manager, status manager, custom field input/manager, refresh button, task sync state, and tab UI.
- Service specs exist for task, project, comment, user search, vision, SignalR/store sync, mailbox connection, and other task-tracker support services.

### Server module tests

- `server/UnifiedPlatform.Test/WebApi/Modules/TaskTracker/Services/TaskServiceMyTeamTests.cs`
  - hierarchy resolution, duplicate employee handling, domain-qualified usernames, parent inclusion, attachment hydration, and completion guard behavior
- `server/UnifiedPlatform.Test/WebApi/Modules/TaskTracker/Services/TaskServiceAssignmentEmailTests.cs`
  - assignment email queueing, opt-out behavior, self-assignment suppression, and personal-task suppression
- `server/UnifiedPlatform.Test/WebApi/Modules/TaskTracker/Services/TaskServiceAttachmentTests.cs`
  - attachment retrieval, add/remove authorization, and attachment history
- `server/UnifiedPlatform.Test/WebApi/Modules/TaskTracker/Services/TaskServiceHistoryTests.cs`
  - parent changes, assignee propagation history, and reorder history
- `server/UnifiedPlatform.Test/WebApi/Modules/TaskTracker/Services/TaskServiceRequestorTests.cs`
  - requestor user/email persistence and hydration
- `server/UnifiedPlatform.Test/WebApi/Modules/TaskTracker/Services/TaskServiceDateCustomFieldTests.cs`
  - task date custom-field round-tripping
- `server/UnifiedPlatform.Test/WebApi/Modules/TaskTracker/Services/TaskServiceEmployeeCustomFieldTests.cs`
  - task employee custom-field round-tripping
- `server/UnifiedPlatform.Test/WebApi/Modules/TaskTracker/Services/CustomFieldServiceDateTests.cs`
  - date normalization, validation, and history writes
- `server/UnifiedPlatform.Test/WebApi/Modules/TaskTracker/Services/CustomFieldServiceEmployeeTests.cs`
  - employee custom-field persistence, hydration, and history writes
- `server/UnifiedPlatform.Test/WebApi/Modules/TaskTracker/Services/MailboxConnectionServiceTests.cs`
  - mailbox connect/update/disconnect/get, shared mailbox search, preview modes, admin enforcement, and backlog/import rules
- `server/UnifiedPlatform.Test/WebApi/Modules/TaskTracker/Services/ProjectNotificationSettingsServiceTests.cs`
  - notification-settings persistence and audit fields
- `server/UnifiedPlatform.Test/WebApi/Modules/TaskTracker/Services/ProjectTemplateServiceHistoryTests.cs`
  - template-apply task history

### Server endpoint and security tests

- `server/UnifiedPlatform.Test/WebApi/Modules/TaskTracker/Endpoints/TaskAttachmentEndpointsTests.cs`
  - attachment endpoint success and validation/error responses
- `server/UnifiedPlatform.Test/WebApi/Modules/TaskTracker/Endpoints/InternalMailboxEventsEndpointsTests.cs`
  - internal mailbox-event validation and task/comment fan-out behavior
- `server/UnifiedPlatform.Test/WebApi/Modules/TaskTracker/Security/TaskTrackerInternalApiKeyHandlerTests.cs`
  - internal API key success and failure handling

### Background service and notifier tests

- `server/UnifiedPlatform.Test/Service/EmailToTaskWorkerTests.cs`
  - task/comment creation from email, reply trimming, requestor resolution, attachment import, delta-link behavior, delete-processed-email behavior, bootstrap/backfill logic, and rollback behavior on failures
- `server/UnifiedPlatform.Test/Service/TaskTrackerRealtimeNotifierTests.cs`
  - realtime notifier payloads and route headers

## Remaining Coverage Gaps

Based on the current checked-in tests, the thinnest areas are still:

- End-to-end coverage for template management beyond project creation from a template source
- End-to-end coverage for shared mailbox connection flows
- End-to-end coverage for project member management, tag management, status management, and custom-field management
- Server tests for broader project/template permission boundaries outside the mailbox-specific authorization path

## Working Rules For Future Updates

- Update this README when routes, endpoints, roles, or major feature surfaces change.
- Prefer mocked Playwright coverage for broad deterministic UI flows.
- Prefer server/service tests for business rules, authorization, history, email-ingestion behavior, and state transitions.
- Do not mark a surface as covered unless a checked-in test exercises it.
