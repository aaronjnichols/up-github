# Feature Specification: Project Templates

## Overview

The goal is to allow users to create "Project Templates" from existing projects. A template captures project-level customizations and a set of predefined tasks. When a new project is created from a template, it should automatically include these customizations and tasks.

## Objectives

1.  **Capture Template**: Save a snapshot of a project (Name, Description, Custom Fields, Tags, Column Configs).
2.  **Template Tasks**: Define tasks that always get created for projects using this template.
3.  **Apply Template**: Create a new project seeded with the template's data.

---

## Technical Specifications

### 1. Backend Changes (C# / Entity Framework)

#### Database Tables

We need two new tables in the `TaskTracker` schema. Create a new SQL migration or add to `UnifiedPlatform.Data/Tables/TaskTracker`:

**`TaskTrackerProjectTemplates`**

- `Id` (INT, PK)
- `Name` (NVARCHAR(255))
- `Description` (NVARCHAR(MAX), NULL)
- `CustomFieldDefinitionsJson` (NVARCHAR(MAX), NULL) - Store as JSON for simplicity in the template.
- `TagsJson` (NVARCHAR(MAX), NULL) - Store as JSON.
- `ColumnConfigJson` (NVARCHAR(MAX), NULL) - Store as JSON.
- `CreatedBy` (NVARCHAR(255))
- `CreatedUtc` (BIGINT)
- `ModifiedBy` (NVARCHAR(255))
- `ModifiedUtc` (BIGINT)
- `IsDeleted` (BIT)

**`TaskTrackerProjectTemplateTasks`**

- `Id` (INT, PK)
- `TemplateId` (INT, FK -> TaskTrackerProjectTemplates)
- `Title` (NVARCHAR(255))
- `Description` (NVARCHAR(MAX), NULL)
- `Priority` (NVARCHAR(50))
- `Status` (NVARCHAR(50))
- `RelativeDueDateDays` (INT, NULL) - Number of days from project creation.
- `CreatedBy` (NVARCHAR(255))
- `CreatedUtc` (BIGINT)
- `ModifiedBy` (NVARCHAR(255))
- `ModifiedUtc` (BIGINT)
- `IsDeleted` (BIT)

#### Models

Add corresponding models in `UnifiedPlatform.Models/TaskTracker`:

- `TaskTrackerProjectTemplate.cs`
- `TaskTrackerProjectTemplateTask.cs`

**Note**: Ensure these models inherit from `IModel`. Create corresponding partial classes in `UnifiedPlatform.Models/Partials/TaskTracker` to implement the interface, following the pattern of existing models.

#### Service Layer

Create `ProjectTemplateService.cs` in `UnifiedPlatform.WebApi/Modules/TaskTracker/Services`:

**Methods to Implement:**

1.  `CreateTemplateFromProjectAsync(int projectId, string templateName)`
    - Fetch the project, its `TaskTrackerCustomFieldDefinitions`, `TaskTrackerTags`, and `TaskTrackerProjectTaskListColumnConfigs`.
    - Fetch all tasks currently in the project.
    - Serialize the customizations into JSON.
    - Save to `TaskTrackerProjectTemplates`.
    - Map project tasks to `TaskTrackerProjectTemplateTasks` (copy Title, Description, etc.).
2.  `GetTemplatesAsync()`: List available templates.
3.  `CreateProjectFromTemplateAsync(int templateId, string newProjectName)`
    - Instantiate `ProjectService.CreateProjectAsync`.
    - Deserialize JSON from the template and recreate `TaskTrackerCustomFieldDefinitions`, `TaskTrackerTags`, and `TaskTrackerProjectTaskListColumnConfigs` for the new project.
    - Create the initial set of tasks based on `TaskTrackerProjectTemplateTasks`.

---

### 2. Frontend Changes (Angular / Signals)

#### Store Integration

Update `TaskTrackerStore` in `client/src/app/modules/taskTracker/services/store.ts`:

- Add `templates = signal<ProjectTemplate[]>([])`.
- Add `loadTemplates()` and `applyTemplate(templateId, projectName)`.

#### UI Components

1.  **"Save as Template" Action**: Add a button in the Project Settings or Project Header.
2.  **"Create from Template" Modal**: Update the existing "Create Project" flow to allow choosing a template.
3.  **Template List**: A new view or section in settings to manage (delete) existing templates.

---

## Step-by-Step Implementation Guide for Junior Developer

### Step 1: Backend Models & Data

1.  Create the SQL files for the new tables in `server/UnifiedPlatform.Data/Tables/TaskTracker`.
2.  Update `UnifiedPlatformDataContext.cs` to include the new `DbSet`s.
3.  Run the scaffold tool or manually create the C# models in `UnifiedPlatform.Models/TaskTracker`.

### Step 2: Implementation Logic

1.  Create `IProjectTemplateService` and `ProjectTemplateService`.
2.  Implement the JSON serialization logic. Use `System.Text.Json`.
3.  **Crucial**: When creating a project from a template, ensure that IDs for Tags and Custom Fields are mapped correctly to the new tasks. The new tasks must point to the _newly created_ tag IDs, not the template ones.

### Step 3: API Controller

1.  Create `ProjectTemplatesController.cs`.
2.  Expose endpoints for `GET /`, `POST /from-project`, and `POST /apply`.

### Step 4: Frontend Service & Store

1.  Create `template-service.ts` mimicking `project-service.ts`.
2.  Define the `ProjectTemplate` interface in `viewmodels/task.ts`.
3.  Wire up the `TaskTrackerStore` to handle the state.

### Step 5: UI Implementation

1.  Add a "Template" tab or section to the "Create Project" modal.
2.  Implement the "Save as Template" dialog.

---

## Success Criteria

- [ ] User can create a template from an existing project.
- [ ] Creating a project from a template results in a new project with all custom fields, tags, and predefined tasks present.
- [ ] Changing the original project does NOT change the template.
- [ ] Deleting the template does NOT affect projects created from it.
