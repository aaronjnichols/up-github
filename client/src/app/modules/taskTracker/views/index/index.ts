import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  OnInit,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { isEditableElement } from 'app/utils/dom-utils';

import { Button } from 'app/components/button/button';
import { Modal } from 'app/components/modal/modal';
import { ToastService } from 'app/components/toast/toast.service';

import { BoardCardSettings } from '../../components/board-card-settings/board-card-settings';
import { CustomFieldManager } from '../../components/custom-field-manager/custom-field-manager';
import { KeyboardShortcutsHelp } from '../../components/keyboard-shortcuts-help/keyboard-shortcuts-help';
import { StatusManager } from '../../components/status-manager/status-manager';
import { TagManager } from '../../components/tag-manager/tag-manager';
import { TaskBoard } from '../../components/task-board/task-board';
import { TaskEditorShell } from '../../components/task-editor-shell/task-editor-shell';
import { TaskFilterPanel } from '../../components/task-filter-panel/task-filter-panel';
import { TaskEditorDraftStore } from '../../components/task-form/task-editor-draft-store';
import { TaskForm } from '../../components/task-form/task-form';
import { TaskListColumnSettingsModal } from '../../components/task-list-column-settings-modal/task-list-column-settings-modal';
import { TaskList } from '../../components/task-list/task-list';
import { TaskSyncState } from '../../components/task-sync-state/task-sync-state';
import {
  TaskTrackerTabOption,
  TaskTrackerTabs,
} from '../../components/task-tracker-tabs/task-tracker-tabs';
import { TaskTrackerStore } from '../../services/store';
import { BoardCardField } from '../../viewmodels/board-config';
import { CreateCustomFieldRequest, UpdateCustomFieldRequest } from '../../viewmodels/custom-field';
import { Tag, Task, TaskAssignee } from '../../viewmodels/task';
import { TaskListColumnViewModel } from '../../viewmodels/task-list-column';

type IndexSettingsTab = 'board' | 'columns' | 'fields' | 'statuses' | 'tags';
type IndexViewTab = 'list' | 'board';

const INDEX_VIEW_TABS = [
  { value: 'list', label: 'List' },
  { value: 'board', label: 'Board' },
] satisfies readonly TaskTrackerTabOption[];

const INDEX_SETTINGS_TABS = [
  { value: 'board', label: 'Board View' },
  { value: 'columns', label: 'Layout & Columns' },
  { value: 'fields', label: 'Custom Fields' },
  { value: 'statuses', label: 'Statuses' },
  { value: 'tags', label: 'Tags' },
] satisfies readonly TaskTrackerTabOption[];

