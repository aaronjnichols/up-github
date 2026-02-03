# My Team Feature - Implementation Plan

## Overview

Add a "My Team" feature to the TaskTracker module that displays tasks assigned to the current user and all employees under them in the organizational hierarchy. The employee hierarchy functionality will be implemented as a **reusable common service** so it can be leveraged by other modules in the future.

## Data Source Recommendation

> [!IMPORTANT]
> **Recommendation: Use the BI Database's `GetEmployeeHierarchy` SQL function**

### Why BI/Vision over Entra?

| Factor               | BI Database (Recommended)                        | Entra (Microsoft Graph)                              |
| -------------------- | ------------------------------------------------ | ---------------------------------------------------- |
| **Hierarchy Data**   | ✅ Already has `GetEmployeeHierarchy` function   | ❌ Requires `manager` property + recursive API calls |
| **Existing Pattern** | ✅ PTO module uses this successfully             | ⚠️ GraphService only gets group memberships          |
| **Performance**      | ✅ Single SQL call for full hierarchy            | ❌ Multiple Graph API calls (N+1 problem)            |
| **Data Freshness**   | ✅ Synced from Vision ERP (authoritative source) | ⚠️ May be out of sync with actual org structure      |
| **Rate Limits**      | ✅ No limits                                     | ❌ Graph API has throttling limits                   |

The PTO module's [EmployeesService.GetEmployeesUnderSupervisorAsync](file:///c:/Users/amay/Code/Atwell.UnifiedPlatform/server/UnifiedPlatform.WebApi/Modules/PTO/Services/EmployeesService.cs#L78-L111) already demonstrates this pattern using the `[dbo].[GetEmployeeHierarchy]` SQL function.

---

## Proposed Changes

### Common Services Layer (Reusable)

Create a new shared **EmployeeHierarchyService** in the Common project so any module can retrieve team hierarchies.

#### [NEW] [IEmployeeHierarchyService.cs](file:///c:/Users/amay/Code/Atwell.UnifiedPlatform/server/UnifiedPlatform.Common/Services/IEmployeeHierarchyService.cs)

New interface defining:

- `GetTeamMemberIdsAsync(string employeeNumber)` - Returns all employee numbers under a supervisor
- `GetDirectReportIdsAsync(string employeeNumber)` - Returns only direct reports
- `GetEmployeeNumberByEntraIdAsync(int entraUserId)` - Maps EntraUser to Vision employee number

#### [NEW] [EmployeeHierarchyService.cs](file:///c:/Users/amay/Code/Atwell.UnifiedPlatform/server/UnifiedPlatform.Common/Services/EmployeeHierarchyService.cs)

Implementation using the BI database's `GetEmployeeHierarchy` function:

- Connect to BI database via `IConfigurationService.BIConnectionString`
- Use a view or table to map EntraUser emails to Vision employee numbers
- Cache results for performance (15-minute cache similar to GraphService)

---

### TaskTracker Backend

#### [MODIFY] [TaskService.cs](file:///c:/Users/amay/Code/Atwell.UnifiedPlatform/server/UnifiedPlatform.WebApi/Modules/TaskTracker/Services/TaskService.cs)

Add new method:

```csharp
Task<IEnumerable<TaskViewModel>> GetTeamTasksAsync()
```

This method will:

1. Get current user's employee number via `IEmployeeHierarchyService`
2. Get all team member employee numbers from hierarchy
3. Map those to EntraUser IDs
4. Query tasks where any assignee is in the team

#### [MODIFY] [ITaskService.cs](file:///c:/Users/amay/Code/Atwell.UnifiedPlatform/server/UnifiedPlatform.WebApi/Modules/TaskTracker/Services/ITaskService.cs)

Add interface method for `GetTeamTasksAsync()`

#### [MODIFY] [TaskEndpoints.cs](file:///c:/Users/amay/Code/Atwell.UnifiedPlatform/server/UnifiedPlatform.WebApi/Modules/TaskTracker/Endpoints/TaskEndpoints.cs)

Add new endpoint:

```
GET /task-tracker/tasks/team
```

---

### TaskTracker Frontend

