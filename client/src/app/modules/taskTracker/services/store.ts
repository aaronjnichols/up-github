import {
  DestroyRef,
  Injectable,
  Injector,
  computed,
  inject,
  runInInjectionContext,
  signal,
} from '@angular/core';
import { ToastService } from 'app/components/toast/toast.service';
import { ApplicationInsightsService } from 'app/services/application-insights/application-insights-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { catchError, finalize, map, of, retry, switchMap, tap, throwError } from 'rxjs';
import {
  BoardCardConfig,
  BoardCardField,
  DEFAULT_BOARD_CARD_FIELDS,
} from '../viewmodels/board-config';
import {
  CreateCustomFieldRequest,
  CustomFieldDefinition,
  UpdateCustomFieldRequest,
} from '../viewmodels/custom-field';
import {
  HierarchyResponse,
  Project,
  ProjectNotificationSettings,
  ProjectTemplate,
  StatusDefinition,
  SubTaskSummary,
  Tag,
  Task,
  TeamMember,
  TeamTask,
  UserSettings,
} from '../viewmodels/task';
import { TaskListColumnViewModel, TeamTasksWithMetadata } from '../viewmodels/task-list-column';
import { CustomFieldService } from './custom-field-service';
import { ProjectNotificationSettingsService } from './project-notification-settings-service';
import { ProjectService } from './project-service';
import { StatusService } from './status-service';
import { TagService } from './tag-service';
import { TaskListColumnService } from './task-list-column.service';
import { TaskService } from './task-service';
import { DataEventCallbacks, TaskTrackerSignalRService } from './task-tracker-signalr.service';
import { TemplateService } from './template-service';
import { UserSettingsService } from './user-settings-service';
import { VisionService } from './vision-service';

type TaskSyncMessage =
  | { sourceId: string; action: 'task-upsert'; task: Task }
  | { sourceId: string; action: 'task-delete'; taskId: number };

@Injectable({ providedIn: 'root' })
export class TaskTrackerStore {
  private readonly applicationInsightsService = inject(ApplicationInsightsService);
  private readonly taskService = inject(TaskService);
  private readonly projectService = inject(ProjectService);
  private readonly projectNotificationSettingsService = inject(ProjectNotificationSettingsService);
  private readonly tagService = inject(TagService);
  private readonly customFieldService = inject(CustomFieldService);
  private readonly statusService = inject(StatusService);
  private readonly taskListColumnService = inject(TaskListColumnService);
  private readonly userSettingsService = inject(UserSettingsService);
  private readonly templateService = inject(TemplateService);
  private readonly signalRService = inject(TaskTrackerSignalRService);
  private readonly telemetryContextService = inject(TelemetryContextService);
  private readonly visionService = inject(VisionService);
  private readonly toastService = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly injector = inject(Injector);
  private readonly syncSourceId = `${Date.now()}-${Math.random().toString(36).slice(2)}`;
  private readonly syncChannel =
    typeof BroadcastChannel === 'undefined' ? null : new BroadcastChannel('task-tracker-task-sync');
  private readonly loadingProjectColumns = new Set<number>();
  private readonly loadingProjectCustomFields = new Set<number>();
  private readonly loadingProjectNotificationSettings = new Set<number>();
  private readonly loadingProjectStatuses = new Set<number>();
  private loadingPersonalColumns = false;
  private loadingPersonalCustomFields = false;
  private hasLoadedPersonalCustomFields = false;
  private loadingPersonalStatuses = false;
  private loadingTeamColumns = false;
  private loadingUserSettings = false;
  private hasLoadedUserSettings = false;

  private readonly defaultColumns: TaskListColumnViewModel[] = [
    {
      columnKey: 'system:Id',
      label: 'ID',
      columnType: 'System',
      isVisible: false,
      sortOrder: 0,
    },
    {
      columnKey: 'system:Title',
      label: 'Title',
      columnType: 'System',
      isVisible: true,
      sortOrder: 1,
    },
    {
      columnKey: 'system:Project',
      label: 'Project',
      columnType: 'System',
      isVisible: true,
      sortOrder: 2,
    },
    {
      columnKey: 'system:Status',
      label: 'Status',
      columnType: 'System',
      isVisible: true,
      sortOrder: 3,
    },
    {
      columnKey: 'system:Priority',
      label: 'Priority',
      columnType: 'System',
      isVisible: true,
      sortOrder: 4,
    },
    {
      columnKey: 'system:AssignedTo',
      label: 'Assigned To',
      columnType: 'System',
      isVisible: true,
      sortOrder: 5,
    },
    {
      columnKey: 'system:DueDate',
      label: 'Due Date',
      columnType: 'System',
      isVisible: true,
      sortOrder: 6,
    },
    {
      columnKey: 'system:Description',
      label: 'Description',
      columnType: 'System',
      isVisible: false,
      sortOrder: 7,
    },
    {
      columnKey: 'system:CreatedBy',
      label: 'Created By',
      columnType: 'System',
      isVisible: false,
      sortOrder: 8,
    },
    {
      columnKey: 'system:CreatedUtc',
      label: 'Created',
      columnType: 'System',
      isVisible: false,
      sortOrder: 9,
    },
    {
      columnKey: 'system:QuickComplete',
      label: 'Quick Complete',
      columnType: 'System',
      isVisible: true,
      sortOrder: 10,
    },
  ];

  readonly tasks = signal<Task[]>([]);
  readonly myTasks = signal<Task[]>([]);
  readonly teamTasks = signal<TeamTask[]>([]);
  readonly teamMembers = signal<TeamMember[]>([]);
  readonly projects = signal<Project[]>([]);
  readonly activeProjects = computed(() =>
    this.projects().filter((project) => !project.isArchived),
  );
  readonly archivedProjects = computed(() =>
    this.projects().filter((project) => project.isArchived),
  );
  readonly templates = signal<ProjectTemplate[]>([]);
  readonly myTags = signal<Tag[]>([]);
  readonly projectCustomFields = signal<Map<number, CustomFieldDefinition[]>>(new Map());
  readonly projectColumns = signal<Map<number, TaskListColumnViewModel[]>>(new Map());
  readonly boardCardConfig = signal<Map<number | null, BoardCardConfig>>(new Map());
  readonly projectNotificationSettings = signal<Map<number, ProjectNotificationSettings>>(
    new Map(),
  );
  readonly personalCustomFields = signal<CustomFieldDefinition[]>([]);
  readonly personalColumns = signal<TaskListColumnViewModel[]>([]);
  readonly teamColumns = signal<TaskListColumnViewModel[]>([]);
  readonly projectStatuses = signal<Map<number, StatusDefinition[]>>(new Map());
  readonly personalStatuses = signal<StatusDefinition[]>([]);
  readonly loadingTasks = signal(false);
  readonly loadingProjects = signal(false);
  readonly loadingTemplates = signal(false);
  readonly projectSidebarCollapsed = signal(false);
  readonly selectedProjectId = signal<number | null>(null);
  readonly taskViewContext = signal<'myTasks' | 'myTeam' | 'project'>('myTasks');
  readonly hideCompleted = signal(true);
  readonly taskFilter = signal('');
  readonly myTeamHideCompleted = signal(true);
  readonly myTeamTaskFilter = signal('');
  readonly myTeamSelectedAssigneeEmails = signal<Set<string>>(new Set());
  readonly hierarchy = signal<HierarchyResponse>([]);
  readonly hierarchyLoaded = signal(false);
  readonly hierarchyLoadFailed = signal(false);
  readonly myTeamBadgeLoaded = signal(false);
  readonly userSettings = signal<UserSettings>({
    subTasksEnabled: false,
    hideSubTasksInBoard: false,
  });

  readonly currentStatuses = computed(() => {
    const projectId = this.selectedProjectId();
    let statuses: StatusDefinition[];

    if (projectId) {
      statuses = [...(this.projectStatuses().get(projectId) ?? [])];
    } else {
      statuses = [...this.personalStatuses()];
    }

    // Sort by sortOrder first
    statuses.sort((a, b) => a.sortOrder - b.sortOrder);

    // Keep "Completed" at the end
    const completedIndex = statuses.findIndex((s) => s.name === 'Completed');
    if (completedIndex !== -1 && completedIndex !== statuses.length - 1) {
      const [completed] = statuses.splice(completedIndex, 1);
      statuses.push(completed);
    }

    return statuses;
  });

  readonly subTasksEnabledForContext = computed(() => {
    const ctx = this.taskViewContext();
    if (ctx === 'project') {
      const project = this.projects().find((p) => p.id === this.selectedProjectId());
      return project?.subTasksEnabled ?? false;
    }
    return this.userSettings().subTasksEnabled;
  });

