# Task Tracker

Canonical inventory of the Task Tracker feature surface exposed by `http://localhost:4200/task-tracker` and the matching `/task-tracker` Web API module.

## Scope

This module covers the My Tasks, My Team, Project, and Templates workspaces, plus shared task, project, tag, status, custom field, comment, column, settings, user search/photo, and Vision-driven team features.

The current test strategy for the first pass is mocked-UI-first for broad client coverage, with targeted server tests for rule-heavy behavior that is expensive to verify only through the UI.

## Route And Workspace Inventory

### Client routes

- `/task-tracker`
  - My Tasks workspace
  - List and Board views
  - Personal search, hide-completed toggle, keyboard shortcuts, personal settings, and task creation/editing
- `/task-tracker/my-team`
  - Team task workspace
  - Assignee filtering, team settings, list and board views, and quick task actions
- `/task-tracker/projects/:projectId`
  - Project workspace
  - Project-specific list and board views, project settings, member management, and project-scoped task editing
- `/task-tracker/projects/:projectId/tasks/:taskId`
  - Deep-linked task detail view for project tasks
- `/task-tracker/templates`
  - Template gallery and template editor entry point

### Primary UI surfaces

- Sidebar project navigation
- Task grid/list
- Kanban board
- Task detail form shell
- Comment feed
- History view
- Template editor
- Project form
- Tag manager
- Custom field manager
- Task list column settings
- Status manager

## Feature Inventory By Domain

### Tasks

- Create, update, delete
- Complete and uncomplete
- Reorder single task and bulk task ordering
- List and board presentation
- Inline edits for common fields
- Deep-linked task details
- Assignee updates
- Due date, priority, status, tags, description, and custom field editing
- Parent and sub-task relationships
- Task history

### Projects

- List my projects
- Create, update, delete, and reorder projects
- Project member add, role update, and remove
- Project-level task counts and completion counts
- Project settings for sub-tasks and sub-task assignee overrides
- Project-specific task views and visible columns
- Save project as template

### My Tasks

- Personal task list and board
- Search and hide-completed filtering
- Personal settings
- Personal statuses
- Personal custom fields
- Personal task list column configuration

### My Team

- Team task list and board
- Team member filter chips
- Task editing with team membership context
- Quick complete actions
- Team-specific columns and settings
- Vision-backed hierarchy lookup for team scope

### Templates

- Template gallery
- Template refresh
- Template edit
- Template member management
- Template custom fields
- Template columns
- Apply template to create a project

### Tags

- List my tags
- List project tags
- Create, update, delete tags
- Add tags to tasks

### Statuses

- List personal statuses
- List project statuses
- Create, update, delete statuses
- Reorder statuses

### Custom Fields

- List personal custom fields
- List project custom fields
- Create, update, delete custom fields
- Reorder custom fields
- Add and delete selectable options
- Persist task custom field values

### Comments And History

- List task comments
- Create, update, delete comments
- Task history retrieval
- Notification-triggered comment and task updates

### User And Org Integration

- Current user lookup
- User search for pickers
- User photo lookup and sync
- Vision hierarchy lookup for My Team

### Shared Client Behavior

- BroadcastChannel task sync across tabs
- SignalR-driven refresh and presence-style updates
- Deep-link fallback when task or project context is invalid
- Responsive split-pane task editor behavior
- Keyboard shortcut entry points

## Permissions And Role Differences

### Project roles

- `Admin`
  - Full project edit access
  - Member management
  - Project settings, tags, statuses, custom fields, columns, and template save flows
- `User`
  - Standard project member access
  - Task editing inside allowed project scope

### Task context differences

- Personal tasks cannot use project membership rules and do not allow assignees in the same way as project tasks.
- Project tasks can inherit or override assignee behavior based on project settings.
- Parent tasks cannot be completed while incomplete sub-tasks remain.
- Nested sub-tasks are not supported.

### Template access

- Template editing and management are admin-oriented.
- Template application is available through the project creation flow.

## Backing API Surface

All endpoints are rooted at `/task-tracker`.

### Projects

- `GET /projects`
- `GET /projects/{id}`
- `POST /projects`
- `PUT /projects/{id}`
- `DELETE /projects/{id}`
- `POST /projects/reorder`
- `GET /projects/{id}/tasks`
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

### Tags

- `GET /tags`
- `GET /projects/{id}/tags`
- `POST /tags`
- `PUT /tags/{id}`
- `DELETE /tags/{id}`

