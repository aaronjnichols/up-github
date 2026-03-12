import { CommonModule } from '@angular/common';
import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  Injector,
  OnInit,
  signal,
  viewChild,
} from '@angular/core';
import { Router } from '@angular/router';
import { Button } from 'app/components/button/button';
import { Modal } from 'app/components/modal/modal';
import { ToastService } from 'app/components/toast/toast.service';
import { isEditableElement } from 'app/utils/dom-utils';
import { forkJoin } from 'rxjs';
import { KeyboardShortcutsHelp } from '../../components/keyboard-shortcuts-help/keyboard-shortcuts-help';
import { TaskEditorShell } from '../../components/task-editor-shell/task-editor-shell';
import { TaskFilterPanel } from '../../components/task-filter-panel/task-filter-panel';
import { TaskForm } from '../../components/task-form/task-form';
import { TaskListColumnSettingsModal } from '../../components/task-list-column-settings-modal/task-list-column-settings-modal';
import { TaskList } from '../../components/task-list/task-list';
import { TaskSyncState } from '../../components/task-sync-state/task-sync-state';
import { TaskTrackerStore } from '../../services/store';
import { toAssigneeEmailKey } from '../../utils/assignee-email-key';
import { Task, TaskAssignee, TeamMember } from '../../viewmodels/task';
import { TaskListColumnViewModel } from '../../viewmodels/task-list-column';