  readonly incompleteTasks = computed(() => this.tasks().filter((t) => t.status !== 'Completed'));
  readonly completedTasks = computed(() => this.tasks().filter((t) => t.status === 'Completed'));
  readonly myTasksCount = computed(
    () => this.myTasks().filter((t) => t.status !== 'Completed').length,
  );
  readonly myTeamTasksCount = computed(
    () => this.teamTasks().filter((t) => t.status !== 'Completed').length,
  );
  readonly hasTeamMembers = computed(() => this.hierarchy().length > 1);

  readonly selectedProject = computed(
    () => this.projects().find((p) => p.id === this.selectedProjectId()) || null,
  );

  readonly visibleColumns = computed(() => {
    const context = this.taskViewContext();
    const projectId = this.selectedProjectId();
    let columns = this.defaultColumns;

    if (context === 'project' && projectId) {
      columns = this.projectColumns().get(projectId) ?? this.defaultColumns;
    } else if (context === 'myTeam') {
      columns = this.teamColumns().length > 0 ? this.teamColumns() : this.defaultColumns;
    } else {
      columns = this.personalColumns().length > 0 ? this.personalColumns() : this.defaultColumns;
    }

    return [...columns]
      .filter((c) => {
        let isVisible = c.isVisible;

        // Force Project column to be visible on the "My Tasks" (Personal) view
        if (context !== 'project' && c.columnKey === 'system:Project') {
          isVisible = true;
        }

        if (!isVisible) return false;

        // Hide Project column when viewing a specific project, as it's redundant
        if (context === 'project' && c.columnKey === 'system:Project') return false;

        return true;
      })
      .sort((a, b) => a.sortOrder - b.sortOrder);
  });

  readonly personalBoardCardFields = computed(() => {
    const config = this.boardCardConfig().get(null);
    return config?.visibleFields ?? DEFAULT_BOARD_CARD_FIELDS;
  });

  constructor() {
    this.syncChannel?.addEventListener('message', this.handleTaskSyncMessage);
    this.destroyRef.onDestroy(() => {
      this.syncChannel?.removeEventListener('message', this.handleTaskSyncMessage);
      this.syncChannel?.close();
    });
  }

  loadMyTasks() {
    this.telemetryContextService.setOperationContext(
      'TaskTracker.Tasks.LoadMyTasks',
      'task-tracker',
    );
    this.telemetryContextService.recordAction('submit', 'Loaded My Tasks');
    this.loadingTasks.set(true);
    this.loadUserSettings();
    this.taskService
      .getMyTasks()
      .pipe(finalize(() => this.loadingTasks.set(false)))
      .subscribe((tasks) => {
        this.myTasks.set(tasks);
        if (this.taskViewContext() === 'myTasks') {
          this.tasks.set(tasks);
        }
      });
  }

  loadUserSettings(force = false) {
    if (!force && this.hasLoadedUserSettings) {
      return;
    }
    if (this.loadingUserSettings) {
      return;
    }
    this.loadingUserSettings = true;
    this.userSettingsService
      .getSettings()
      .pipe(
        finalize(() => {
          this.loadingUserSettings = false;
        }),
      )
      .subscribe((settings) => {
        this.userSettings.set(settings);
        this.hasLoadedUserSettings = true;
      });
  }

  updateUserSettings(patch: Partial<UserSettings>) {
    const next = { ...this.userSettings(), ...patch };
    this.userSettings.set(next);
    return this.userSettingsService.updateSettings(next).pipe(
      tap(() => {
        this.toastService.success('Settings', 'Preferences updated successfully.');
      }),
    );
  }

  updateProjectSubTasksEnabled(projectId: number, enabled: boolean) {
    return this.projectService
      .updateProject(
        projectId,
        this.buildProjectUpdatePayload(projectId, { subTasksEnabled: enabled }),
      )
      .pipe(
        tap(() => {
          this.projects.update((projects) =>
            projects.map((p) => (p.id === projectId ? { ...p, subTasksEnabled: enabled } : p)),
          );
          this.toastService.success('Project Settings', 'Sub-tasks visibility updated.');
        }),
      );
  }

  loadMyTeamTasks() {
    this.telemetryContextService.setOperationContext(
      'TaskTracker.Tasks.LoadMyTeam',
      'task-tracker',
    );
    this.telemetryContextService.recordAction('submit', 'Loaded My Team Tasks');
    this.loadingTasks.set(true);
    this.taskService
      .getMyTeamTasks()
      .pipe(finalize(() => this.loadingTasks.set(false)))
      .subscribe({
        next: (response) => {
          this.setMyTeamTaskPayload(response);
        },
        error: () => {
          this.toastService.error('My Team', 'Failed to load team tasks.');
        },
      });
  }

  loadHierarchy() {
    this.telemetryContextService.setOperationContext('TaskTracker.Hierarchy.Load', 'task-tracker');
    this.telemetryContextService.recordAction('submit', 'Loaded Team Hierarchy');
    const startedAt = performance.now();
    let retryCount = 0;

    this.visionService
      .getHierarchy()
      .pipe(
        retry({
          count: 2,
          delay: (_error, currentRetryCount) => {
            retryCount = currentRetryCount;
            return of(0);
          },
        }),
        tap(() => {
          this.applicationInsightsService.trackOperationResult({
            durationMs: Math.round(performance.now() - startedAt),
            feature: 'task-tracker',
            operationName: 'TaskTracker.Hierarchy.Load',
            retryCount,
            success: true,
          });
        }),
        catchError((error: unknown) => {
          this.applicationInsightsService.trackOperationResult({
            durationMs: Math.round(performance.now() - startedAt),
            errorCode: extractTaskTrackerErrorCode(error),
            feature: 'task-tracker',
            operationName: 'TaskTracker.Hierarchy.Load',
            retryCount,
            success: false,
          });
          this.hierarchy.set([]);
          this.teamMembers.set([]);
          this.hierarchyLoadFailed.set(true);
          this.hierarchyLoaded.set(true);
          this.toastService.warning('My Team', 'Unable to load team hierarchy.');
          return of<HierarchyResponse | null>(null);
        }),
      )
      .subscribe({
        next: (hierarchy) => {
          if (!hierarchy) {
            return;
          }
          this.hierarchy.set(hierarchy);
          this.hierarchyLoadFailed.set(false);
          this.hierarchyLoaded.set(true);
        },
      });
  }

  toggleMyTeamAssigneeFilter(email: string) {
    this.myTeamSelectedAssigneeEmails.update((set) => {
      const next = new Set(set);
      if (next.has(email)) {
        next.delete(email);
      } else {
        next.add(email);
      }
      return next;
    });
  }

  clearMyTeamAssigneeFilter() {
    this.myTeamSelectedAssigneeEmails.set(new Set());
  }

  private setMyTeamTaskPayload(response: TeamTasksWithMetadata) {
    const tasks = response.tasks.map((task) => ({
      ...task,
      customFieldValues: task.customFieldValues ?? [],
    }));
    this.teamTasks.set(tasks);
    this.teamMembers.set(response.teamMembers);
    this.myTeamBadgeLoaded.set(true);

    if (this.teamColumns().length === 0) {
      const normalizedColumns = this.normalizeColumns(response.visibleColumns).map(
        (column, index) => ({
          ...column,
          isVisible: true,
          sortOrder: index,
        }),
      );
      this.teamColumns.set(normalizedColumns);
    }

    if (this.taskViewContext() === 'myTeam') {
      this.tasks.set(tasks);
    }

    // Load statuses for all projects in the payload
    const projectIds = new Set(tasks.map((t) => t.projectId).filter((id): id is number => !!id));
    for (const projectId of projectIds) {
      if (!this.projectStatuses().has(projectId)) {
        this.loadProjectStatuses(projectId);
      }
    }
  }

  loadMyProjects(force = false) {
    if (!force && this.projects().length > 0) return;

    this.telemetryContextService.setOperationContext(
      'TaskTracker.Project.LoadMyProjects',
      'task-tracker',
    );
    this.telemetryContextService.recordAction('submit', 'Loaded My Projects');
    this.loadingProjects.set(true);
    this.projectService
      .getMyProjects()
      .pipe(finalize(() => this.loadingProjects.set(false)))
      .subscribe((projects) => {
        this.projects.set(projects);
      });
  }

  reorderProjects(projectIds: number[]) {
    this.telemetryContextService.setOperationContext(
      'TaskTracker.Project.SaveOrder',
      'task-tracker',
    );
    this.telemetryContextService.recordAction('save', 'Saved Project Order');
    const previousProjects = this.projects();
    const reordered = projectIds
      .map((id) => previousProjects.find((p) => p.id === id))
      .filter((p): p is Project => !!p);

    const remaining = previousProjects.filter((p) => !projectIds.includes(p.id));
    this.projects.set([...reordered, ...remaining]);

    return this.projectService.reorderProjects(projectIds).pipe(
      catchError(() => {
        this.projects.set(previousProjects);
        this.toastService.error('Projects', 'Failed to save project order.');
        return of(void 0);
      }),
    );
  }