### Statuses

- `GET /statuses/personal`
- `GET /projects/{id}/statuses`
- `POST /statuses`
- `PUT /statuses/{id}`
- `DELETE /statuses/{id}`
- `POST /statuses/{id}/reorder`

### Custom fields

- `GET /custom-fields/personal`
- `GET /projects/{id}/custom-fields`
- `GET /custom-fields/{id}`
- `POST /custom-fields`
- `PUT /custom-fields/{id}`
- `DELETE /custom-fields/{id}`
- `POST /custom-fields/{id}/options`
- `DELETE /custom-fields/options/{optionId}`
- `POST /custom-fields/{id}/reorder`
- `POST /custom-fields/personal/reorder`

### Task list columns

- `GET /task-list-columns`
- `GET /personal/task-list-columns`
- `GET /projects/{id}/task-list-columns`
- `PUT /task-list-columns`
- `PUT /personal/task-list-columns`
- `PUT /projects/{id}/task-list-columns`
- `POST /task-list-columns/reset`
- `POST /personal/task-list-columns/reset`
- `POST /projects/{id}/task-list-columns/reset`

### Templates

- `GET /templates`
- `GET /templates/{id}`
- `POST /templates`
- `PUT /templates/{id}`
- `DELETE /templates/{id}`
- `POST /templates/{id}/members`
- `POST /templates/{id}/members/by-email`
- `PUT /templates/{id}/members/{email}`
- `DELETE /templates/{id}/members/{email}`

### User and org integration

- `GET /users/search`
- `GET /users/{id}/photo`
- `POST /users/{id}/photo/sync`
- `GET /vision/hierarchy`
- `GET /settings`
- `PUT /settings`

## Current Automated Coverage

### Client E2E

- `client/e2e/task-tracker/my-tasks.spec.ts`
  - create
  - edit
  - complete/uncomplete
  - filter
  - hide completed
- `client/e2e/task-tracker/project-workflow.spec.ts`
  - project task create
  - edit
  - board move/status change
  - deep-link close fallback
- `client/e2e/task-tracker/essential-settings.spec.ts`
  - personal settings
  - project settings
  - hide sub-tasks on board
- `client/e2e/task-tracker/create-project.spec.ts`
  - blank project creation

### Client unit/spec coverage

- Routes, layout, index, my-team, and project view specs exist.
- Component specs exist for board, task card, task list, task form, sidebar, tag picker/item, project form, template/editor-related components, and several task-form subcomponents.
- Service specs exist for task, project, comment, user search, vision, store, and other client support services.

### Server tests

- `server/UnifiedPlatform.Test/WebApi/Modules/TaskTracker/Services/TaskServiceMyTeamTests.cs`
  - My Team hierarchy behavior
  - team member resolution
  - parent/sub-task completion guard
  - indirect report handling
  - parent task inclusion for team scope

## Coverage Gaps And Planned Owners

| Gap | Planned owner | Test type | Notes |
| --- | --- | --- | --- |
| Task detail comments and history flows | Client worker | Playwright E2E | Add deterministic mocked coverage for add/edit/delete and history visibility |
| Template editor full surface | Client worker | Playwright E2E | Cover template details, members, columns, custom fields, and delete/apply paths |
| Project member management | Client worker | Playwright E2E | Add/update/remove members and validate resulting UI state |
| Project custom fields and statuses | Client worker | Playwright E2E | Cover create/update/reorder and selectable options |
| Personal task settings and columns | Client worker | Playwright E2E | Expand beyond hide-sub-tasks to column configuration and personal status/custom-field surfaces |
| Task sub-task rules | Server worker | MSTest | Cover nested sub-task prohibition, personal-task restrictions, and completion guards |
| Assignee inheritance and override rules | Server worker | MSTest | Verify project-level settings and task update behavior |
| Delete/reorder/history side effects | Server worker | MSTest | Verify audit and state transitions stay consistent |
| Permission boundaries by role | Server worker | MSTest | Verify admin vs user behavior on project/template/member changes |
| Live sync/reconnect behavior | Client worker | Playwright E2E | Keep as a later-stage suite if mock coverage is insufficient |

## Working Rules For Future Tests

- Prefer mocked Playwright fixtures for breadth and determinism.
- Use server tests for business rules, permission checks, and history/state transitions.
- Add a feature to this README before declaring it covered.
- If a feature cannot be automated yet, record the gap here with a test owner and test type.
