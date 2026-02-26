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
import { Router } from '@angular/router';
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
import { TaskFilterPanel } from '../../components/task-filter-panel/task-filter-panel';
import { TaskForm } from '../../components/task-form/task-form';
import { TaskListColumnSettingsModal } from '../../components/task-list-column-settings-modal/task-list-column-settings-modal';
import { TaskList } from '../../components/task-list/task-list';
import { TaskTrackerStore } from '../../services/store';
import { BoardCardField } from '../../viewmodels/board-config';
import { CreateCustomFieldRequest, UpdateCustomFieldRequest } from '../../viewmodels/custom-field';
import { Tag, Task, TaskAssignee } from '../../viewmodels/task';
import { TaskListColumnViewModel } from '../../viewmodels/task-list-column';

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
    TaskFilterPanel,
    TaskForm,
    TaskList,
    TaskListColumnSettingsModal,
  ],
  template: `
    <div class="flex h-full min-h-0 flex-1 flex-col overflow-hidden px-2 pt-2">
      <header class="mb-4 flex items-center justify-between">
        <div>
          <h1
            class="flex w-fit items-center gap-3 border-b-2 border-primary/50 pb-1 text-3xl font-black tracking-tight">
            My Tasks
          </h1>
          <p class="font-medium text-base-content/60">Manage your assigned tasks</p>
        </div>
        <div class="flex items-center gap-2 self-start">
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
      </header>

      <div class="mb-4">
        <div class="tabs-box tabs bg-base-300/50">
          <button
            class="tab text-xs font-bold uppercase transition-all"
            [class.tab-active]="viewTab() === 'list'"
            (click)="viewTab.set('list')">
            List
          </button>
          <button
            class="tab text-xs font-bold uppercase transition-all"
            [class.tab-active]="viewTab() === 'board'"
            (click)="viewTab.set('board')">
            Board
          </button>
        </div>
      </div>

      <app-task-filter-panel
        #filterPanel
        [taskFilter]="store.taskFilter()"
        [hideCompleted]="store.hideCompleted()"
        [assigneeOptions]="[]"
        [selectedAssigneeEmails]="emptyAssigneeEmails"
        (taskFilterChange)="store.taskFilter.set($event)"
        (hideCompletedChange)="store.hideCompleted.set($event)"
        (searchNavigationRequested)="onSearchKeyDown($event)" />

      <div class="flex h-full min-h-0 flex-1 flex-col overflow-hidden">
        <div
          class="flex h-full min-h-0 flex-1 flex-col overflow-hidden border border-base-300 bg-base-100 px-2 py-2 shadow-2xl shadow-base-300/50">
          <div class="relative flex-1 overflow-hidden bg-base-200/50">
            @switch (viewTab()) {
              @case ('list') {
                @if (store.loadingTasks()) {
                  <div class="flex h-full flex-col items-center justify-center gap-4 opacity-40">
                    <span class="loading loading-lg loading-spinner text-primary"></span>
                    <span class="text-[10px] font-black tracking-[0.2em] uppercase"
                      >Synchronizing Data</span
                    >
                  </div>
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
                    [assigneeOptions]="listAssigneeOptions()"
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
        </div>
      </div>
    </div>

    <app-modal
      [(visible)]="showTaskModal"
      [title]="editingTask() ? 'Edit Task' : 'Create New Task'"
      height="ExtraLarge"
      [width]="selectedSubTask() ? 'Full' : 'ExtraLarge'"
      [overflowVisible]="true">
      @if (showTaskModal()) {
        <div class="flex h-full max-h-full min-h-0 items-stretch gap-4 overflow-hidden">
          <div class="flex h-full min-h-0 min-w-0 flex-1 flex-col overflow-hidden">
            <app-task-form
              class="min-h-0 flex-1"
              [task]="editingTask()"
              [projectId]="
                creatingParentTaskId() ? parentTaskProjectId() : store.selectedProjectId()
              "
              [parentTaskId]="creatingParentTaskId()"
              (submitted)="onTaskFormSubmit($event)"
              (cancelled)="onCloseTaskModal()"
              (deleted)="onDeleteTask($event)"
              (subTaskClicked)="onEditTaskById($event)"
              (addSubTask)="onCreateSubTask($event)" />
          </div>
          @if (selectedSubTask()) {
            <div
              class="flex h-full min-h-0 w-full max-w-xl min-w-0 flex-col overflow-hidden border-l border-base-300 pl-4">
              <div
                class="mb-3 flex shrink-0 items-center justify-between rounded-lg border border-base-300/70 bg-base-200/30 px-3 py-2">
                <div class="min-w-0">
                  <p class="text-[10px] font-bold tracking-wider text-base-content/45 uppercase">
                    Sub-task Panel
                  </p>
                  <p class="truncate text-xs text-base-content/65">You are editing a sub-task</p>
                </div>
                <app-button
                  color="Ghost"
                  size="Small"
                  icon="west"
                  text="Back to Parent"
                  classes="border border-base-300 bg-base-100 hover:bg-base-200"
                  (click)="selectedSubTaskId.set(null)" />
              </div>
              <app-task-form
                class="min-h-0 flex-1"
                [task]="selectedSubTask()"
                [projectId]="selectedSubTaskProjectId()"
                (submitted)="onSubTaskFormSubmit($event)"
                (cancelled)="selectedSubTaskId.set(null)"
                (deleted)="onDeleteSubTask($event)" />
            </div>
          }
        </div>
      }
    </app-modal>

    <app-modal
      [(visible)]="showSettingsModal"
      title="Personal Task Settings"
      width="Large"
      height="Large"
      [overflowVisible]="false">
      @if (showSettingsModal()) {
        <div class="flex h-150 flex-col">
          <div class="sticky -top-4 z-10 -mx-4 bg-base-100 px-4 pt-4 pb-2">
            <div class="tabs-box tabs bg-base-300/50">
              <button
                class="tab text-xs font-bold uppercase transition-all"
                [class.tab-active]="settingsTab() === 'board'"
                (click)="settingsTab.set('board')">
                Board View
              </button>
              <button
                class="tab text-xs font-bold uppercase transition-all"
                [class.tab-active]="settingsTab() === 'columns'"
                (click)="settingsTab.set('columns')">
                Layout & Columns
              </button>
              <button
                class="tab text-xs font-bold uppercase transition-all"
                [class.tab-active]="settingsTab() === 'fields'"
                (click)="settingsTab.set('fields')">
                Custom Fields
              </button>
              <button
                class="tab text-xs font-bold uppercase transition-all"
                [class.tab-active]="settingsTab() === 'statuses'"
                (click)="settingsTab.set('statuses')">
                Statuses
              </button>
              <button
                class="tab text-xs font-bold uppercase transition-all"
                [class.tab-active]="settingsTab() === 'tags'"
                (click)="settingsTab.set('tags')">
                Tags
              </button>
            </div>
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
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Index implements OnInit {
  protected readonly store = inject(TaskTrackerStore);
  protected readonly router = inject(Router);
  private readonly toastService = inject(ToastService);

  protected readonly filterPanel = viewChild(TaskFilterPanel);
  protected readonly taskListComponent = viewChild(TaskList);

  protected readonly showTaskModal = signal(false);
  protected readonly showShortcutsModal = signal(false);
  protected readonly showSettingsModal = signal(false);
  protected readonly settingsTab = signal<'board' | 'columns' | 'fields' | 'statuses' | 'tags'>(
    'columns',
  );
  protected readonly viewTab = signal<'list' | 'board'>('list');
  protected readonly editingTask = signal<Task | null>(null);
  protected readonly selectedSubTaskId = signal<number | null>(null);
  protected readonly creatingParentTaskId = signal<number | null>(null);
  protected readonly tagError = signal<string | null>(null);
  protected readonly emptyAssigneeEmails = new Set<string>();

  constructor() {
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
  protected readonly selectedSubTask = computed(() => {
    const selectedSubTaskId = this.selectedSubTaskId();
    if (!selectedSubTaskId) {
      return null;
    }
    return this.store.tasks().find((task) => task.id === selectedSubTaskId) ?? null;
  });
  protected readonly selectedSubTaskProjectId = computed(
    () => this.selectedSubTask()?.projectId ?? null,
  );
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

  ngOnInit() {
    this.store.selectMyTasks();
  }

  protected onManageSettings() {
    this.store.loadPersonalColumns();
    this.store.loadMyTags();
    this.showSettingsModal.set(true);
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
    this.editingTask.set(null);
    this.selectedSubTaskId.set(null);
    this.creatingParentTaskId.set(null);
    this.showTaskModal.set(true);
  }

  protected onCreateSubTask(parentTaskId: number) {
    this.creatingParentTaskId.set(parentTaskId);
    this.selectedSubTaskId.set(null);
    this.editingTask.set(null);
    this.showTaskModal.set(true);
  }

  protected onEditTask(task: Task) {
    this.editingTask.set(task);
    this.selectedSubTaskId.set(null);
    this.creatingParentTaskId.set(null);
    this.showTaskModal.set(true);
  }

  protected onEditTaskById(taskId: number) {
    const parentTask = this.editingTask();
    if (!parentTask || parentTask.parentTaskId) {
      return;
    }
    const subTask = this.store.tasks().find((task) => task.id === taskId);
    if (!subTask || subTask.parentTaskId !== parentTask.id) {
      return;
    }
    this.selectedSubTaskId.set(subTask.id);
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

  protected onDeleteSubTask(task: Task) {
    if (confirm(`Are you sure you want to delete "${task.title}"?`)) {
      this.store.deleteTask(task.id).subscribe(() => {
        this.selectedSubTaskId.set(null);
        this.refreshEditingTask();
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

  protected onTaskReordered(event: { taskOrders: { taskId: number; orderIndex: number }[] }) {
    setTimeout(() => {
      this.store.reorderTasks(event.taskOrders).subscribe({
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

  protected onSubTaskFormSubmit(taskData: Partial<Task>) {
    const selectedSubTask = this.selectedSubTask();
    if (!selectedSubTask) {
      return;
    }
    this.store.updateTask(selectedSubTask.id, taskData).subscribe({
      next: (updatedTask) => {
        this.taskListComponent()?.updateTask(updatedTask);
        this.refreshEditingTask();
      },
      error: (err) => {
        const message = err.error?.error || 'Failed to save task. Please try again.';
        this.toastService.error('Save Failed', message);
      },
    });
  }

  protected onCloseTaskModal() {
    this.showTaskModal.set(false);
    this.selectedSubTaskId.set(null);
  }

  protected refreshEditingTask() {
    const editingTaskId = this.editingTask()?.id;
    if (!editingTaskId) {
      return;
    }
    const latestEditingTask = this.store.tasks().find((task) => task.id === editingTaskId) ?? null;
    this.editingTask.set(latestEditingTask);
  }
}