  loadProject(id: number) {
    this.telemetryContextService.setOperationContext('TaskTracker.Project.Load', 'task-tracker');
    this.telemetryContextService.recordAction('submit', 'Loaded Project');
    this.projectService.getProject(id).subscribe((updatedProject) => {
      this.upsertLocalProject(updatedProject);
    });
  }

  loadProjectNotificationSettings(projectId: number, force = false) {
    if (!force && this.projectNotificationSettings().has(projectId)) {
      return;
    }
    if (this.loadingProjectNotificationSettings.has(projectId)) {
      return;
    }
    this.loadingProjectNotificationSettings.add(projectId);
    this.projectNotificationSettingsService
      .getSettings(projectId)
      .pipe(
        finalize(() => {
          this.loadingProjectNotificationSettings.delete(projectId);
        }),
      )
      .subscribe((settings) => {
        this.projectNotificationSettings.update((map) => {
          const next = new Map(map);
          next.set(projectId, settings);
          return next;
        });
      });
  }

  loadProjectTasks(projectId: number) {
    this.telemetryContextService.setOperationContext('TaskTracker.Project.Load', 'task-tracker');
    this.telemetryContextService.recordAction('submit', 'Loaded Project Tasks');
    this.loadingTasks.set(true);
    this.projectService
      .getProjectTasks(projectId)
      .pipe(finalize(() => this.loadingTasks.set(false)))
      .subscribe((response) => {
        const tasks = response.tasks.map((task) => ({
          ...task,
          customFieldValues: task.customFieldValues ?? [],
        }));
        this.tasks.set(tasks);
      });
  }

  createTask(task: Partial<Task>) {
    this.telemetryContextService.setOperationContext('TaskTracker.Task.Save', 'task-tracker');
    this.telemetryContextService.recordAction('save', 'Created Task');
    return this.taskService.createTask(task).pipe(
      tap((newTask) => {
        const selectedId = this.selectedProjectId();
        const isInTasks =
          (!selectedId || selectedId === newTask.projectId) &&
          this.tasks().some((t) => t.id === newTask.id);
        const isInMyTasks = this.myTasks().some((t) => t.id === newTask.id);
        const locallyExists = isInTasks || isInMyTasks;

        this.addLocalTask(newTask);
        this.publishTaskUpsert(newTask);

        if (newTask.projectId && !locallyExists) {
          this.updateProjectCount(
            newTask.projectId,
            newTask.status === 'Completed' ? 0 : 1,
            newTask.status === 'Completed' ? 1 : 0,
          );
        }
      }),
    );
  }

  updateTask(id: number, task: Partial<Task>) {
    this.telemetryContextService.setOperationContext('TaskTracker.Task.Save', 'task-tracker');
    this.telemetryContextService.recordAction('save', 'Updated Task');
    const oldTask =
      this.tasks().find((t) => t.id === id) || this.myTasks().find((t) => t.id === id);

    if (oldTask) {
      this.updateLocalTask({ ...oldTask, ...task });
    }

    const mergedTask = oldTask ? { ...oldTask, ...task } : task;

    return this.taskService.updateTask(id, mergedTask).pipe(
      map((updatedTask) => this.resolveUpdatedTask(oldTask, task, updatedTask)),
      tap((resolvedTask) => {
        this.updateLocalTask(resolvedTask);
        this.publishTaskUpsert(resolvedTask);

        if (oldTask && oldTask.projectId !== resolvedTask.projectId) {
          if (oldTask.projectId) {
            this.updateProjectCount(oldTask.projectId, -1, oldTask.status === 'Completed' ? -1 : 0);
          }
          if (resolvedTask.projectId) {
            this.updateProjectCount(
              resolvedTask.projectId,
              1,
              resolvedTask.status === 'Completed' ? 1 : 0,
            );
          }
        } else if (resolvedTask.projectId && oldTask && oldTask.status !== resolvedTask.status) {
          const completedDelta = resolvedTask.status === 'Completed' ? 1 : -1;
          this.updateProjectCount(resolvedTask.projectId, -completedDelta, completedDelta);
        }
      }),
      catchError((error) => {
        if (oldTask) {
          this.updateLocalTask(oldTask);
        }
        return throwError(() => error);
      }),
    );
  }

  patchLocalTask(id: number, task: Partial<Task>) {
    const oldTask =
      this.tasks().find((t) => t.id === id) || this.myTasks().find((t) => t.id === id);
    if (!oldTask) {
      return;
    }

    const updatedTask = { ...oldTask, ...task };
    this.applySyncedTask(updatedTask);
    this.publishTaskUpsert(updatedTask);
  }

  private resolveUpdatedTask(
    oldTask: Task | undefined,
    taskPatch: Partial<Task>,
    serverTask: Task,
  ) {
    if (!oldTask) {
      return serverTask;
    }

    const patchedTaskValues = Object.fromEntries(
      Object.entries(taskPatch).filter(([, value]) => value !== undefined),
    ) as Partial<Task>;

    return {
      ...oldTask,
      ...serverTask,
      ...patchedTaskValues,
      customFieldValues:
        patchedTaskValues.customFieldValues ??
        serverTask.customFieldValues ??
        oldTask.customFieldValues,
      assignees: patchedTaskValues.assignees ?? serverTask.assignees ?? oldTask.assignees,
      tags: patchedTaskValues.tags ?? serverTask.tags ?? oldTask.tags,
    } satisfies Task;
  }

  completeTask(id: number) {
    this.telemetryContextService.setOperationContext('TaskTracker.Task.Complete', 'task-tracker');
    this.telemetryContextService.recordAction('save', 'Completed Task');
    const oldTask =
      this.tasks().find((t) => t.id === id) || this.myTasks().find((t) => t.id === id);

    if (oldTask) {
      this.updateLocalTask({ ...oldTask, status: 'Completed' });
    }

    return this.taskService.completeTask(id).pipe(
      tap((updatedTask) => {
        this.updateLocalTask(updatedTask);
        this.publishTaskUpsert(updatedTask);
        if (updatedTask.projectId) {
          this.updateProjectCount(updatedTask.projectId, -1, 1);
        }
      }),
      catchError((error) => {
        if (oldTask) {
          this.updateLocalTask(oldTask);
        }
        return throwError(() => error);
      }),
    );
  }

  uncompleteTask(id: number) {
    this.telemetryContextService.setOperationContext('TaskTracker.Task.Uncomplete', 'task-tracker');
    this.telemetryContextService.recordAction('save', 'Reopened Task');
    const oldTask =
      this.tasks().find((t) => t.id === id) || this.myTasks().find((t) => t.id === id);
    if (oldTask) {
      const statuses = oldTask.projectId
        ? (this.projectStatuses().get(oldTask.projectId) ?? [])
        : this.personalStatuses();
      const firstStatus = statuses.length > 0 ? statuses[0].name : 'To Do';
      this.updateLocalTask({ ...oldTask, status: firstStatus, priority: 'Low' });
    }

    return this.taskService.uncompleteTask(id).pipe(
      tap((updatedTask) => {
        this.updateLocalTask(updatedTask);
        this.publishTaskUpsert(updatedTask);
        if (updatedTask.projectId) {
          this.updateProjectCount(updatedTask.projectId, 1, -1);
        }
      }),
      catchError((error) => {
        if (oldTask) {
          this.updateLocalTask(oldTask);
        }
        return throwError(() => error);
      }),
    );
  }

  deleteTask(id: number) {
    this.telemetryContextService.setOperationContext('TaskTracker.Task.Delete', 'task-tracker');
    this.telemetryContextService.recordAction('submit', 'Deleted Task');
    const task = this.tasks().find((t) => t.id === id) || this.myTasks().find((t) => t.id === id);
    return this.taskService.deleteTask(id).pipe(
      tap(() => {
        if (task?.projectId) {
          this.updateProjectCount(
            task.projectId,
            task.status === 'Completed' ? 0 : -1,
            task.status === 'Completed' ? -1 : 0,
          );
        }
        if (task?.parentTaskId) {
          this.tasks.update((tasks) =>
            tasks.map((t) => {
              if (t.id === task.parentTaskId) {
                return { ...t, subTasks: (t.subTasks ?? []).filter((st) => st.id !== id) };
              }
              return t;
            }),
          );
          this.myTasks.update((tasks) =>
            tasks.map((t) => {
              if (t.id === task.parentTaskId) {
                return { ...t, subTasks: (t.subTasks ?? []).filter((st) => st.id !== id) };
              }
              return t;
            }),
          );
        } else {
          // If parent is deleted, all subtasks are also deleted on the server, so sync locally
          this.tasks.update((tasks) => tasks.filter((t) => t.parentTaskId !== id));
          this.myTasks.update((tasks) => tasks.filter((t) => t.parentTaskId !== id));
        }
        this.removeLocalTask(id);
        this.publishTaskDeleted(id);
      }),
    );
  }