@Component({
  selector: 'app-task-tracker-index',
  imports: [
    BoardCardSettings,
    Button,
    CommonModule,
    CustomFieldManager,
    KeyboardShortcutsHelp,
    Modal,
    StatusManager,
    TagManager,
    TaskBoard,
    TaskEditorShell,
    TaskFilterPanel,
    TaskForm,
    TaskList,
    TaskListColumnSettingsModal,
    TaskSyncState,
    TaskTrackerTabs,
  ],
  template: `
    <div class="flex h-full min-h-0 flex-1 flex-col overflow-hidden px-2 pt-2">
      <header class="mb-4 flex flex-col gap-4 xl:flex-row xl:items-start xl:justify-between">
        <div>
          <h1
            class="flex w-fit items-center gap-3 border-b-2 border-primary/50 pb-1 text-3xl font-black tracking-tight">
            My Tasks
          </h1>
          <p class="font-medium text-base-content/60">Manage your assigned tasks</p>
        </div>
        <div class="flex min-w-0 flex-wrap items-start justify-end gap-2 xl:flex-1">
          <app-task-filter-panel
            #filterPanel
            [compact]="true"
            [taskFilter]="store.taskFilter()"
            [hideCompleted]="store.hideCompleted()"
            [assigneeOptions]="[]"
            [selectedAssigneeEmails]="emptyAssigneeEmails"
            (taskFilterChange)="store.taskFilter.set($event)"
            (hideCompletedChange)="store.hideCompleted.set($event)"
            (searchNavigationRequested)="onSearchKeyDown($event)" />

          <div class="flex items-center gap-2">
            <app-button
              color="Ghost"
              shape="Circle"
              icon="keyboard"
              text=""
              classes="border border-base-300 bg-base-100 shadow-sm"
              (click)="showShortcutsModal.set(true)"
              title="Keyboard Shortcuts (?)" />
            <app-button
              color="Ghost"
              shape="Circle"
              icon="settings"
              text=""
              classes="border border-base-300 bg-base-100 shadow-sm"
              (click)="onManageSettings()"
              title="Personal Settings" />
          </div>
        </div>
      </header>

      <div class="mb-4">
        <app-task-tracker-tabs
          [tabs]="viewTabs"
          [activeTab]="viewTab()"
          (activeTabChange)="setViewTab($event)" />
      </div>

      <div class="flex h-full min-h-0 flex-1 flex-col overflow-hidden">
        <div
          class="flex h-full min-h-0 flex-1 overflow-hidden border border-base-300 bg-base-100 px-2 py-2 shadow-2xl shadow-base-300/50">
          <app-task-editor-shell
            class="min-h-0 min-w-0 flex-1"
            [(visible)]="showTaskModal"
            [mobileTitle]="editingTask() ? 'Edit Task' : 'Create New Task'"
            mobileHeight="ExtraLarge"
            mobileWidth="ExtraLarge"
            [mobileOverflowVisible]="true"
            (closed)="onCloseTaskModal()">
            <div taskEditorMain class="flex h-full min-h-0 min-w-0 flex-1 flex-col">
              @switch (viewTab()) {
                @case ('list') {
                  @if (store.loadingTasks()) {
                    <app-task-sync-state />
                  } @else {
                    <app-task-list
                      #taskList
                      [tasks]="filteredTasks()"
                      [isLoading]="store.loadingTasks()"
                      [personalSubTasksEnabled]="store.userSettings().subTasksEnabled"
                      [projectSubTasksEnabled]="projectSubTasksEnabled()"
                      [projectSubTaskAssigneesEnabled]="projectSubTaskAssigneesEnabled()"
                      [visibleColumns]="store.visibleColumns()"
                      [statusDefinitions]="store.currentStatuses()"
                      [projectStatuses]="store.projectStatuses()"
                      [assigneeOptions]="listAssigneeOptions()"
                      [projectAssigneeOptions]="projectAssigneeOptions()"
                      [enforceProjectAssigneeOptions]="true"
                      (toggleComplete)="onToggleTaskStatus($event)"
                      (assigneesChanged)="onListTaskAssigneesChanged($event)"
                      (edit)="onEditTask($event)"
                      (priorityChanged)="onListTaskPriorityChanged($event)"
                      (dueDateChanged)="onListTaskDueDateChanged($event)"
                      (statusChanged)="onListTaskStatusChanged($event)"
                      (addTask)="onCreateTask()"
                      (createSubTask)="onCreateSubTask($event)"
                      (refresh)="store.loadMyTasks()" />
                  }
                }
                @case ('board') {
                  <app-task-board
                    [tasks]="filteredTasks()"
                    [statusDefinitions]="store.currentStatuses()"
                    [visibleFields]="store.personalBoardCardFields()"
                    [personalSubTasksEnabled]="store.userSettings().subTasksEnabled"
                    [projectSubTasksEnabled]="projectSubTasksEnabled()"
                    [isLoading]="store.loadingTasks()"
                    (taskClicked)="onEditTask($event)"
                    (createSubTask)="onCreateSubTask($event)"
                    (taskStatusChanged)="onTaskStatusChanged($event)"
                    (taskReordered)="onTaskReordered($event)"
                    (addTask)="onCreateTask()" />
                }
              }
            </div>

            <ng-template #taskEditor let-layout>
              @if (showTaskModal()) {
                <app-task-form
                  [class]="layout === 'desktop' ? 'h-full' : 'min-h-0 flex-1'"
                  [task]="editingTask()"
                  [projectId]="
                    editingTask()?.projectId ??
                    (creatingParentTaskId() ? parentTaskProjectId() : store.selectedProjectId())
                  "
                  [parentTaskId]="creatingParentTaskId()"
                  [stackedLayout]="layout === 'mobile'"
                  [defaultSidebarVisible]="layout === 'desktop' ? true : !creatingParentTaskId()"
                  (submitted)="onTaskFormSubmit($event)"
                  (cancelled)="onCloseTaskModal()"
                  (deleted)="onDeleteTask($event)"
                  (subTaskClicked)="onEditTaskById($event)"
                  (parentTaskClicked)="onEditTaskById($event)"
                  (addSubTask)="onCreateSubTask($event)" />
              }
            </ng-template>
          </app-task-editor-shell>
        </div>
      </div>
    </div>

    <app-modal
      [(visible)]="showSettingsModal"
      title="Personal Task Settings"
      width="Large"
      height="Large"
      [overflowVisible]="false">
      @if (showSettingsModal()) {
        <div class="flex h-150 flex-col">
          <div class="sticky -top-4 z-10 -mx-4 bg-base-100 px-4 pt-4 pb-2">
            <app-task-tracker-tabs
              [tabs]="settingsTabs"
              [activeTab]="settingsTab()"
              (activeTabChange)="setSettingsTab($event)" />
          </div>

          <div class="flex-1">
            @switch (settingsTab()) {
              @case ('board') {
                <app-board-card-settings
                  [visibleFields]="store.personalBoardCardFields()"
                  [showPersonalSubTasksToggle]="true"
                  [personalSubTasksEnabled]="store.userSettings().subTasksEnabled"
                  [hideSubTasks]="store.userSettings().hideSubTasksInBoard"
                  (fieldsChanged)="onSaveBoardFields($event)"
                  (personalSubTasksEnabledChanged)="onPersonalSubTasksEnabledChanged($event)"
                  (hideSubTasksChanged)="onHideSubTasksChanged($event)" />
              }
              @case ('columns') {
                <app-task-list-column-settings-modal
                  [columns]="store.personalColumns()"
                  (save)="onSaveColumns($event)"
                  (resetRequested)="onResetColumns()"
                  (closeRequested)="showSettingsModal.set(false)" />
              }
              @case ('fields') {
                <app-custom-field-manager
                  [projectId]="null"
                  [fields]="store.personalCustomFields()"
                  [isAdmin]="true"
                  (fieldCreated)="onFieldCreated($event)"
                  (fieldUpdated)="onFieldUpdated($event.id, $event.field)"
                  (fieldDeleted)="onFieldDeleted($event)"
                  (fieldsReordered)="onFieldsReordered($event)"
                  (optionAdded)="onOptionAdded($event.fieldId, $event.value)"
                  (optionDeleted)="onOptionDeleted($event)" />
              }
              @case ('tags') {
                <app-tag-manager
                  [tags]="store.myTags()"
                  [projectId]="undefined"
                  [error]="tagError()"
                  (tagCreated)="onTagCreated($event)"
                  (tagUpdated)="onTagUpdated($event.id, $event.tag)"
                  (tagDeleted)="onTagDeleted($event)"
                  (formChanged)="tagError.set(null)" />
              }
              @case ('statuses') {
                <app-status-manager
                  [statuses]="store.currentStatuses()"
                  [isAdmin]="true"
                  (create)="onStatusCreated($event)"
                  (update)="onStatusUpdated($event)"
                  (delete)="onStatusDeleted($event)"
                  (reorder)="onStatusReordered($event)" />
              }
            }
          </div>
        </div>
      }
    </app-modal>

    <app-modal
      [(visible)]="showShortcutsModal"
      title="Keyboard Shortcuts"
      width="Medium"
      [overflowVisible]="false">
      <app-keyboard-shortcuts-help />
    </app-modal>
  `,
  host: {
    class: 'block h-full',
    '(document:keydown)': 'onGlobalKeyDown($event)',
  },
  providers: [TaskEditorDraftStore],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Index implements OnInit {
  protected readonly store = inject(TaskTrackerStore);
  protected readonly route = inject(ActivatedRoute);
  protected readonly router = inject(Router);
  protected readonly taskEditorDraftStore = inject(TaskEditorDraftStore);
  private readonly toastService = inject(ToastService);
  private invalidRouteTaskId: number | null = null;

  protected readonly filterPanel = viewChild(TaskFilterPanel);
  protected readonly taskListComponent = viewChild(TaskList);

  protected readonly showTaskModal = signal(false);
  protected readonly showShortcutsModal = signal(false);
  protected readonly showSettingsModal = signal(false);
  protected readonly settingsTab = signal<IndexSettingsTab>('columns');
  protected readonly viewTab = signal<IndexViewTab>('list');
  protected readonly editingTask = signal<Task | null>(null);
  protected readonly creatingParentTaskId = signal<number | null>(null);
  protected readonly routeTaskId = signal<number | null>(null);
  protected readonly tagError = signal<string | null>(null);
  protected readonly emptyAssigneeEmails = new Set<string>();
  protected readonly settingsTabs = INDEX_SETTINGS_TABS;
  protected readonly viewTabs = INDEX_VIEW_TABS;

  constructor() {
    effect(() => {
      if (this.showTaskModal()) {
        this.store.projectSidebarCollapsed.set(true);
      }
    });

    effect(() => {
      const loading = this.store.loadingTasks();

      if (!loading) {
        untracked(() => {
          const tasks = this.filteredTasks();
          if (tasks.length > 0) {
            setTimeout(() => {
              const activeElement = document.activeElement;
              const isTyping =
                activeElement instanceof HTMLInputElement ||
                activeElement instanceof HTMLTextAreaElement;

              if (!isTyping) {
                this.taskListComponent()?.focusFirstTask();
              }
            }, 500);
          }
        });
      }
    });

    effect(() => {
      const routeTaskId = this.routeTaskId();
      const tasks = this.store.tasks();
      const loadingTasks = this.store.loadingTasks();

      if (routeTaskId === null) {
        this.invalidRouteTaskId = null;
        if (this.showTaskModal() && !!this.editingTask()) {
          this.closeTaskModalState();
        }
        return;
      }

      const routeTask = tasks.find((task) => task.id === routeTaskId);
      if (routeTask) {
        this.invalidRouteTaskId = null;
        this.openTaskModal(routeTask);
        if (this.viewTab() === 'list') {
          setTimeout(() => {
            this.taskListComponent()?.focusTaskById(routeTask.id);
          });
        }
        return;
      }

      if (loadingTasks || this.invalidRouteTaskId === routeTaskId) {
        return;
      }

      this.invalidRouteTaskId = routeTaskId;
      this.toastService.error('Task Not Found', 'The requested task does not exist.');
      this.navigateToIndexRoute(true);
    });
  }

  protected readonly filteredTasks = computed(() => {
    let tasks = this.store.tasks();
    const filter = this.store.taskFilter().toLowerCase().trim();
    const view = this.viewTab();
    const hideSubTasks = this.store.userSettings().hideSubTasksInBoard;

    if (view === 'board' && hideSubTasks) {
      tasks = tasks.filter((t) => !t.parentTaskId);
    }

    if (filter) {
      tasks = tasks.filter(
        (t) =>
          t.title.toLowerCase().includes(filter) ||
          t.description?.toLowerCase().includes(filter) ||
          t.projectName?.toLowerCase().includes(filter) ||
          t.tags?.some((tag) => tag.name.toLowerCase().includes(filter)),
      );
    }

    return this.store.hideCompleted() ? tasks.filter((t) => t.status !== 'Completed') : tasks;
  });
  protected readonly parentTaskProjectId = computed(() => {
    const parentTaskId = this.creatingParentTaskId();
    if (!parentTaskId) {
      return null;
    }
    const parentTask = this.store.tasks().find((task) => task.id === parentTaskId);
    return parentTask?.projectId ?? null;
  });
  protected readonly projectSubTasksEnabled = computed(
    () => new Map(this.store.projects().map((project) => [project.id, project.subTasksEnabled])),
  );
  protected readonly projectSubTaskAssigneesEnabled = computed(
    () =>
      new Map(
        this.store.projects().map((project) => [project.id, project.subTaskAssigneesEnabled]),
      ),
  );
  protected readonly listAssigneeOptions = computed(() => {
    const assigneesByEmail = new Map<
      string,
      { id: string; email: string; displayName: string; photoUrl?: string }
    >();
    for (const task of this.store.tasks()) {
      for (const assignee of task.assignees) {
        const key = assignee.user.email.toLowerCase();
        if (!assigneesByEmail.has(key)) {
          assigneesByEmail.set(key, {
            id: assignee.user.id,
            email: assignee.user.email,
            displayName: assignee.user.displayName,
            photoUrl: assignee.user.photoUrl,
          });
        }
      }
    }
    return Array.from(assigneesByEmail.values()).sort((a, b) =>
      a.displayName.localeCompare(b.displayName),
    );
  });
  protected readonly projectAssigneeOptions = computed(() => {
    const projectAssigneeOptions = new Map<
      number,
      { id: string; email: string; displayName: string; photoUrl?: string }[]
    >();
    for (const project of this.store.projects()) {
      projectAssigneeOptions.set(
        project.id,
        project.members.map((member) => ({
          id: member.user.id,
          email: member.user.email,
          displayName: member.user.displayName,
          photoUrl: member.user.photoUrl,
        })),
      );
    }
    return projectAssigneeOptions;
  });

  ngOnInit() {
    this.store.selectMyTasks();
    this.route.paramMap.subscribe((params) => {
      this.routeTaskId.set(this.parseRouteId(params.get('taskId')));
    });
  }

  protected onManageSettings() {
    this.store.loadPersonalColumns();
    this.store.loadMyTags();
    this.showSettingsModal.set(true);
  }

  protected setSettingsTab(tab: string) {
    this.settingsTab.set(tab as IndexSettingsTab);
  }

  protected setViewTab(tab: string) {
    this.viewTab.set(tab as IndexViewTab);
  }

  protected onSaveColumns(columns: TaskListColumnViewModel[]) {
    this.store.savePersonalColumns(columns).subscribe(() => {
      this.store.loadMyTasks();
    });
  }

  protected onResetColumns() {
    this.store.resetPersonalColumns().subscribe(() => {
      this.store.loadMyTasks();
    });
  }

  protected onFieldCreated(request: CreateCustomFieldRequest) {
    this.store.createCustomField(request).subscribe();
  }

  protected onFieldUpdated(fieldId: number, request: UpdateCustomFieldRequest) {
    this.store.updateCustomField(fieldId, null, request).subscribe();
  }

  protected onFieldDeleted(fieldId: number) {
    if (
      confirm(
        'Are you sure you want to delete this custom field? This will remove it from all your personal tasks.',
      )
    ) {
      this.store.deleteCustomField(fieldId, null).subscribe();
    }
  }

  protected onOptionAdded(fieldId: number, value: string) {
    this.store.addCustomFieldOption(fieldId, null, value).subscribe();
  }

  protected onOptionDeleted(optionId: number) {
    this.store.deleteCustomFieldOption(optionId, null).subscribe();
  }

  protected onStatusCreated(request: { name: string; color: string }) {
    this.store
      .createStatus({
        projectId: undefined,
        name: request.name,
        color: request.color,
      })
      .subscribe();
  }

  protected onStatusUpdated(request: { id: number; name: string; color: string }) {
    this.store
      .updateStatus(request.id, null, {
        name: request.name,
        color: request.color,
      })
      .subscribe();
  }

  protected onStatusDeleted(statusId: number) {
    if (
      confirm(
        'Are you sure you want to delete this status? Tasks with this status should be moved first.',
      )
    ) {
      this.store.deleteStatus(statusId, null).subscribe();
    }
  }

  protected onStatusReordered(statusIds: number[]) {
    this.store.reorderStatuses(null, statusIds).subscribe();
  }

  protected onGlobalKeyDown(event: KeyboardEvent) {
    const isInput = isEditableElement(event.target);

    if (isInput && event.key !== 'Escape') {
      return;
    }

    if (event.key === 'Escape') {
      if (isInput) {
        (event.target as HTMLElement).blur();
      }
      this.showShortcutsModal.set(false);
      this.onCloseTaskModal();
      this.showSettingsModal.set(false);
      event.preventDefault();
    } else if (event.key === '?') {
      this.showShortcutsModal.set(!this.showShortcutsModal());
      event.preventDefault();
    } else if (event.key === '/') {
      this.filterPanel()?.focusSearchInput();
      event.preventDefault();
    } else if (event.key.toLowerCase() === 'q' && event.altKey) {
      this.onCreateTask();
      event.preventDefault();
    } else if (event.key.toLowerCase() === ',' && event.altKey) {
      this.onManageSettings();
      event.preventDefault();
    } else if (event.key.toLowerCase() === 'y' && event.altKey) {
      this.router.navigate(['/task-tracker']);
      event.preventDefault();
    }
  }

  protected onSearchKeyDown(event: KeyboardEvent) {
    if (event.key === 'ArrowDown' || event.key === 'Enter') {
      this.taskListComponent()?.focusFirstTask(true);
      event.preventDefault();
    }
  }

  protected onCreateTask() {
    this.taskEditorDraftStore.clear();
    this.editingTask.set(null);
    this.creatingParentTaskId.set(null);
    this.clearTaskRoute();
    this.showTaskModal.set(true);
  }

  protected onCreateSubTask(parentTaskId: number) {
    this.taskEditorDraftStore.clear();
    this.creatingParentTaskId.set(parentTaskId);
    this.editingTask.set(null);
    this.clearTaskRoute();
    this.showTaskModal.set(true);
  }

  protected onEditTask(task: Task) {
    this.navigateToTaskRoute(task.id);
  }

  protected onEditTaskById(taskId: number) {
    const task = this.store.tasks().find((candidate) => candidate.id === taskId);
    if (!task) {
      return;
    }
    this.onEditTask(task);
  }

  protected onToggleTaskStatus(task: Task) {
    const operation =
      task.status === 'Completed'
        ? this.store.uncompleteTask(task.id)
        : this.store.completeTask(task.id);

    operation.subscribe({
      next: (updatedTask) => {
        this.taskListComponent()?.updateTask(updatedTask);
        this.toastService.success(`Task status updated successfully`);
      },
      error: (err) => {
        const message = err.error?.error || 'Failed to update task status';
        this.toastService.error('Update Failed', message);
      },
    });
  }

  protected onDeleteTask(task: Task) {
    if (confirm(`Are you sure you want to delete "${task.title}"?`)) {
      this.store.deleteTask(task.id).subscribe(() => {
        this.onCloseTaskModal();
        this.editingTask.set(null);
      });
    }
  }

  protected onTaskFormSubmit(taskData: Partial<Task>) {
    const editingTask = this.editingTask();
    const parentTaskId = this.creatingParentTaskId() || taskData.parentTaskId || undefined;
    const parentTask = parentTaskId
      ? this.store.tasks().find((task) => task.id === parentTaskId)
      : undefined;
    const projectId = parentTask
      ? (parentTask.projectId ?? undefined)
      : (taskData.projectId ?? this.store.selectedProjectId() ?? undefined);
    const obs = editingTask
      ? this.store.updateTask(editingTask.id, taskData)
      : this.store.createTask({
          ...taskData,
          projectId,
          parentTaskId,
        });

    obs.subscribe({
      next: (updatedTask) => {
        if (editingTask) {
          this.taskListComponent()?.updateTask(updatedTask);
        }
        this.onCloseTaskModal();
        this.editingTask.set(null);
      },
      error: (err) => {
        const message = err.error?.error || 'Failed to save task. Please try again.';
        this.toastService.error('Save Failed', message);
      },
    });
  }

  protected onManageMyTags() {
    this.settingsTab.set('tags');
    this.onManageSettings();
  }

  protected onTagCreated(tag: Partial<Tag>) {
    this.tagError.set(null);
    this.store.createTag(tag).subscribe({
      error: () => this.tagError.set('Failed to create tag. Please try again.'),
    });
  }

  protected onTagUpdated(id: number, tag: Partial<Tag>) {
    this.store.updateTag(id, tag).subscribe();
  }

  protected onTagDeleted(tagId: number) {
    this.store.deleteTag(tagId).subscribe();
  }

  protected onTaskStatusChanged(event: { taskId: number; newStatus: string; newIndex: number }) {
    setTimeout(() => {
      this.store.updateTaskStatus(event.taskId, event.newStatus, event.newIndex).subscribe({
        next: () => this.toastService.success('Task status updated successfully'),
        error: (err) => {
          const message = err.error?.error || 'Failed to update task status';
          this.toastService.error('Update Failed', message);
        },
      });
    }, 0);
  }

  protected onListTaskStatusChanged(event: { taskId: number; newStatus: string }) {
    this.store.updateTask(event.taskId, { status: event.newStatus }).subscribe({
      next: (updatedTask) => {
        this.taskListComponent()?.updateTask(updatedTask);
        this.toastService.success('Task status updated successfully');
      },
      error: (err) => {
        const message = err.error?.error || 'Failed to update task status';
        this.toastService.error('Update Failed', message);
      },
    });
  }

  protected onListTaskPriorityChanged(event: { taskId: number; newPriority: Task['priority'] }) {
    this.store.updateTask(event.taskId, { priority: event.newPriority }).subscribe({
      next: (updatedTask) => {
        this.taskListComponent()?.updateTask(updatedTask);
        this.toastService.success('Task priority updated successfully');
      },
      error: (err) => {
        const message = err.error?.error || 'Failed to update task priority';
        this.toastService.error('Update Failed', message);
      },
    });
  }

  protected onListTaskDueDateChanged(event: { taskId: number; dueDate: string | null }): void {
    this.store.updateTask(event.taskId, { dueDate: event.dueDate }).subscribe({
      next: (updatedTask) => {
        this.taskListComponent()?.updateTask(updatedTask);
        this.toastService.success('Task due date updated successfully');
      },
      error: (err) => {
        const message = err.error?.error || 'Failed to update task due date';
        this.toastService.error('Update Failed', message);
      },
    });
  }

  protected onListTaskAssigneesChanged(event: { taskId: number; assignees: TaskAssignee[] }) {
    this.store.updateTask(event.taskId, { assignees: event.assignees }).subscribe({
      next: (updatedTask) => {
        this.taskListComponent()?.updateTask(updatedTask);
        this.toastService.success('Task assignees updated successfully');
      },
      error: (err) => {
        const message = err.error?.error || 'Failed to update task assignees';
        this.toastService.error('Update Failed', message);
      },
    });
  }

  protected onTaskReordered(event: {
    taskOrders: { taskId: number; orderIndex: number }[];
    movedTaskId: number;
  }) {
    setTimeout(() => {
      this.store.reorderTasks(event.taskOrders, event.movedTaskId).subscribe({
        next: () => this.toastService.success('Tasks reordered successfully'),
        error: (err) => {
          const message = err.error?.error || 'Failed to reorder tasks';
          this.toastService.error('Reorder Failed', message);
        },
      });
    }, 0);
  }

  protected onSaveBoardFields(fields: BoardCardField[]) {
    this.store.saveBoardCardConfig(null, fields).subscribe();
  }

  protected onHideSubTasksChanged(hideSubTasksInBoard: boolean) {
    this.store.updateUserSettings({ hideSubTasksInBoard }).subscribe();
  }

  protected onPersonalSubTasksEnabledChanged(subTasksEnabled: boolean) {
    this.store.updateUserSettings({ subTasksEnabled }).subscribe();
  }

  protected onCloseTaskModal() {
    const hasTaskRoute = this.routeTaskId() !== null;
    this.closeTaskModalState();
    if (hasTaskRoute) {
      this.routeTaskId.set(null);
      this.navigateToIndexRoute();
    }
  }

  protected onFieldsReordered(fieldIds: number[]) {
    this.store.reorderPersonalCustomFields(fieldIds).subscribe();
  }

  protected refreshEditingTask() {
    const editingTaskId = this.editingTask()?.id;
    if (!editingTaskId) {
      return;
    }
    const latestEditingTask = this.store.tasks().find((task) => task.id === editingTaskId) ?? null;
    this.editingTask.set(latestEditingTask);
  }

  private openTaskModal(task: Task) {
    if (this.editingTask()?.id === task.id && this.showTaskModal()) {
      return;
    }
    this.taskEditorDraftStore.clear();
    this.editingTask.set(task);
    this.creatingParentTaskId.set(null);
    this.showTaskModal.set(true);
  }

  private closeTaskModalState() {
    this.taskEditorDraftStore.clear();
    this.showTaskModal.set(false);
    this.editingTask.set(null);
    this.creatingParentTaskId.set(null);
  }

  private clearTaskRoute() {
    if (this.routeTaskId() === null) {
      return;
    }
    this.routeTaskId.set(null);
    this.navigateToIndexRoute();
  }

  private navigateToTaskRoute(taskId: number, replaceUrl = false) {
    void this.router.navigate(['/task-tracker', 'tasks', taskId], { replaceUrl });
  }

  private navigateToIndexRoute(replaceUrl = false) {
    void this.router.navigate(['/task-tracker'], { replaceUrl });
  }

  private parseRouteId(value: string | null): number | null {
    if (!value) {
      return null;
    }
    const parsed = Number(value);
    return Number.isInteger(parsed) && parsed > 0 ? parsed : null;
  }
}