@Component({
  selector: 'app-my-team-view',
  imports: [
    Button,
    CommonModule,
    KeyboardShortcutsHelp,
    Modal,
    TaskEditorShell,
    TaskFilterPanel,
    TaskForm,
    TaskList,
    TaskListColumnSettingsModal,
    TaskSyncState,
  ],
  template: `
    <div class="flex h-full min-h-0 flex-1 flex-col overflow-hidden px-2 pt-2">
      <header class="mb-4 flex flex-col gap-4 xl:flex-row xl:items-start xl:justify-between">
        <div>
          <h1
            class="flex w-fit items-center gap-3 border-b-2 border-primary/50 pb-1 text-3xl font-black tracking-tight">
            My Team
          </h1>
          <p class="font-medium text-base-content/60">Manage tasks assigned to your team members</p>
        </div>
        <div class="flex min-w-0 flex-wrap items-start justify-end gap-2 xl:flex-1">
          <app-task-filter-panel
            #filterPanel
            [compact]="true"
            [taskFilter]="store.myTeamTaskFilter()"
            [hideCompleted]="store.myTeamHideCompleted()"
            [assigneeOptions]="myTeamAssigneeOptions()"
            [selectedAssigneeEmails]="store.myTeamSelectedAssigneeEmails()"
            (taskFilterChange)="store.myTeamTaskFilter.set($event)"
            (hideCompletedChange)="store.myTeamHideCompleted.set($event)"
            (assigneeToggled)="store.toggleMyTeamAssigneeFilter($event)"
            (assigneeCleared)="store.clearMyTeamAssigneeFilter()"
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
              (click)="showSettingsModal.set(true)"
              title="My Team Settings" />
          </div>
        </div>
      </header>

      <div class="flex h-full min-h-0 flex-1 flex-col overflow-hidden">
        <div
          class="flex h-full min-h-0 flex-1 overflow-hidden border border-base-300 bg-base-100 px-2 py-2 shadow-2xl shadow-base-300/50">
          <app-task-editor-shell
            class="min-h-0 min-w-0 flex-1"
            [(visible)]="showTaskModal"
            [mobileTitle]="
              editingTask()
                ? editingTaskReadOnly()
                  ? 'View Task'
                  : 'Edit Task'
                : 'Create New Task'
            "
            mobileWidth="Large"
            (closed)="onCloseTaskModal()">
            <div taskEditorMain class="flex h-full min-h-0 min-w-0 flex-1 flex-col">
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
                  [assigneeOptions]="myTeamListAssigneeOptions()"
                  [projectAssigneeOptions]="myTeamProjectAssigneeOptions()"
                  [readOnlyTaskIds]="myTeamReadOnlyTaskIds()"
                  [enforceProjectAssigneeOptions]="true"
                  (toggleComplete)="onToggleTaskStatus($event)"
                  (assigneesChanged)="onListTaskAssigneesChanged($event)"
                  (edit)="onEditTask($event)"
                  (priorityChanged)="onListTaskPriorityChanged($event)"
                  (dueDateChanged)="onListTaskDueDateChanged($event)"
                  (statusChanged)="onListTaskStatusChanged($event)"
                  (addTask)="onCreateTask()"
                  (createSubTask)="onCreateSubTask($event)"
                  (refresh)="store.loadMyTeamTasks()" />
              }
            </div>

            <ng-template #taskEditor let-layout>
              @if (showTaskModal()) {
                <app-task-form
                  [class]="layout === 'desktop' ? 'h-full' : 'min-h-0 flex-1'"
                  [task]="editingTask()"
                  [projectId]="editingTask()?.projectId ?? parentTaskProjectId()"
                  [parentTaskId]="creatingParentTaskId()"
                  [readOnly]="editingTaskReadOnly()"
                  [stackedLayout]="layout === 'mobile'"
                  [defaultSidebarVisible]="layout === 'desktop' ? true : !creatingParentTaskId()"
                  [destinationSelectionRequired]="!editingTask()"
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
      title="My Team Task Settings"
      width="Large"
      height="Large"
      [overflowVisible]="false">
      @if (showSettingsModal()) {
        <div class="flex h-150 flex-col">
          <app-task-list-column-settings-modal
            [columns]="store.teamColumns()"
            (save)="onSaveColumns($event)"
            (resetRequested)="onResetColumns()"
            (closeRequested)="showSettingsModal.set(false)" />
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
export class MyTeamView implements OnInit {
  protected readonly injector = inject(Injector);
  protected readonly store = inject(TaskTrackerStore);
  protected readonly router = inject(Router);
  protected readonly toastService = inject(ToastService);

  protected readonly filterPanel = viewChild(TaskFilterPanel);
  protected readonly taskListComponent = viewChild(TaskList);

  protected readonly showSettingsModal = signal(false);
  protected readonly showShortcutsModal = signal(false);
  protected readonly showTaskModal = signal(false);
  protected readonly editingTask = signal<Task | null>(null);
  protected readonly creatingParentTaskId = signal<number | null>(null);
  protected readonly myTeamAssigneeOptions = computed(() => {
    const optionsByKey = new Map<string, TeamMember>();
    for (const member of this.store.teamMembers()) {
      optionsByKey.set(toAssigneeEmailKey(member.email), member);
    }
    for (const task of this.store.teamTasks()) {
      for (const assignee of task.assignees) {
        const key = toAssigneeEmailKey(assignee.user.email);
        if (!optionsByKey.has(key)) {
          optionsByKey.set(key, {
            email: assignee.user.email,
            id: assignee.user.id,
            name: assignee.user.displayName,
            role: 'Assignee',
            photoUrl: assignee.user.photoUrl,
          });
        }
      }
    }
    return Array.from(optionsByKey.values()).sort((a, b) => a.name.localeCompare(b.name));
  });
  protected readonly myTeamListAssigneeOptions = computed(() =>
    this.myTeamAssigneeOptions().map((member) => ({
      id: member.id,
      email: member.email,
      displayName: member.name,
      photoUrl: member.photoUrl,
    })),
  );
  protected readonly myTeamProjectAssigneeOptions = computed(() => {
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
  protected readonly teamMemberEmailKeys = computed(
    () => new Set(this.store.teamMembers().map((member) => toAssigneeEmailKey(member.email))),
  );
  protected readonly accessibleProjectIds = computed(
    () => new Set(this.store.projects().map((p) => p.id)),
  );
  protected readonly myTeamEditableTaskIds = computed(() => {
    const editableIds = new Set<number>();
    const teamMemberEmailKeys = this.teamMemberEmailKeys();
    const accessibleProjectIds = this.accessibleProjectIds();

    for (const task of this.store.teamTasks()) {
      if (!task.projectId || !accessibleProjectIds.has(task.projectId)) {
        continue;
      }
      const directlyAssignedToTeam = task.assignees.some((assignee) =>
        teamMemberEmailKeys.has(toAssigneeEmailKey(assignee.user.email)),
      );
      if (directlyAssignedToTeam) {
        editableIds.add(task.id);
      }
    }

    return editableIds;
  });
  protected readonly myTeamReadOnlyTaskIds = computed(
    () =>
      new Set(
        this.store
          .teamTasks()
          .filter((task) => !this.myTeamEditableTaskIds().has(task.id))
          .map((task) => task.id),
      ),
  );
  protected readonly editingTaskReadOnly = computed(() => {
    const task = this.editingTask();
    if (!task) {
      return false;
    }
    return this.myTeamReadOnlyTaskIds().has(task.id);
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
  protected readonly parentTaskProjectId = computed(() => {
    const parentTaskId = this.creatingParentTaskId();
    if (!parentTaskId) {
      return null;
    }
    const parentTask = this.store.teamTasks().find((task) => task.id === parentTaskId);
    return parentTask?.projectId ?? null;
  });

  protected readonly filteredTasks = computed(() => {
    let tasks = this.store.teamTasks();
    const filter = this.store.myTeamTaskFilter().toLowerCase().trim();

    if (filter) {
      tasks = tasks.filter(
        (t) =>
          t.title.toLowerCase().includes(filter) ||
          t.description?.toLowerCase().includes(filter) ||
          t.projectName?.toLowerCase().includes(filter) ||
          t.tags?.some((tag) => tag.name.toLowerCase().includes(filter)),
      );
    }

    if (this.store.myTeamHideCompleted()) {
      tasks = tasks.filter((t) => t.status !== 'Completed');
    }

    const selectedEmails = this.store.myTeamSelectedAssigneeEmails();
    if (selectedEmails.size > 0) {
      const selectedEmailKeys = new Set(
        Array.from(selectedEmails).map((email) => toAssigneeEmailKey(email)),
      );
      tasks = tasks.filter((t) =>
        t.assignees.some((a) => selectedEmailKeys.has(toAssigneeEmailKey(a.user.email))),
      );
    }

    return tasks;
  });

  constructor() {
    effect(() => {
      if (this.showTaskModal()) {
        this.store.projectSidebarCollapsed.set(true);
      }
    });

    effect((onCleanup) => {
      const loading = this.store.loadingTasks();
      const tasks = this.filteredTasks();

      if (loading || tasks.length === 0) {
        return;
      }

      const renderRef = afterNextRender(
        () => {
          if (!isEditableElement(document.activeElement)) {
            this.taskListComponent()?.focusFirstTask();
          }
        },
        { injector: this.injector },
      );

      onCleanup(() => renderRef.destroy());
    });

    effect(() => {
      if (this.store.hierarchyLoaded() && !this.store.hasTeamMembers()) {
        this.router.navigate(['/task-tracker']);
      }
    });
  }

  ngOnInit() {
    this.store.selectMyTeam();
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
      this.showSettingsModal.set(true);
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
    this.creatingParentTaskId.set(null);
    this.showTaskModal.set(true);
  }

  protected onCreateSubTask(parentTaskId: number) {
    if (!this.canEditTaskId(parentTaskId)) {
      return;
    }
    this.creatingParentTaskId.set(parentTaskId);
    this.editingTask.set(null);
    this.showTaskModal.set(true);
  }

  protected onEditTask(task: Task) {
    this.editingTask.set(this.hydrateTaskWithSubTasks(task));
    this.creatingParentTaskId.set(null);
    this.showTaskModal.set(true);
    setTimeout(() => {
      this.taskListComponent()?.focusTaskById(task.id);
    });
  }

  protected onEditTaskById(taskId: number) {
    const task = this.store.teamTasks().find((candidate) => candidate.id === taskId);
    if (!task) {
      return;
    }
    this.onEditTask(task);
  }

  protected onToggleTaskStatus(task: Task) {
    if (!this.canEditTask(task)) {
      return;
    }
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

  protected onListTaskStatusChanged(event: { taskId: number; newStatus: string }) {
    if (!this.canEditTaskId(event.taskId)) {
      return;
    }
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
    if (!this.canEditTaskId(event.taskId)) {
      return;
    }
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
    if (!this.canEditTaskId(event.taskId)) {
      return;
    }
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
    if (!this.canEditTaskId(event.taskId)) {
      return;
    }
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

  protected onDeleteTask(task: Task) {
    if (!this.canEditTask(task)) {
      return;
    }
    if (confirm(`Are you sure you want to delete "${task.title}"?`)) {
      this.store.deleteTask(task.id).subscribe(() => {
        this.onCloseTaskModal();
      });
    }
  }

  protected onTaskFormSubmit(taskData: Partial<Task>) {
    const editingTask = this.editingTask();
    if (editingTask && !this.canEditTask(editingTask)) {
      return;
    }
    const parentTaskId = this.creatingParentTaskId() || taskData.parentTaskId || undefined;
    const parentTask = parentTaskId
      ? this.store.teamTasks().find((task) => task.id === parentTaskId)
      : undefined;
    const projectId = parentTask
      ? (parentTask.projectId ?? undefined)
      : (taskData.projectId ?? undefined);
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
        this.completePendingSubTasks(editingTask, taskData);
        this.onCloseTaskModal();
      },
      error: (err) => {
        const message = err.error?.error || 'Failed to save task. Please try again.';
        this.toastService.error('Save Failed', message);
      },
    });
  }

  protected onSaveColumns(columns: TaskListColumnViewModel[]) {
    this.store.saveTeamColumns(columns).subscribe(() => {
      this.store.loadMyTeamTasks();
      this.showSettingsModal.set(false);
    });
  }

  protected onResetColumns() {
    this.store.resetTeamColumns().subscribe(() => {
      this.store.loadMyTeamTasks();
      this.showSettingsModal.set(false);
    });
  }

  protected onCloseTaskModal() {
    this.showTaskModal.set(false);
    this.editingTask.set(null);
    this.creatingParentTaskId.set(null);
  }

  private hydrateTaskWithSubTasks(task: Task): Task {
    if (task.parentTaskId) {
      return task;
    }
    const subTasks = this.store
      .teamTasks()
      .filter((candidate) => candidate.parentTaskId === task.id)
      .map((subTask) => ({
        id: subTask.id,
        title: subTask.title,
        status: subTask.status,
        priority: subTask.priority,
        dueDate: subTask.dueDate,
        assignees: subTask.assignees,
        completedAt: subTask.completedAt,
        orderIndex: subTask.orderIndex,
      }));
    return { ...task, subTasks };
  }

  private completePendingSubTasks(editingTask: Task | null, taskData: Partial<Task>) {
    if (!editingTask || editingTask.status === 'Completed' || taskData.status !== 'Completed') {
      return;
    }
    const incompleteSubTaskIds =
      editingTask.subTasks
        ?.filter((subTask) => !subTask.completedAt)
        .map((subTask) => subTask.id) ?? [];
    if (incompleteSubTaskIds.length === 0) {
      return;
    }
    forkJoin(incompleteSubTaskIds.map((subTaskId) => this.store.completeTask(subTaskId))).subscribe(
      {
        error: (err) => {
          const message = err.error?.error || 'Failed to update one or more sub-tasks';
          this.toastService.error('Update Failed', message);
        },
      },
    );
  }

  private canEditTaskId(taskId: number): boolean {
    return this.myTeamEditableTaskIds().has(taskId);
  }

  private canEditTask(task: Task): boolean {
    return this.canEditTaskId(task.id);
  }
}