  private addLocalTask(task: Task) {
    const selectedId = this.selectedProjectId();
    if (!selectedId || selectedId === task.projectId) {
      this.tasks.update((tasks) => this.upsertTask(tasks, task));
    }
    this.myTasks.update((tasks) => this.upsertTask(tasks, task));
    this.teamTasks.update((tasks) => this.upsertTask(tasks, task as TeamTask));
  }

  private updateLocalTask(task: Task) {
    this.tasks.update((tasks) => tasks.map((t) => (t.id === task.id ? task : t)));
    this.myTasks.update((tasks) => tasks.map((t) => (t.id === task.id ? task : t)));
    this.teamTasks.update((tasks) => tasks.map((t) => (t.id === task.id ? (task as TeamTask) : t)));

    if (task.parentTaskId) {
      this.tasks.update((tasks) =>
        tasks.map((t) => {
          if (t.id === task.parentTaskId) {
            const summary: SubTaskSummary = {
              id: task.id,
              title: task.title,
              status: task.status,
              priority: task.priority,
              dueDate: task.dueDate,
              assignees: task.assignees,
              completedAt: task.completedAt,
              orderIndex: task.orderIndex,
            };
            const updatedSubTasks = (t.subTasks ?? []).map((st) =>
              st.id === task.id ? summary : st,
            );
            if (!updatedSubTasks.some((st) => st.id === task.id)) {
              updatedSubTasks.push(summary);
            }
            return { ...t, subTasks: updatedSubTasks };
          }
          return t;
        }),
      );
      this.myTasks.update((tasks) =>
        tasks.map((t) => {
          if (t.id === task.parentTaskId) {
            const summary: SubTaskSummary = {
              id: task.id,
              title: task.title,
              status: task.status,
              priority: task.priority,
              dueDate: task.dueDate,
              assignees: task.assignees,
              completedAt: task.completedAt,
              orderIndex: task.orderIndex,
            };
            const updatedSubTasks = (t.subTasks ?? []).map((st) =>
              st.id === task.id ? summary : st,
            );
            if (!updatedSubTasks.some((st) => st.id === task.id)) {
              updatedSubTasks.push(summary);
            }
            return { ...t, subTasks: updatedSubTasks };
          }
          return t;
        }),
      );
    }
  }

  private removeLocalTask(id: number) {
    this.tasks.update((tasks) => tasks.filter((t) => t.id !== id));
    this.myTasks.update((tasks) => tasks.filter((t) => t.id !== id));
    this.teamTasks.update((tasks) => tasks.filter((t) => t.id !== id));
  }

  private upsertTask(tasks: Task[], task: Task): Task[] {
    const index = tasks.findIndex((t) => t.id === task.id);
    if (index >= 0) {
      const updated = [...tasks];
      updated[index] = task;
      return updated;
    }
    return [...tasks, task];
  }

  updateTaskStatus(taskId: number, newStatus: string, newIndex?: number) {
    const originalTasks = this.tasks();
    const originalMyTasks = this.myTasks();

    this.tasks.update((tasks) => this.moveTaskLocally(tasks, taskId, newStatus, newIndex));
    this.myTasks.update((tasks) => this.moveTaskLocally(tasks, taskId, newStatus, newIndex));

    return this.updateTask(taskId, { status: newStatus as Task['status'] }).pipe(
      catchError((error) => {
        this.tasks.set(originalTasks);
        this.myTasks.set(originalMyTasks);
        return throwError(() => error);
      }),
    );
  }

  reorderTask(taskId: number, newIndex: number) {
    const originalTasks = this.tasks();
    const originalMyTasks = this.myTasks();

    const task = this.tasks().find((t) => t.id === taskId);
    if (task) {
      this.tasks.update((tasks) => this.moveTaskLocally(tasks, taskId, task.status, newIndex));
    }

    const myTask = this.myTasks().find((t) => t.id === taskId);
    if (myTask) {
      this.myTasks.update((tasks) => this.moveTaskLocally(tasks, taskId, myTask.status, newIndex));
    }

    return this.taskService.reorderTask(taskId, newIndex).pipe(
      tap((updatedTask) => {
        this.updateLocalTask(updatedTask);
        this.publishTaskUpsert(updatedTask);
      }),
      catchError((error) => {
        this.tasks.set(originalTasks);
        this.myTasks.set(originalMyTasks);
        return throwError(() => error);
      }),
    );
  }

  reorderTasks(taskOrders: { taskId: number; orderIndex: number }[], movedTaskId?: number) {
    const originalTasks = this.tasks();
    const originalMyTasks = this.myTasks();

    const applyReorder = (tasks: Task[]) => {
      const updatedTasks = tasks.map((t) => ({ ...t }));
      const taskMap = new Map(updatedTasks.map((t) => [t.id, t]));

      for (const order of taskOrders) {
        const task = taskMap.get(order.taskId);
        if (task) {
          task.orderIndex = order.orderIndex;
        }
      }

      return this.sortTasksByParentOrder(updatedTasks);
    };

    this.tasks.update(applyReorder);
    this.myTasks.update(applyReorder);

    return this.taskService.reorderTasks(taskOrders, movedTaskId).pipe(
      tap((updatedTasks) => {
        const updatedTaskIds = new Set(updatedTasks.map((t) => t.id));

        this.tasks.update((tasks) => {
          const reordered = updatedTasks;
          const remaining = tasks.filter((t) => !updatedTaskIds.has(t.id));
          return this.sortTasksByParentOrder([...reordered, ...remaining]);
        });

        this.myTasks.update((tasks) => {
          const reordered = updatedTasks;
          const remaining = tasks.filter((t) => !updatedTaskIds.has(t.id));
          return this.sortTasksByParentOrder([...reordered, ...remaining]);
        });

        updatedTasks.forEach((task) => this.publishTaskUpsert(task));
      }),
      catchError((error) => {
        this.tasks.set(originalTasks);
        this.myTasks.set(originalMyTasks);
        return throwError(() => error);
      }),
    );
  }

  private moveTaskLocally(
    tasks: Task[],
    taskId: number,
    newStatus: string,
    newIndex?: number,
  ): Task[] {
    const oldTask = tasks.find((t) => t.id === taskId);
    if (!oldTask) return tasks;

    const updatedTask = { ...oldTask, status: newStatus as Task['status'] };
    const remainingTasks = tasks.filter((t) => t.id !== taskId);

    if (newIndex === undefined) {
      return tasks.map((t) => (t.id === taskId ? updatedTask : t));
    }

    const sameStatusTasks = remainingTasks.filter((t) => t.status === newStatus);
    const updatedSubset = [...sameStatusTasks];
    updatedSubset.splice(newIndex, 0, updatedTask);

    const result: Task[] = [];
    let subsetIdx = 0;
    for (const t of tasks) {
      if (t.id === taskId) continue;

      if (t.status === newStatus) {
        if (subsetIdx < updatedSubset.length) {
          result.push(updatedSubset[subsetIdx++]);
        }
      } else {
        result.push(t);
      }
    }

    // If there were fewer items of that status than we expected, append the remainder
    // (This handles cases where we're inserting into a group that might have migrated)
    while (subsetIdx < updatedSubset.length) {
      result.push(updatedSubset[subsetIdx++]);
    }

    return result;
  }

  private reorderTasksLocally(tasks: Task[], taskId: number, newIndex: number): Task[] {
    const task = tasks.find((t) => t.id === taskId);
    if (!task) return tasks;

    const status = task.status;
    const sameStatusTasks = tasks.filter((t) => t.status === status);
    const oldIndex = sameStatusTasks.findIndex((t) => t.id === taskId);

    if (oldIndex === -1 || oldIndex === newIndex) return tasks;

    const updatedSubset = [...sameStatusTasks];
    const [movedTask] = updatedSubset.splice(oldIndex, 1);
    updatedSubset.splice(newIndex, 0, movedTask);

    const result: Task[] = [];
    let subsetIdx = 0;
    for (const t of tasks) {
      if (t.status === status) {
        result.push(updatedSubset[subsetIdx++]);
      } else {
        result.push(t);
      }
    }
    return result;
  }

  private updateProjectCount(projectId: number, totalDelta: number, completedDelta: number) {
    this.projects.update((projects) =>
      projects.map((p) => {
        if (p.id === projectId) {
          return {
            ...p,
            taskCount: p.taskCount + totalDelta,
            completedTaskCount: p.completedTaskCount + completedDelta,
          };
        }
        return p;
      }),
    );
  }

  saveBoardCardConfig(projectId: number | null, fields: BoardCardField[]) {
    this.boardCardConfig.update((map) => {
      const next = new Map(map);
      next.set(projectId, { projectId, visibleFields: fields });
      return next;
    });
    // In a real app, this would also be persisted to the backend/personal settings
    return of(void 0);
  }

  private refreshCurrentTasks() {
    const context = this.taskViewContext();
    const projectId = this.selectedProjectId();
    if (context === 'project' && projectId) {
      this.loadProjectTasks(projectId);
    } else if (context === 'myTeam') {
      this.loadMyTeamTasks();
    } else {
      this.loadMyTasks();
    }
  }

