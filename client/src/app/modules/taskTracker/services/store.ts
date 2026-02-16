import {
  DestroyRef,
  Injectable,
  Injector,
  computed,
  inject,
  runInInjectionContext,
  signal,
} from '@angular/core';
import { finalize, map, of, switchMap, tap } from 'rxjs';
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
import { Project, ProjectTemplate, Tag, Task } from '../viewmodels/task';
import { TaskListColumnViewModel } from '../viewmodels/task-list-column';
import { CustomFieldService } from './custom-field-service';
import { ProjectService } from './project-service';
import { TagService } from './tag-service';
import { TaskListColumnService } from './task-list-column.service';
import { TaskService } from './task-service';
import { DataEventCallbacks, TaskTrackerSignalRService } from './task-tracker-signalr.service';
import { TemplateService } from './template-service';

type TaskSyncMessage =
  | { sourceId: string; action: 'task-upsert'; task: Task }
  | { sourceId: string; action: 'task-delete'; taskId: number };

@Injectable({ providedIn: 'root' })
export class TaskTrackerStore {
  private readonly taskService = inject(TaskService);
  private readonly projectService = inject(ProjectService);
  private readonly tagService = inject(TagService);
  private readonly customFieldService = inject(CustomFieldService);
  private readonly taskListColumnService = inject(TaskListColumnService);
  private readonly templateService = inject(TemplateService);
  private readonly signalRService = inject(TaskTrackerSignalRService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly injector = inject(Injector);
  private readonly syncSourceId = `${Date.now()}-${Math.random().toString(36).slice(2)}`;
  private readonly syncChannel =
    typeof BroadcastChannel === 'undefined' ? null : new BroadcastChannel('task-tracker-task-sync');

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
  readonly projects = signal<Project[]>([]);
  readonly templates = signal<ProjectTemplate[]>([]);
  readonly myTags = signal<Tag[]>([]);
  readonly projectCustomFields = signal<Map<number, CustomFieldDefinition[]>>(new Map());
  readonly projectColumns = signal<Map<number, TaskListColumnViewModel[]>>(new Map());
  readonly boardCardConfig = signal<Map<number | null, BoardCardConfig>>(new Map());
  readonly personalCustomFields = signal<CustomFieldDefinition[]>([]);
  readonly personalColumns = signal<TaskListColumnViewModel[]>([]);
  readonly loadingTasks = signal(false);
  readonly loadingProjects = signal(false);
  readonly loadingTemplates = signal(false);
  readonly selectedProjectId = signal<number | null>(null);
  readonly hideCompleted = signal(true);
  readonly taskFilter = signal('');

  readonly incompleteTasks = computed(() => this.tasks().filter((t) => t.status !== 'Completed'));
  readonly completedTasks = computed(() => this.tasks().filter((t) => t.status === 'Completed'));
  readonly myTasksCount = computed(
    () => this.myTasks().filter((t) => t.status !== 'Completed').length,
  );

  readonly selectedProject = computed(
    () => this.projects().find((p) => p.id === this.selectedProjectId()) || null,
  );

  readonly visibleColumns = computed(() => {
    const projectId = this.selectedProjectId();
    let columns = this.defaultColumns;

    if (projectId) {
      columns = this.projectColumns().get(projectId) ?? this.defaultColumns;
    } else {
      columns = this.personalColumns().length > 0 ? this.personalColumns() : this.defaultColumns;
    }

    return [...columns]
      .filter((c) => {
        let isVisible = c.isVisible;

        // Force Project column to be visible on the "My Tasks" (Personal) view
        if (!projectId && c.columnKey === 'system:Project') {
          isVisible = true;
        }

        if (!isVisible) return false;

        // Hide Project column when viewing a specific project, as it's redundant
        if (projectId && c.columnKey === 'system:Project') return false;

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
    this.loadingTasks.set(true);
    this.taskService
      .getMyTasks()
      .pipe(finalize(() => this.loadingTasks.set(false)))
      .subscribe((tasks) => {
        this.myTasks.set(tasks);
        if (!this.selectedProjectId()) {
          this.tasks.set(tasks);
        }
      });
  }

  loadMyProjects(force = false) {
    if (!force && this.projects().length > 0) return;

    this.loadingProjects.set(true);
    this.projectService
      .getMyProjects()
      .pipe(finalize(() => this.loadingProjects.set(false)))
      .subscribe((projects) => {
        this.projects.set(projects);
      });
  }

  loadProject(id: number) {
    this.projectService.getProject(id).subscribe((updatedProject) => {
      this.projects.update((projects) => {
        const index = projects.findIndex((p) => p.id === id);
        if (index >= 0) {
          const newProjects = [...projects];
          newProjects[index] = updatedProject;
          return newProjects;
        }
        return [...projects, updatedProject];
      });
    });
  }

  loadProjectTasks(projectId: number) {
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
    return this.taskService.createTask(task).pipe(
      tap((newTask) => {
        this.addLocalTask(newTask);
        this.publishTaskUpsert(newTask);
        if (newTask.projectId) {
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
    const oldTask =
      this.tasks().find((t) => t.id === id) || this.myTasks().find((t) => t.id === id);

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
    );
  }

  private resolveUpdatedTask(
    oldTask: Task | undefined,
    taskPatch: Partial<Task>,
    serverTask: Task,
  ) {
    if (!oldTask) {
      return serverTask;
    }

    return {
      ...oldTask,
      ...serverTask,
      ...taskPatch,
      customFieldValues:
        taskPatch.customFieldValues ?? serverTask.customFieldValues ?? oldTask.customFieldValues,
      assignees: taskPatch.assignees ?? serverTask.assignees ?? oldTask.assignees,
      tags: taskPatch.tags ?? serverTask.tags ?? oldTask.tags,
    } satisfies Task;
  }

  completeTask(id: number) {
    return this.taskService.completeTask(id).pipe(
      tap((updatedTask) => {
        this.updateLocalTask(updatedTask);
        this.publishTaskUpsert(updatedTask);
        if (updatedTask.projectId) {
          this.updateProjectCount(updatedTask.projectId, -1, 1);
        }
      }),
    );
  }

  uncompleteTask(id: number) {
    return this.taskService.uncompleteTask(id).pipe(
      tap((updatedTask) => {
        this.updateLocalTask(updatedTask);
        this.publishTaskUpsert(updatedTask);
        if (updatedTask.projectId) {
          this.updateProjectCount(updatedTask.projectId, 1, -1);
        }
      }),
    );
  }

  deleteTask(id: number) {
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
  }

  private updateLocalTask(task: Task) {
    this.tasks.update((tasks) => tasks.map((t) => (t.id === task.id ? task : t)));
    this.myTasks.update((tasks) => tasks.map((t) => (t.id === task.id ? task : t)));
  }

  private removeLocalTask(id: number) {
    this.tasks.update((tasks) => tasks.filter((t) => t.id !== id));
    this.myTasks.update((tasks) => tasks.filter((t) => t.id !== id));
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
    this.tasks.update((tasks) => this.moveTaskLocally(tasks, taskId, newStatus, newIndex));
    this.myTasks.update((tasks) => this.moveTaskLocally(tasks, taskId, newStatus, newIndex));

    return this.updateTask(taskId, { status: newStatus as Task['status'] });
  }

  reorderTask(taskId: number, newIndex: number) {
    const task = this.tasks().find((t) => t.id === taskId);
    if (task) {
      this.tasks.update((tasks) => this.moveTaskLocally(tasks, taskId, task.status, newIndex));
    }

    const myTask = this.myTasks().find((t) => t.id === taskId);
    if (myTask) {
      this.myTasks.update((tasks) => this.moveTaskLocally(tasks, taskId, myTask.status, newIndex));
    }

    return of(void 0);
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
    const projectId = this.selectedProjectId();
    if (projectId) {
      this.loadProjectTasks(projectId);
    } else {
      this.loadMyTasks();
    }
  }

  private readonly filterCache = new Map<number | null, string>();

  selectProject(projectId: number | null) {
    // Save current filter for the previous context
    this.filterCache.set(this.selectedProjectId(), this.taskFilter());

    this.selectedProjectId.set(projectId);
    if (projectId) {
      void this.joinNewProjectGroup(projectId);
    }

    if (projectId) {
      this.loadProjectColumns(projectId);
      this.loadProjectCustomFields(projectId);
    } else {
      this.loadPersonalColumns();
      this.loadPersonalCustomFields();
    }

    // Restore or clear filter for the new context
    const cachedFilter = this.filterCache.get(projectId) || '';
    this.taskFilter.set(cachedFilter);

    // Clear current tasks to avoid stale data ghosting while loading the new project
    this.tasks.set([]);

    this.refreshCurrentTasks();
  }

  loadProjectColumns(projectId: number) {
    this.taskListColumnService.getColumns(projectId).subscribe((response) => {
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

  loadPersonalColumns() {
    this.taskListColumnService.getPersonalColumns().subscribe((response) => {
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
    return this.projectService.createProject(project).pipe(
      tap(() => {
        this.loadMyProjects(true);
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
    return this.projectService.updateProject(id, project).pipe(
      tap((updatedProject) => {
        this.projects.update((projects) => projects.map((p) => (p.id === id ? updatedProject : p)));
      }),
    );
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
  loadProjectCustomFields(projectId: number) {
    this.customFieldService.getProjectCustomFields(projectId).subscribe((fields) => {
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

  loadPersonalCustomFields() {
    this.customFieldService.getPersonalCustomFields().subscribe((fields) => {
      this.personalCustomFields.set(fields);
    });
  }

  reorderPersonalCustomFields(ids: number[]) {
    return this.customFieldService.reorderPersonalCustomFields(ids).pipe(
      tap(() => {
        const fields = this.personalCustomFields();
        const reordered = ids
          .map((id) => fields.find((f) => f.id === id))
          .filter((f): f is CustomFieldDefinition => !!f);
        this.personalCustomFields.set(reordered);
      }),
    );
  }

  createCustomField(request: CreateCustomFieldRequest) {
    return this.customFieldService.createCustomField(request).pipe(
      tap(() => {
        if (request.projectId) {
          this.loadProjectCustomFields(request.projectId);
          this.loadProjectColumns(request.projectId);
        } else {
          this.loadPersonalCustomFields();
          this.loadPersonalColumns();
        }
      }),
    );
  }

  updateCustomField(id: number, projectId: number | null, request: UpdateCustomFieldRequest) {
    return this.customFieldService.updateCustomField(id, request).pipe(
      tap(() => {
        if (projectId) {
          this.loadProjectCustomFields(projectId);
          this.loadProjectColumns(projectId);
        } else {
          this.loadPersonalCustomFields();
          this.loadPersonalColumns();
        }
      }),
    );
  }

  deleteCustomField(id: number, projectId: number | null) {
    return this.customFieldService.deleteCustomField(id).pipe(
      tap(() => {
        if (projectId) {
          this.loadProjectCustomFields(projectId);
          this.loadProjectColumns(projectId);
        } else {
          this.loadPersonalCustomFields();
          this.loadPersonalColumns();
        }
      }),
    );
  }

  addCustomFieldOption(fieldId: number, projectId: number | null, value: string) {
    return this.customFieldService.addOption(fieldId, value).pipe(
      tap(() => {
        if (projectId) {
          this.loadProjectCustomFields(projectId);
        } else {
          this.loadPersonalCustomFields();
        }
      }),
    );
  }

  deleteCustomFieldOption(optionId: number, projectId: number | null) {
    return this.customFieldService.deleteOption(optionId).pipe(
      tap(() => {
        if (projectId) {
          this.loadProjectCustomFields(projectId);
        } else {
          this.loadPersonalCustomFields();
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
    this.loadTemplates();
    this.refreshCurrentTasks();
  }

  async joinNewProjectGroup(projectId: number): Promise<void> {
    await this.signalRService.joinAllProjects([projectId]);
  }

  private buildDataEventCallbacks(): DataEventCallbacks {
    return {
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
    if (this.tasks().some((t) => t.id === task.id)) return;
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

  private handleRemoteProjectDeleted(projectId: number) {
    this.projects.update((projects) => projects.filter((p) => p.id !== projectId));
    if (this.selectedProjectId() === projectId) {
      this.selectProject(null);
    }
  }

  private async handleRemoteProjectAccessGranted(project: Project) {
    this.projects.update((projects) => {
      if (projects.some((p) => p.id === project.id)) return projects;
      return [...projects, project];
    });
    await this.signalRService.joinAllProjects([project.id]);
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

  private upsertLocalProject(project: Project) {
    this.projects.update((projects) => {
      const index = projects.findIndex((p) => p.id === project.id);
      if (index >= 0) {
        const updated = [...projects];
        updated[index] = project;
        return updated;
      }
      return [...projects, project];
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