#### [MODIFY] [store.ts](file:///c:/Users/amay/Code/Atwell.UnifiedPlatform/client/src/app/modules/taskTracker/services/store.ts)

Add:

- `teamTasks` signal to store team tasks
- `teamTasksCount` computed signal
- `loadTeamTasks()` method to fetch from new API endpoint
- `loadingTeamTasks` signal for loading state

#### [MODIFY] [task-tracker-api-client.ts](file:///c:/Users/amay/Code/Atwell.UnifiedPlatform/client/src/app/modules/taskTracker/services/task-tracker-api-client.ts)

Add method to call the new `/task-tracker/tasks/team` endpoint

#### [MODIFY] [sidebar.ts](file:///c:/Users/amay/Code/Atwell.UnifiedPlatform/client/src/app/modules/taskTracker/components/sidebar/sidebar.ts)

Add "My Team" button between "My Tasks" and "Templates" with:

- `people` icon
- Count badge showing `teamTasksCount()`
- Navigation to `/task-tracker/team`

#### [NEW] [team-tasks.ts](file:///c:/Users/amay/Code/Atwell.UnifiedPlatform/client/src/app/modules/taskTracker/views/team-tasks/team-tasks.ts)

New view component to display team tasks, following the same pattern as the existing task list views.

#### [MODIFY] [task-tracker.routes.ts](file:///c:/Users/amay/Code/Atwell.UnifiedPlatform/client/src/app/modules/taskTracker/task-tracker.routes.ts)

Add route:

```typescript
{ path: 'team', component: TeamTasksComponent }
```

---

## Architecture Diagram

```mermaid
flowchart TB
    subgraph Frontend
        A[Sidebar - My Team Button] --> B[TeamTasksView]
        B --> C[TaskTrackerStore]
        C --> D[TaskTrackerApiClient]
    end

    subgraph Backend
        D --> E[TaskEndpoints]
        E --> F[TaskService.GetTeamTasksAsync]
        F --> G[IEmployeeHierarchyService]
    end

    subgraph Data
        G --> H[(BI Database)]
        H --> I[GetEmployeeHierarchy Function]
        F --> J[(UnifiedPlatform DB)]
    end
```

---

## Implementation Order

1. **Phase 1**: Create `IEmployeeHierarchyService` in Common (reusable)
2. **Phase 2**: Implement `EmployeeHierarchyService` with BI database integration
3. **Phase 3**: Add `GetTeamTasksAsync` to TaskService and expose via endpoint
4. **Phase 4**: Update frontend store with team tasks state
5. **Phase 5**: Add "My Team" sidebar button and team view component
6. **Phase 6**: Add unit tests

---

## User Review Required

> [!WARNING]
> **Questions requiring your input:**

1. **Employee number mapping**: How are EntraUser records currently linked to Vision employee numbers?
   - Is there an `EmployeeNumber` column on `EntraUser`?
   - Or do we need to match by email to `PTOEmployees.Email`?

2. **Permissions**: Should all users see "My Team", or only those who have direct reports?

3. **Task visibility**: Should the team view show:
   - All tasks assigned to team members?
   - Only incomplete tasks?
   - Tasks from all projects or only projects the current user is a member of?

---

## Verification Plan

### Automated Tests

#### Backend Unit Tests

```bash
cd server
dotnet test --filter "FullyQualifiedName~EmployeeHierarchyService"
```

New tests will verify:

- `GetTeamMemberIdsAsync` returns correct hierarchy
- `GetTeamTasksAsync` filters tasks correctly
- Empty hierarchy returns only user's own tasks

#### Frontend Unit Tests

```bash
cd client
npm run test -- --include="**/team-tasks.spec.ts" --watch=false
```

New tests will verify:

- Store correctly loads and caches team tasks
- Sidebar shows correct count badge
- Navigation to team view works

### Manual Verification

1. **Login as a user with direct reports**
2. **Verify sidebar** shows "My Team" button under "My Tasks"
3. **Click "My Team"** - should navigate to `/task-tracker/team`
4. **Verify task list** shows tasks from team members
5. **Test with user who has no reports** - should show only their own tasks or empty state