  private readonly filterCache = new Map<number | null, string>();

  selectProject(projectId: number | null) {
    if (projectId === null) {
      this.selectMyTasks();
      return;
    }

    // Save current filter for the previous context
    this.filterCache.set(this.selectedProjectId(), this.taskFilter());

    this.taskViewContext.set('project');
    this.selectedProjectId.set(projectId);
    if (projectId) {
      void this.joinNewProjectGroup(projectId);
    }

    if (projectId) {
      this.loadProjectColumns(projectId);
      this.loadProjectCustomFields(projectId);
      this.loadProjectStatuses(projectId);
    } else {
      this.loadPersonalColumns();
      this.loadPersonalCustomFields();
      this.loadPersonalStatuses();
    }

    // Restore or clear filter for the new context
    const cachedFilter = this.filterCache.get(projectId) || '';
    this.taskFilter.set(cachedFilter);

    // Clear current tasks to avoid stale data ghosting while loading the new project
    this.tasks.set([]);

    this.loadUserSettings();
    this.loadProjectTasks(projectId);
  }

  selectMyTasks() {
    if (this.taskViewContext() === 'project') {
      this.filterCache.set(this.selectedProjectId(), this.taskFilter());
    }
    this.taskViewContext.set('myTasks');
    this.selectedProjectId.set(null);
    this.loadPersonalColumns();
    this.loadPersonalCustomFields();
    this.loadPersonalStatuses();
    const cachedFilter = this.filterCache.get(null) || '';
    this.taskFilter.set(cachedFilter);
    this.tasks.set([]);
    this.loadUserSettings();
    this.loadMyTasks();
  }

  createSubTask(parentTaskId: number, task: Partial<Task>) {
    return this.taskService.createTask({ ...task, parentTaskId }).pipe(
      tap((newTask) => {
        this.addLocalTask(newTask);
        // Update parent task's subTasks array locally
        this.tasks.update((tasks) =>
          tasks.map((t) => {
            if (t.id === parentTaskId) {
              const summary: SubTaskSummary = {
                id: newTask.id,
                title: newTask.title,
                status: newTask.status,
                priority: newTask.priority,
                dueDate: newTask.dueDate,
                assignees: newTask.assignees,
                completedAt: newTask.completedAt,
                orderIndex: newTask.orderIndex,
              };
              return { ...t, subTasks: [...(t.subTasks ?? []), summary] };
            }
            return t;
          }),
        );
        this.myTasks.update((tasks) =>
          tasks.map((t) => {
            if (t.id === parentTaskId) {
              const summary: SubTaskSummary = {
                id: newTask.id,
                title: newTask.title,
                status: newTask.status,
                priority: newTask.priority,
                dueDate: newTask.dueDate,
                assignees: newTask.assignees,
                completedAt: newTask.completedAt,
                orderIndex: newTask.orderIndex,
              };
              return { ...t, subTasks: [...(t.subTasks ?? []), summary] };
            }
            return t;
          }),
        );
      }),
    );
  }

  selectMyTeam() {
    if (this.taskViewContext() === 'project') {
      this.filterCache.set(this.selectedProjectId(), this.taskFilter());
    }
    this.taskViewContext.set('myTeam');
    this.selectedProjectId.set(null);
    this.loadMyProjects();
    this.loadTeamColumns();
    this.tasks.set([]);
    this.loadUserSettings();
    this.loadMyTeamTasks();
  }

  resetMyTeamFiltersAndReload() {
    this.myTeamHideCompleted.set(true);
    this.myTeamTaskFilter.set('');
    this.myTeamSelectedAssigneeEmails.set(new Set());
    this.loadMyTeamTasks();
  }

  loadProjectColumns(projectId: number, force = false) {
    if (!force && this.projectColumns().has(projectId)) {
      return;
    }
    if (this.loadingProjectColumns.has(projectId)) {
      return;
    }
    this.loadingProjectColumns.add(projectId);
    this.taskListColumnService
      .getColumns(projectId)
      .pipe(
        finalize(() => {
          this.loadingProjectColumns.delete(projectId);
        }),
      )
      .subscribe((response) => {
        this.setProjectColumns(projectId, response.columns);
      });
  }

  setProjectColumns(projectId: number, columns: TaskListColumnViewModel[]) {
    this.projectColumns.update((map) => {
      const next = new Map(map);
      next.set(
        projectId,
        this.normalizeColumns(columns).sort((a, b) => a.sortOrder - b.sortOrder),
      );
      return next;
    });
  }

  saveProjectColumns(projectId: number, columns: TaskListColumnViewModel[]) {
    this.setProjectColumns(projectId, columns);
    return this.taskListColumnService
      .saveColumns(projectId, columns)
      .pipe(
        tap((response) =>
          this.setProjectColumns(projectId, this.mergeColumns(response.columns, columns)),
        ),
      );
  }

  resetProjectColumns(projectId: number) {
    return this.taskListColumnService
      .resetColumns(projectId)
      .pipe(tap((response) => this.setProjectColumns(projectId, response.columns)));
  }

  loadPersonalColumns(force = false) {
    if (!force && this.personalColumns().length > 0) {
      return;
    }
    if (this.loadingPersonalColumns) {
      return;
    }
    this.loadingPersonalColumns = true;
    this.taskListColumnService
      .getPersonalColumns()
      .pipe(
        finalize(() => {
          this.loadingPersonalColumns = false;
        }),
      )
      .subscribe((response) => {
        this.personalColumns.set(
          this.normalizeColumns(response.columns).sort((a, b) => a.sortOrder - b.sortOrder),
        );
      });
  }

  savePersonalColumns(columns: TaskListColumnViewModel[]) {
    this.personalColumns.set(
      this.normalizeColumns(columns).sort((a, b) => a.sortOrder - b.sortOrder),
    );
    return this.taskListColumnService.savePersonalColumns(columns).pipe(
      tap((response) => {
        this.personalColumns.set(
          this.mergeColumns(response.columns, columns).sort((a, b) => a.sortOrder - b.sortOrder),
        );
      }),
    );
  }

  resetPersonalColumns() {
    return this.taskListColumnService.resetPersonalColumns().pipe(
      tap((response) => {
        this.personalColumns.set(
          this.normalizeColumns(response.columns).sort((a, b) => a.sortOrder - b.sortOrder),
        );
      }),
    );
  }

  loadTeamColumns(force = false) {
    if (!force && this.teamColumns().length > 0) {
      return;
    }
    if (this.loadingTeamColumns) {
      return;
    }
    this.loadingTeamColumns = true;
    this.taskListColumnService
      .getTeamColumns()
      .pipe(
        finalize(() => {
          this.loadingTeamColumns = false;
        }),
      )
      .subscribe((response) => {
        this.teamColumns.set(
          this.normalizeColumns(response.columns).sort((a, b) => a.sortOrder - b.sortOrder),
        );
      });
  }

  saveTeamColumns(columns: TaskListColumnViewModel[]) {
    this.teamColumns.set(this.normalizeColumns(columns).sort((a, b) => a.sortOrder - b.sortOrder));
    return this.taskListColumnService.saveTeamColumns(columns).pipe(
      tap((response) => {
        this.teamColumns.set(
          this.mergeColumns(response.columns, columns).sort((a, b) => a.sortOrder - b.sortOrder),
        );
      }),
    );
  }

  resetTeamColumns() {
    return this.taskListColumnService.resetTeamColumns().pipe(
      tap((response) => {
        this.teamColumns.set(
          this.normalizeColumns(response.columns).sort((a, b) => a.sortOrder - b.sortOrder),
        );
      }),
    );
  }

  private normalizeColumns(columns: TaskListColumnViewModel[]) {
    const existing = new Map(columns.map((col) => [col.columnKey, col]));
    const merged = [...columns];
    let maxSortOrder = columns.reduce((max, col) => Math.max(max, col.sortOrder), -1);

    for (const col of this.defaultColumns) {
      if (!existing.has(col.columnKey)) {
        maxSortOrder += 1;
        merged.push({ ...col, sortOrder: maxSortOrder });
      }
    }

    return merged;
  }

  private mergeColumns(
    columns: TaskListColumnViewModel[],
    fallbackColumns: TaskListColumnViewModel[],
  ) {
    const mergedMap = new Map(columns.map((col) => [col.columnKey, col]));
    for (const col of fallbackColumns) {
      mergedMap.set(col.columnKey, col);
    }

    const merged = Array.from(mergedMap.values());
    return this.normalizeColumns(merged);
  }

  createProject(project: Partial<Project>) {
    this.telemetryContextService.setOperationContext('TaskTracker.Project.Create', 'task-tracker');
    this.telemetryContextService.recordAction('save', 'Created Project');
    return this.projectService.createProject(project).pipe(
      tap((newProject) => {
        this.upsertLocalProject(newProject, true);
        this.toastService.success('Projects', 'Project created successfully.');
      }),
    );
  }

  private publishTaskUpsert(task: Task) {
    this.syncChannel?.postMessage({
      sourceId: this.syncSourceId,
      action: 'task-upsert',
      task,
    } satisfies TaskSyncMessage);
  }

  private publishTaskDeleted(taskId: number) {
    this.syncChannel?.postMessage({
      sourceId: this.syncSourceId,
      action: 'task-delete',
      taskId,
    } satisfies TaskSyncMessage);
  }

  private readonly handleTaskSyncMessage = (event: MessageEvent<unknown>) => {
    const message = event.data as TaskSyncMessage | undefined;
    if (!message || message.sourceId === this.syncSourceId) {
      return;
    }

    runInInjectionContext(this.injector, () => {
      if (message.action === 'task-upsert') {
        this.applySyncedTask(message.task);
        return;
      }

      if (message.action === 'task-delete') {
        this.handleRemoteTaskDeleted(0, message.taskId);
      }
    });
  };

  private applySyncedTask(task: Task) {
    const oldTask =
      this.tasks().find((t) => t.id === task.id) || this.myTasks().find((t) => t.id === task.id);

    if (!oldTask) {
      this.addLocalTask(task);
      if (task.projectId) {
        this.updateProjectCount(
          task.projectId,
          task.status === 'Completed' ? 0 : 1,
          task.status === 'Completed' ? 1 : 0,
        );
      }
      return;
    }

    this.updateLocalTask(task);

    if (oldTask.projectId !== task.projectId) {
      if (oldTask.projectId) {
        this.updateProjectCount(oldTask.projectId, -1, oldTask.status === 'Completed' ? -1 : 0);
      }
      if (task.projectId) {
        this.updateProjectCount(task.projectId, 1, task.status === 'Completed' ? 1 : 0);
      }
      return;
    }

    if (task.projectId && oldTask.status !== task.status) {
      const completedDelta = task.status === 'Completed' ? 1 : -1;
      this.updateProjectCount(task.projectId, -completedDelta, completedDelta);
    }
  }

  updateProject(id: number, project: Partial<Project>) {
    return this.projectService.updateProject(id, this.buildProjectUpdatePayload(id, project)).pipe(
      tap((updatedProject) => {
        this.projects.update((projects) => projects.map((p) => (p.id === id ? updatedProject : p)));
        if (updatedProject.isArchived && this.selectedProjectId() === id) {
          this.selectProject(null);
        }
      }),
    );
  }

  private buildProjectUpdatePayload(id: number, project: Partial<Project>) {
    const existingProject = this.projects().find((item) => item.id === id);
    return existingProject ? { ...existingProject, ...project } : project;
  }

  deleteProject(id: number) {
    return this.projectService.deleteProject(id).pipe(
      tap(() => {
        this.projects.update((projects) => projects.filter((p) => p.id !== id));
        if (this.selectedProjectId() === id) {
          this.selectProject(null);
        }
      }),
    );
  }

  addProjectMember(
    projectId: number,
    member: { userId: string; email: string; displayName: string; role: string },
  ) {
    return this.projectService
      .addMember(projectId, {
        user: {
          id: member.userId,
          email: member.email,
          displayName: member.displayName,
        },
        role: member.role,
      })
      .pipe(tap(() => this.loadProject(projectId)));
  }

  removeProjectMember(projectId: number, email: string) {
    return this.projectService
      .removeMember(projectId, email)
      .pipe(tap(() => this.loadProject(projectId)));
  }

  updateMemberRole(projectId: number, email: string, role: string) {
    return this.projectService
      .updateMemberRole(projectId, email, role)
      .pipe(tap(() => this.loadProject(projectId)));
  }

  updateProjectNotificationSettings(
    projectId: number,
    patch: Partial<ProjectNotificationSettings>,
  ) {
    const previous = this.projectNotificationSettings().get(projectId) ?? {
      taskAssignmentEmailEnabled: true,
    };
    const next = { ...previous, ...patch };

    this.projectNotificationSettings.update((map) => {
      const updated = new Map(map);
      updated.set(projectId, next);
      return updated;
    });

    return this.projectNotificationSettingsService.updateSettings(projectId, next).pipe(
      tap((saved) => {
        this.projectNotificationSettings.update((map) => {
          const updated = new Map(map);
          updated.set(projectId, saved);
          return updated;
        });
        this.toastService.success('Notifications', 'Assignment email preference updated.');
      }),
      catchError((error) => {
        this.projectNotificationSettings.update((map) => {
          const updated = new Map(map);
          updated.set(projectId, previous);
          return updated;
        });
        this.toastService.error('Notifications', 'Failed to update assignment email preference.');
        return throwError(() => error);
      }),
    );
  }

  loadMyTags(force = false) {
    if (!force && this.myTags().length > 0) return;

    this.tagService.getMyTags().subscribe((tags) => {
      this.myTags.set(tags);
    });
  }

  createTag(tag: Partial<Tag>) {
    return this.tagService.createTag(tag).pipe(
      tap((newTag) => {
        if (newTag.projectId) {
          this.addLocalProjectTag(newTag.projectId, newTag);
        } else {
          this.myTags.update((tags) => [...tags, newTag]);
        }
      }),
    );
  }

  updateTag(id: number, tag: Partial<Tag>) {
    return this.tagService.updateTag(id, tag).pipe(
      tap((updatedTag) => {
        if (updatedTag.projectId) {
          this.updateLocalProjectTag(updatedTag.projectId, updatedTag);
        } else {
          this.myTags.update((tags) => tags.map((t) => (t.id === id ? updatedTag : t)));
        }
      }),
    );
  }

  deleteTag(id: number, projectId?: number) {
    return this.tagService.deleteTag(id).pipe(
      tap(() => {
        if (projectId) {
          this.removeLocalProjectTag(projectId, id);
        } else {
          this.myTags.update((tags) => tags.filter((t) => t.id !== id));
        }
      }),
    );
  }

  // Custom Fields
  loadProjectCustomFields(projectId: number, force = false) {
    if (!force && this.projectCustomFields().has(projectId)) {
      return;
    }
    if (this.loadingProjectCustomFields.has(projectId)) {
      return;
    }
    this.loadingProjectCustomFields.add(projectId);
    this.customFieldService
      .getProjectCustomFields(projectId)
      .pipe(
        finalize(() => {
          this.loadingProjectCustomFields.delete(projectId);
        }),
      )
      .subscribe((fields) => {
        this.projectCustomFields.update((map) => {
          const newMap = new Map(map);
          newMap.set(projectId, fields);
          return newMap;
        });
      });
  }

  getCustomFieldsForProject(projectId: number): CustomFieldDefinition[] {
    return this.projectCustomFields().get(projectId) ?? [];
  }

  loadPersonalCustomFields(force = false) {
    if (!force && this.hasLoadedPersonalCustomFields) {
      return;
    }
    if (this.loadingPersonalCustomFields) {
      return;
    }
    this.loadingPersonalCustomFields = true;
    this.customFieldService
      .getPersonalCustomFields()
      .pipe(
        finalize(() => {
          this.loadingPersonalCustomFields = false;
        }),
      )
      .subscribe((fields) => {
        this.personalCustomFields.set(fields);
        this.hasLoadedPersonalCustomFields = true;
      });
  }

  reorderProjectCustomFields(projectId: number, ids: number[]) {
    return this.customFieldService.reorderProjectCustomFields(projectId, ids).pipe(
      tap(() => {
        const fields = this.projectCustomFields().get(projectId) ?? [];
        const reordered = ids
          .map((id, index) => {
            const field = fields.find((candidate) => candidate.id === id);
            return field ? { ...field, displayOrder: index } : null;
          })
          .filter((field): field is CustomFieldDefinition => !!field);
        this.projectCustomFields.update((map) => {
          const next = new Map(map);
          next.set(projectId, reordered);
          return next;
        });
      }),
    );
  }

  reorderPersonalCustomFields(ids: number[]) {
    return this.customFieldService.reorderPersonalCustomFields(ids).pipe(
      tap(() => {
        const fields = this.personalCustomFields();
        const reordered = ids
          .map((id, index) => {
            const field = fields.find((candidate) => candidate.id === id);
            return field ? { ...field, displayOrder: index } : null;
          })
          .filter((field): field is CustomFieldDefinition => !!field);
        this.personalCustomFields.set(reordered);
      }),
    );
  }

  createCustomField(request: CreateCustomFieldRequest) {
    return this.customFieldService.createCustomField(request).pipe(
      tap(() => {
        if (request.projectId) {
          this.loadProjectCustomFields(request.projectId, true);
          this.loadProjectColumns(request.projectId, true);
        } else {
          this.loadPersonalCustomFields(true);
          this.loadPersonalColumns(true);
        }
      }),
    );
  }

  updateCustomField(id: number, projectId: number | null, request: UpdateCustomFieldRequest) {
    return this.customFieldService.updateCustomField(id, request).pipe(
      tap(() => {
        if (projectId) {
          this.loadProjectCustomFields(projectId, true);
          this.loadProjectColumns(projectId, true);
        } else {
          this.loadPersonalCustomFields(true);
          this.loadPersonalColumns(true);
        }
      }),
    );
  }

  deleteCustomField(id: number, projectId: number | null) {
    return this.customFieldService.deleteCustomField(id).pipe(
      tap(() => {
        if (projectId) {
          this.loadProjectCustomFields(projectId, true);
          this.loadProjectColumns(projectId, true);
        } else {
          this.loadPersonalCustomFields(true);
          this.loadPersonalColumns(true);
        }
      }),
    );
  }

  addCustomFieldOption(fieldId: number, projectId: number | null, value: string) {
    return this.customFieldService.addOption(fieldId, value).pipe(
      tap(() => {
        if (projectId) {
          this.loadProjectCustomFields(projectId, true);
        } else {
          this.loadPersonalCustomFields(true);
        }
      }),
    );
  }

  deleteCustomFieldOption(optionId: number, projectId: number | null) {
    return this.customFieldService.deleteOption(optionId).pipe(
      tap(() => {
        if (projectId) {
          this.loadProjectCustomFields(projectId, true);
        } else {
          this.loadPersonalCustomFields(true);
        }
      }),
    );
  }

  loadProjectStatuses(projectId: number, force = false) {
    if (!force && this.projectStatuses().has(projectId)) {
      return;
    }
    if (this.loadingProjectStatuses.has(projectId)) {
      return;
    }
    this.loadingProjectStatuses.add(projectId);
    this.statusService
      .getProjectStatuses(projectId)
      .pipe(
        finalize(() => {
          this.loadingProjectStatuses.delete(projectId);
        }),
      )
      .subscribe((statuses) => {
        this.projectStatuses.update((map) => {
          const newMap = new Map(map);
          newMap.set(projectId, statuses);
          return newMap;
        });
      });
  }

  getStatusesForProject(projectId: number): StatusDefinition[] {
    return this.projectStatuses().get(projectId) ?? [];
  }

  loadPersonalStatuses(force = false) {
    if (!force && this.personalStatuses().length > 0) {
      return;
    }
    if (this.loadingPersonalStatuses) {
      return;
    }
    this.loadingPersonalStatuses = true;
    this.statusService
      .getPersonalStatuses()
      .pipe(
        finalize(() => {
          this.loadingPersonalStatuses = false;
        }),
      )
      .subscribe((statuses) => {
        this.personalStatuses.set(statuses);
      });
  }

  createStatus(request: { projectId?: number; name: string; color: string }) {
    return this.statusService.createStatus(request).pipe(
      tap(() => {
        if (request.projectId) {
          this.loadProjectStatuses(request.projectId, true);
        } else {
          this.loadPersonalStatuses(true);
        }
      }),
    );
  }

  updateStatus(id: number, projectId: number | null, request: { name: string; color: string }) {
    return this.statusService.updateStatus(id, request).pipe(
      tap(() => {
        if (projectId) {
          this.loadProjectStatuses(projectId, true);
        } else {
          this.loadPersonalStatuses(true);
        }
      }),
    );
  }

  deleteStatus(id: number, projectId: number | null) {
    return this.statusService.deleteStatus(id).pipe(
      tap(() => {
        if (projectId) {
          this.loadProjectStatuses(projectId, true);
        } else {
          this.loadPersonalStatuses(true);
        }
      }),
    );
  }

  reorderStatuses(projectId: number | null, statusIds: number[]) {
    const reorder$ = projectId
      ? this.statusService.reorderProjectStatuses(projectId, statusIds)
      : this.statusService.reorderPersonalStatuses(statusIds);

    return reorder$.pipe(
      tap(() => {
        if (projectId) {
          this.loadProjectStatuses(projectId, true);
        } else {
          this.loadPersonalStatuses(true);
        }
      }),
    );
  }

  // SignalR lifecycle
  async initSignalR(): Promise<void> {
    await this.signalRService.joinHome();
    const projectIds = this.projects().map((p) => p.id);
    if (projectIds.length > 0) {
      await this.signalRService.joinAllProjects(projectIds);
    }
    this.signalRService.setupDataEventHandlers(this.buildDataEventCallbacks());
  }

  async disposeSignalR(): Promise<void> {
    await this.signalRService.leaveAllProjects();
    await this.signalRService.leaveHome();
  }

  async handleReconnect(): Promise<void> {
    await this.signalRService.joinHome();
    const projectIds = this.projects().map((p) => p.id);
    if (projectIds.length > 0) {
      await this.signalRService.joinAllProjects(projectIds);
    }
    this.loadMyProjects(true);
    this.loadMyTasks();
    this.loadHierarchy();
    this.loadTemplates();
    this.refreshCurrentTasks();
  }

  async joinNewProjectGroup(projectId: number): Promise<void> {
    await this.signalRService.joinAllProjects([projectId]);
  }

  private buildDataEventCallbacks(): DataEventCallbacks {
    return {
      // eslint-disable-next-line @typescript-eslint/no-empty-function
      onCommentCreated: () => {},
      // eslint-disable-next-line @typescript-eslint/no-empty-function
      onCommentUpdated: () => {},
      // eslint-disable-next-line @typescript-eslint/no-empty-function
      onCommentDeleted: () => {},
      onTaskCreated: (e) => {
        this.handleRemoteTaskCreated(e.projectId, e.task);
      },
      onTaskUpdated: (e) => {
        this.handleRemoteTaskUpdated(e.task);
      },
      onTaskDeleted: (e) => {
        this.handleRemoteTaskDeleted(e.projectId, e.taskId);
      },
      onProjectUpdated: (e) => {
        this.updateLocalProject(e.project);
      },
      onProjectDeleted: (e) => {
        this.handleRemoteProjectDeleted(e.projectId);
      },
      onProjectAccessGranted: (e) => {
        this.handleRemoteProjectAccessGranted(e.project);
      },
      onProjectAccessRevoked: (e) => {
        this.handleRemoteProjectAccessRevoked(e.projectId);
      },
      onProjectMemberAdded: (e) => {
        this.updateLocalProject(e.project);
      },
      onProjectMemberRemoved: (e) => {
        this.updateLocalProject(e.project);
      },
      onProjectMemberRoleUpdated: (e) => {
        this.updateLocalProject(e.project);
      },
      onTagCreated: (e) => {
        this.addLocalProjectTag(e.projectId, e.tag);
      },
      onTagUpdated: (e) => {
        this.updateLocalProjectTag(e.projectId, e.tag);
      },
      onTagDeleted: (e) => {
        this.removeLocalProjectTag(e.projectId, e.tagId);
      },
      onCustomFieldCreated: (e) => {
        this.addLocalCustomField(e.projectId, e.customField);
      },
      onCustomFieldUpdated: (e) => {
        this.updateLocalCustomField(e.projectId, e.customField);
      },
      onCustomFieldDeleted: (e) => {
        this.removeLocalCustomField(e.projectId, e.customFieldId);
      },
      onCustomFieldOptionAdded: (e) => {
        this.addLocalCustomFieldOption(e.projectId, e.customFieldId, e.option);
      },
      onCustomFieldOptionDeleted: (e) => {
        this.removeLocalCustomFieldOption(e.projectId, e.customFieldId, e.optionId);
      },
      onColumnsUpdated: (e) => {
        this.setProjectColumns(e.projectId, e.columns);
      },
    };
  }

  // Remote event handlers
  private handleRemoteTaskCreated(projectId: number, task: Task) {
    const selectedId = this.selectedProjectId();
    const isInTasks =
      (!selectedId || selectedId === task.projectId) && this.tasks().some((t) => t.id === task.id);
    const isInMyTasks = this.myTasks().some((t) => t.id === task.id);
    const locallyExists = isInTasks || isInMyTasks;

    if (locallyExists) return;

    this.addLocalTask(task);
    if (task.projectId) {
      this.updateProjectCount(
        task.projectId,
        task.status === 'Completed' ? 0 : 1,
        task.status === 'Completed' ? 1 : 0,
      );
    }
  }

  private handleRemoteTaskUpdated(task: Task) {
    this.updateLocalTask(task);
    this.tasks.update((tasks) => this.sortTasksByParentOrder([...tasks]));
    this.myTasks.update((tasks) => this.sortTasksByParentOrder([...tasks]));
  }

  private handleRemoteTaskDeleted(projectId: number, taskId: number) {
    const task =
      this.tasks().find((t) => t.id === taskId) || this.myTasks().find((t) => t.id === taskId);
    if (task?.projectId) {
      this.updateProjectCount(
        task.projectId,
        task.status === 'Completed' ? 0 : -1,
        task.status === 'Completed' ? -1 : 0,
      );
    }
    this.removeLocalTask(taskId);
  }

  private sortTasksByParentOrder(tasks: Task[]): Task[] {
    const tasksByParentId = new Map<number | null, Task[]>();
    for (const task of tasks) {
      const parentTaskId = task.parentTaskId ?? null;
      const existing = tasksByParentId.get(parentTaskId) ?? [];
      existing.push(task);
      tasksByParentId.set(parentTaskId, existing);
    }
    for (const siblingGroup of tasksByParentId.values()) {
      siblingGroup.sort((a, b) => (a.orderIndex ?? Infinity) - (b.orderIndex ?? Infinity));
    }
    const orderedTasks: Task[] = [];
    const visitedTaskIds = new Set<number>();
    const appendTaskAndDescendants = (task: Task) => {
      if (visitedTaskIds.has(task.id)) {
        return;
      }
      visitedTaskIds.add(task.id);
      orderedTasks.push(task);
      const childTasks = tasksByParentId.get(task.id) ?? [];
      for (const childTask of childTasks) {
        appendTaskAndDescendants(childTask);
      }
    };
    const rootTasks = tasksByParentId.get(null) ?? [];
    for (const rootTask of rootTasks) {
      appendTaskAndDescendants(rootTask);
    }
    const remainingTasks = tasks.filter((task) => !visitedTaskIds.has(task.id));
    return [...orderedTasks, ...remainingTasks];
  }

  private handleRemoteProjectDeleted(projectId: number) {
    this.projects.update((projects) => projects.filter((p) => p.id !== projectId));
    if (this.selectedProjectId() === projectId) {
      this.selectProject(null);
    }
  }

  private async handleRemoteProjectAccessGranted(project: Project) {
    this.upsertLocalProject(project, true);
    await this.joinNewProjectGroup(project.id);
  }

  private handleRemoteProjectAccessRevoked(projectId: number) {
    this.projects.update((projects) => projects.filter((p) => p.id !== projectId));
    if (this.selectedProjectId() === projectId) {
      this.selectProject(null);
    }
  }

  private updateLocalProject(project: Project) {
    this.upsertLocalProject(project);
  }

  private upsertLocalProject(project: Project, toTop = false) {
    if (project.isArchived && this.selectedProjectId() === project.id) {
      this.selectProject(null);
    }
    this.projects.update((projects) => {
      const index = projects.findIndex((p) => p.id === project.id);
      if (index >= 0) {
        const updated = [...projects];
        updated[index] = project;
        if (toTop && index > 0) {
          const [moved] = updated.splice(index, 1);
          return [moved, ...updated];
        }
        return updated;
      }
      return toTop ? [project, ...projects] : [...projects, project];
    });
  }

  private addLocalProjectTag(projectId: number, tag: Tag) {
    this.projects.update((projects) =>
      projects.map((p) => {
        if (p.id === projectId) {
          const tags = p.tags ?? [];
          if (tags.some((t) => t.id === tag.id)) return p;
          return { ...p, tags: [...tags, tag] };
        }
        return p;
      }),
    );
  }

  private updateLocalProjectTag(projectId: number, tag: Tag) {
    this.projects.update((projects) =>
      projects.map((p) => {
        if (p.id === projectId) {
          return { ...p, tags: (p.tags ?? []).map((t) => (t.id === tag.id ? tag : t)) };
        }
        return p;
      }),
    );
  }

  private removeLocalProjectTag(projectId: number, tagId: number) {
    this.projects.update((projects) =>
      projects.map((p) => {
        if (p.id === projectId) {
          return { ...p, tags: (p.tags ?? []).filter((t) => t.id !== tagId) };
        }
        return p;
      }),
    );
  }

  private addLocalCustomField(projectId: number, field: CustomFieldDefinition) {
    this.projectCustomFields.update((map) => {
      const newMap = new Map(map);
      const fields = newMap.get(projectId) ?? [];
      if (fields.some((f) => f.id === field.id)) return map;
      newMap.set(projectId, [...fields, field]);
      return newMap;
    });
  }

  private updateLocalCustomField(projectId: number, field: CustomFieldDefinition) {
    this.projectCustomFields.update((map) => {
      const fields = map.get(projectId);
      if (!fields) return map;
      const newMap = new Map(map);
      newMap.set(
        projectId,
        fields.map((f) => (f.id === field.id ? field : f)),
      );
      return newMap;
    });
  }

  private removeLocalCustomField(projectId: number, fieldId: number) {
    this.projectCustomFields.update((map) => {
      const fields = map.get(projectId);
      if (!fields) return map;
      const newMap = new Map(map);
      newMap.set(
        projectId,
        fields.filter((f) => f.id !== fieldId),
      );
      return newMap;
    });
  }

  private addLocalCustomFieldOption(
    projectId: number,
    customFieldId: number,
    option: { id: number; customFieldDefinitionId: number; value: string; displayOrder: number },
  ) {
    this.projectCustomFields.update((map) => {
      const fields = map.get(projectId);
      if (!fields) return map;
      const newMap = new Map(map);
      newMap.set(
        projectId,
        fields.map((f) => {
          if (f.id === customFieldId) {
            const options = f.options ?? [];
            if (options.some((o) => o.id === option.id)) return f;
            return { ...f, options: [...options, option] };
          }
          return f;
        }),
      );
      return newMap;
    });
  }

  private removeLocalCustomFieldOption(projectId: number, customFieldId: number, optionId: number) {
    this.projectCustomFields.update((map) => {
      const fields = map.get(projectId);
      if (!fields) return map;
      const newMap = new Map(map);
      newMap.set(
        projectId,
        fields.map((f) => {
          if (f.id === customFieldId) {
            return { ...f, options: (f.options ?? []).filter((o) => o.id !== optionId) };
          }
          return f;
        }),
      );
      return newMap;
    });
  }

  // Templates
  loadTemplates() {
    this.loadingTemplates.set(true);
    this.templateService
      .getTemplates()
      .pipe(finalize(() => this.loadingTemplates.set(false)))
      .subscribe((templates) => {
        this.templates.set(templates);
      });
  }

  createTemplateFromProject(
    projectId: number,
    name: string,
    description?: string,
    taskIds?: number[],
  ) {
    return this.templateService
      .createTemplateFromProject(projectId, name, description, taskIds)
      .pipe(
        tap((newTemplate) => {
          this.templates.update((templates) => [...templates, newTemplate]);
        }),
      );
  }

  applyTemplate(templateId: number, name: string, description?: string) {
    return this.templateService.applyTemplate(templateId, name, description).pipe(
      tap(() => {
        this.loadMyProjects(true);
      }),
    );
  }

  updateTemplate(id: number, template: Partial<ProjectTemplate>) {
    return this.templateService.updateTemplate(id, template).pipe(
      tap((updatedTemplate) => {
        this.templates.update((templates) => {
          const index = templates.findIndex((t) => t.id === id);
          if (index >= 0) {
            const newTemplates = [...templates];
            newTemplates[index] = updatedTemplate;
            return newTemplates;
          }
          return [...templates, updatedTemplate];
        });
      }),
    );
  }

  deleteTemplate(id: number) {
    return this.templateService.deleteTemplate(id).pipe(
      tap(() => {
        this.templates.update((templates) => templates.filter((t) => t.id !== id));
      }),
    );
  }

  loadTemplate(id: number) {
    return this.templateService.getTemplate(id).pipe(
      tap((updatedTemplate) => {
        this.templates.update((templates) => {
          const index = templates.findIndex((t) => t.id === id);
          if (index >= 0) {
            const newTemplates = [...templates];
            newTemplates[index] = updatedTemplate;
            return newTemplates;
          }
          return [...templates, updatedTemplate];
        });
      }),
    );
  }

  addTemplateMember(
    templateId: number,
    member: { userId: string; email: string; displayName: string; photoUrl: string; role: string },
  ) {
    return this.templateService
      .addMember(templateId, {
        user: {
          id: member.userId,
          email: member.email,
          displayName: member.displayName,
          photoUrl: member.photoUrl,
        },
        role: member.role,
      })
      .pipe(switchMap(() => this.loadTemplate(templateId)));
  }

  updateTemplateMemberRole(templateId: number, email: string, role: string) {
    return this.templateService
      .updateMemberRole(templateId, email, role)
      .pipe(switchMap(() => this.loadTemplate(templateId)));
  }

  removeTemplateMember(templateId: number, email: string) {
    return this.templateService
      .removeMember(templateId, email)
      .pipe(switchMap(() => this.loadTemplate(templateId)));
  }
}

function extractTaskTrackerErrorCode(error: unknown): string | undefined {
  if (!error || typeof error !== 'object' || !('status' in error)) {
    return undefined;
  }

  const status = (error as { status?: unknown }).status;
  if (typeof status !== 'number') {
    return undefined;
  }

  return `HTTP_${status}`;
}
