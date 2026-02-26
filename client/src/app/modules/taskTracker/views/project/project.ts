import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  effect,
  inject,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { isEditableElement } from 'app/utils/dom-utils';

import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { Modal } from 'app/components/modal/modal';
import { CurrentUserService } from 'app/services/current-user/current-user-service';

import { ToastService } from 'app/components/toast/toast.service';
import { MemberPicker } from 'app/components/user/member-picker/member-picker';
import { BoardCardSettings } from '../../components/board-card-settings/board-card-settings';
import { CustomFieldManager } from '../../components/custom-field-manager/custom-field-manager';
import { KeyboardShortcutsHelp } from '../../components/keyboard-shortcuts-help/keyboard-shortcuts-help';
import { ProjectForm } from '../../components/project-form/project-form';
import { StatusManager } from '../../components/status-manager/status-manager';
import { TagManager } from '../../components/tag-manager/tag-manager';
import { TaskBoard } from '../../components/task-board/task-board';
import { TaskFilterPanel } from '../../components/task-filter-panel/task-filter-panel';
import { TaskForm } from '../../components/task-form/task-form';
import { TaskListColumnSettingsModal } from '../../components/task-list-column-settings-modal/task-list-column-settings-modal';
import { TaskList } from '../../components/task-list/task-list';
import { TaskTrackerStore } from '../../services/store';
import { toAssigneeEmailKey } from '../../utils/assignee-email-key';
import { BoardCardField, DEFAULT_BOARD_CARD_FIELDS } from '../../viewmodels/board-config';
import { CreateCustomFieldRequest, UpdateCustomFieldRequest } from '../../viewmodels/custom-field';
import { Project, Tag, Task, TaskAssignee } from '../../viewmodels/task';
import { TaskListColumnViewModel } from '../../viewmodels/task-list-column';

@Component({
  selector: 'app-project-view',
  imports: [
    BoardCardSettings,
    Button,
    CommonModule,
    CustomFieldManager,
    FormsModule,
    Icon,
    KeyboardShortcutsHelp,
    MemberPicker,
    Modal,
    ProjectForm,
    StatusManager,
    TagManager,
    TaskBoard,
    TaskFilterPanel,
    TaskForm,
    TaskList,
    TaskListColumnSettingsModal,
  ],
  template: `
    <div class="flex h-full min-h-0 flex-1 flex-col overflow-hidden px-2">
      <header class="mb-4 flex items-center justify-between">
        <div>
          <div class="flex items-center gap-3">
            <h1
              class="flex w-fit items-center gap-3 border-b-2 border-primary/50 pb-1 text-3xl font-black tracking-tight">
              {{ project()?.name || 'Loading...' }}
            </h1>
          </div>
          <p class="font-medium text-base-content/60">
            {{ project()?.description || 'Manage your project tasks' }}
          </p>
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
            title="Project Settings" />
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
        [assigneeOptions]="projectMemberFilterOptions()"
        [selectedAssigneeEmails]="selectedAssigneeEmails()"
        [subTasksToggleVisible]="viewTab() === 'board' && currentProjectSubTasksEnabled()"
        [showSubTasks]="effectiveShowSubTasksOnBoard()"
        (taskFilterChange)="store.taskFilter.set($event)"
        (hideCompletedChange)="store.hideCompleted.set($event)"
        (assigneeToggled)="toggleAssigneeFilter($event)"
        (assigneeCleared)="clearAssigneeFilter()"
        (searchNavigationRequested)="onSearchKeyDown($event)"
        (showSubTasksChange)="showSubTasksOnBoard.set($event)" />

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
                    [tasks]="tasks()"
                    [isLoading]="store.loadingTasks()"
                    [personalSubTasksEnabled]="store.userSettings().subTasksEnabled"
                    [projectSubTasksEnabled]="projectSubTasksEnabled()"
                    [projectSubTaskAssigneesEnabled]="projectSubTaskAssigneesEnabled()"
                    [visibleColumns]="store.visibleColumns()"
                    [statusDefinitions]="store.currentStatuses()"
                    [assigneeOptions]="projectAssigneeOptions()"
                    (toggleComplete)="onToggleTaskStatus($event)"
                    (assigneesChanged)="onListTaskAssigneesChanged($event)"
                    (edit)="onEditTask($event)"
                    (priorityChanged)="onListTaskPriorityChanged($event)"
                    (dueDateChanged)="onListTaskDueDateChanged($event)"
                    (statusChanged)="onListTaskStatusChanged($event)"
                    (taskReordered)="onTaskReordered($event)"
                    (addTask)="onCreateTask()"
                    (createSubTask)="onCreateSubTask($event)"
                    (refresh)="store.loadProjectTasks(projectId()!)" />
                }
              }
              @case ('board') {
                <app-task-board
                  [tasks]="tasks()"
                  [statusDefinitions]="store.currentStatuses()"
                  [visibleFields]="boardCardFields()"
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

        <!-- Settings Modal -->
        <app-modal
          [(visible)]="showSettingsModal"
          title="Project Settings"
          width="ExtraLarge"
          height="ExtraLarge"
          [overflowVisible]="true"
          (closed)="settingsTab.set('details')">
          @if (showSettingsModal()) {
            <div class="flex h-full min-h-0 flex-col overflow-hidden">
              <div class="sticky -top-4 z-10 -mx-4 bg-base-100 px-4 pt-4 pb-2">
                <div class="tabs-box tabs bg-base-300/50">
                  <button
                    class="tab text-xs font-bold uppercase transition-all"
                    [class.tab-active]="settingsTab() === 'details'"
                    (click)="settingsTab.set('details')">
                    General
                  </button>
                  <button
                    class="tab text-xs font-bold uppercase transition-all"
                    [class.tab-active]="settingsTab() === 'columns'"
                    (click)="settingsTab.set('columns')">
                    Layout & Columns
                  </button>
                  @if (isAdmin()) {
                    <button
                      class="tab text-xs font-bold uppercase transition-all"
                      [class.tab-active]="settingsTab() === 'team'"
                      (click)="settingsTab.set('team')">
                      Team members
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
                    <button
                      class="tab text-xs font-bold uppercase transition-all"
                      [class.tab-active]="settingsTab() === 'board'"
                      (click)="settingsTab.set('board')">
                      Board
                    </button>
                  }
                </div>
              </div>

              <div class="min-h-0 flex-1 overflow-y-auto px-2 py-4">
                @switch (settingsTab()) {
                  @case ('details') {
                    <div class="space-y-4">
                      <div>
                        <p class="text-xs text-base-content/50">
                          Project name, description, and template options.
                        </p>
                      </div>
                      <div
                        class="grid grid-cols-1 gap-6 xl:grid-cols-[minmax(0,1.6fr)_minmax(0,1fr)]">
                        <app-project-form
                          [project]="project()!"
                          (submitted)="onProjectFormSubmit($event)"
                          (cancelled)="showSettingsModal.set(false)"
                          (deleted)="onDeleteProject()" />

                        <div
                          class="h-fit rounded-xl border border-base-300 bg-base-200/50 p-6 xl:sticky xl:top-4 xl:pt-11">
                          <h3
                            class="mb-2 text-sm font-bold tracking-wider text-base-content/50 uppercase">
                            Project Templates
                          </h3>
                          <p class="mb-6 text-sm text-base-content/70">
                            Create a template from this project to quickly set up similar projects
                            in the future. This will capture custom fields, tags, and column
                            layouts.
                          </p>
                          <app-button
                            color="Default"
                            size="Small"
                            text="Save as Template"
                            icon="auto_awesome"
                            classes="btn-outline"
                            (click)="onSaveAsTemplateFromSettings()" />
                        </div>
                      </div>
                    </div>
                  }
                  @case ('columns') {
                    <div class="space-y-4">
                      <div>
                        <p class="text-xs text-base-content/50">
                          Customize which fields are visible in the list view.
                        </p>
                      </div>
                      <app-task-list-column-settings-modal
                        [columns]="columnConfig()"
                        (save)="onSaveColumns($event)"
                        (resetRequested)="onResetColumns()"
                        (closeRequested)="showSettingsModal.set(false)" />
                    </div>
                  }
                  @case ('team') {
                    <div class="space-y-4">
                      <div>
                        <p class="text-xs text-base-content/50">
                          Manage who has access to this project and their roles.
                        </p>
                      </div>
                      <app-member-picker
                        [members]="projectMembers()"
                        [showRoleSelector]="true"
                        [currentUserEmail]="currentUserEmail()"
                        (memberAdded)="onMemberAdded($event)"
                        (memberRemoved)="onMemberRemoved($event)"
                        (roleUpdated)="onRoleChanged($event.email, $event.role)" />
                    </div>
                  }
                  @case ('fields') {
                    <div class="space-y-4">
                      <div>
                        <p class="text-xs text-base-content/50">
                          Define additional fields to track on tasks in this project.
                        </p>
                      </div>
                      <app-custom-field-manager
                        [projectId]="projectId()!"
                        [fields]="projectCustomFields()"
                        [isAdmin]="isAdmin()"
                        (fieldCreated)="onFieldCreated($event)"
                        (fieldUpdated)="onFieldUpdated($event.id, $event.field)"
                        (fieldDeleted)="onFieldDeleted($event)"
                        (optionAdded)="onOptionAdded($event.fieldId, $event.value)"
                        (optionDeleted)="onOptionDeleted($event)" />
                    </div>
                  }
                  @case ('tags') {
                    <div class="space-y-4">
                      <div>
                        <p class="text-xs text-base-content/50">
                          Create and manage tags for organizing tasks.
                        </p>
                      </div>
                      <app-tag-manager
                        [tags]="project()?.tags ?? []"
                        [projectId]="projectId() ?? undefined"
                        [error]="tagError()"
                        (tagCreated)="onTagCreated($event)"
                        (tagUpdated)="onTagUpdated($event.id, $event.tag)"
                        (tagDeleted)="onTagDeleted($event)"
                        (formChanged)="tagError.set(null)" />
                    </div>
                  }
                  @case ('board') {
                    <div class="space-y-4">
                      <div>
                        <p class="text-xs text-base-content/50">
                          Configure card appearance and board behavior.
                        </p>
                      </div>
                      <app-board-card-settings
                        [visibleFields]="boardCardFields()"
                        [hideSubTasks]="store.userSettings().hideSubTasksInBoard"
                        (fieldsChanged)="onSaveBoardFields($event)"
                        (hideSubTasksChanged)="onHideSubTasksChanged($event)" />
                    </div>
                  }
                  @case ('statuses') {
                    <div class="space-y-4">
                      <div>
                        <p class="text-xs text-base-content/50">
                          Define workflow statuses and their display order.
                        </p>
                      </div>
                      <app-status-manager
                        [statuses]="store.currentStatuses()"
                        [isAdmin]="isAdmin()"
                        (create)="onStatusCreated($event)"
                        (update)="onStatusUpdated($event)"
                        (delete)="onStatusDeleted($event)"
                        (reorder)="onStatusReordered($event)" />
                    </div>
                  }
                }
              </div>
            </div>
          }
        </app-modal>

        <!-- Task Modal -->
        <app-modal
          [(visible)]="showTaskModal"
          [title]="editingTask() ? 'Edit Task' : 'New Task'"
          [overflowVisible]="true"
          height="ExtraLarge"
          [width]="isSubTaskPanelOpen() ? 'Full' : 'ExtraLarge'">
          @if (showTaskModal()) {
            <div class="flex h-full max-h-full min-h-0 items-stretch gap-4 overflow-hidden">
              <div class="flex h-full min-h-0 min-w-0 flex-1 flex-col overflow-hidden">
                <app-task-form
                  class="min-h-0 flex-1"
                  [task]="editingTask()"
                  [projectId]="projectId()"
                  [parentTaskId]="creatingParentTaskId()"
                  (submitted)="onTaskFormSubmit($event)"
                  (cancelled)="onCloseTaskModal()"
                  (deleted)="onDeleteTask($event)"
                  (subTaskClicked)="onEditTaskById($event)"
                  (addSubTask)="onAddSubTaskFromEditModal($event)" />
              </div>
              @if (isSubTaskPanelOpen()) {
                <div
                  class="flex h-full min-h-0 w-full max-w-xl min-w-0 flex-col overflow-hidden border-l border-base-300 pl-4">
                  <div
                    class="mb-3 flex shrink-0 items-center justify-between rounded-lg border border-base-300/70 bg-base-200/30 px-3 py-2">
                    <div class="min-w-0">
                      <p
                        class="text-[10px] font-bold tracking-wider text-base-content/45 uppercase">
                        Sub-task Panel
                      </p>
                      <p class="truncate text-xs text-base-content/65">
                        {{ selectedSubTask() ? 'You are editing a sub-task' : 'Create a sub-task' }}
                      </p>
                    </div>
                    <app-button
                      color="Ghost"
                      size="Small"
                      icon="west"
                      text="Back to Parent"
                      classes="border border-base-300 bg-base-100 hover:bg-base-200"
                      (click)="onCloseSubTaskPanel()" />
                  </div>
                  <app-task-form
                    class="min-h-0 flex-1"
                    [task]="selectedSubTask()"
                    [projectId]="subTaskPanelProjectId()"
                    [parentTaskId]="subTaskPanelParentTaskId()"
                    (submitted)="onSubTaskFormSubmit($event)"
                    (cancelled)="onCloseSubTaskPanel()"
                    (deleted)="onDeleteSubTask($event)" />
                </div>
              }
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

        <app-modal [(visible)]="showSaveTemplateModal" title="Save as Template" width="Large">
          @if (showSaveTemplateModal()) {
            <div class="space-y-6">
              @if (saveTemplateError()) {
                <div class="alert alert-error shadow-lg">
                  <app-icon iconCode="error" />
                  <span>{{ saveTemplateError() }}</span>
                </div>
              }

              <div class="grid grid-cols-1 gap-6 md:grid-cols-2">
                <div class="form-control">
                  <label class="label" for="tpl-name">
                    <span class="label-text font-bold">Template Name</span>
                  </label>
                  <input
                    id="tpl-name"
                    type="text"
                    [ngModel]="templateName()"
                    (ngModelChange)="templateName.set($event)"
                    class="input-bordered input w-full"
                    placeholder="Enter template name..." />
                </div>
                <div class="form-control">
                  <label class="label" for="tpl-desc">
                    <span class="label-text font-bold">Description (Optional)</span>
                  </label>
                  <input
                    id="tpl-desc"
                    type="text"
                    [ngModel]="templateDescription()"
                    (ngModelChange)="templateDescription.set($event)"
                    class="input-bordered input w-full"
                    placeholder="What is this template for?" />
                </div>
              </div>

              <div>
                <div class="mb-2 flex items-center justify-between">
                  <h3 class="text-sm font-bold tracking-wider text-base-content/50 uppercase">
                    Select Tasks to Include
                  </h3>
                  <div class="flex gap-2">
                    <button class="btn btn-ghost btn-xs" (click)="toggleAllTasks(true)">
                      Select All
                    </button>
                    <button class="btn btn-ghost btn-xs" (click)="toggleAllTasks(false)">
                      Deselect All
                    </button>
                  </div>
                </div>

                <div class="max-h-75 overflow-y-auto rounded-xl border border-base-300 bg-base-100">
                  <table class="table w-full table-sm">
                    <thead>
                      <tr>
                        <th class="w-10"></th>
                        <th>Task Title</th>
                        <th>Status</th>
                        <th>Priority</th>
                      </tr>
                    </thead>
                    <tbody>
                      @for (task of projectTasks(); track task.id) {
                        <tr
                          class="cursor-pointer hover:bg-base-200/50"
                          (click)="toggleTaskSelection(task.id)">
                          <td>
                            <input
                              type="checkbox"
                              class="checkbox checkbox-sm checkbox-primary"
                              [checked]="selectedTaskIds().has(task.id)"
                              (change)="toggleTaskSelection(task.id)"
                              (click)="$event.stopPropagation()" />
                          </td>
                          <td class="font-medium">{{ task.title }}</td>
                          <td>
                            <div
                              class="badge badge-outline badge-sm text-[10px] font-bold uppercase"
                              [class.badge-success]="task.status === 'Completed'"
                              [class.badge-info]="task.status === 'In Progress'"
                              [class.badge-ghost]="task.status === 'To Do'">
                              {{ task.status }}
                            </div>
                          </td>
                          <td>
                            <div class="flex items-center gap-1">
                              <app-icon
                                iconCode="flag"
                                class="text-xs"
                                [class.text-error]="task.priority === 'High'"
                                [class.text-warning]="task.priority === 'Medium'"
                                [class.text-info]="task.priority === 'Low'" />
                              <span class="text-xs">{{ task.priority }}</span>
                            </div>
                          </td>
                        </tr>
                      }
                    </tbody>
                  </table>
                </div>
              </div>

              <div class="modal-action">
                <button class="btn btn-ghost" (click)="showSaveTemplateModal.set(false)">
                  Cancel
                </button>
                <button
                  class="btn btn-primary"
                  [disabled]="!templateName()"
                  (click)="confirmSaveAsTemplate()">
                  <app-icon iconCode="auto_awesome" class="mr-1" />
                  Create Template
                </button>
              </div>
            </div>
          }
        </app-modal>
      </div>
    </div>
  `,
  host: {
    class: 'block h-full pt-2',
    '(document:keydown)': 'onGlobalKeyDown($event)',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectView implements OnInit {
  protected readonly store = inject(TaskTrackerStore);
  protected readonly route = inject(ActivatedRoute);
  protected readonly router = inject(Router);
  protected readonly toastService = inject(ToastService);
  protected readonly currentUserService = inject(CurrentUserService);

  protected readonly filterPanel = viewChild(TaskFilterPanel);
  protected readonly taskListComponent = viewChild(TaskList);

  protected readonly projectId = signal<number | null>(null);
  protected readonly showTaskModal = signal(false);
  protected readonly showShortcutsModal = signal(false);
  protected readonly showSettingsModal = signal(false);
  protected readonly settingsTab = signal<
    'board' | 'columns' | 'details' | 'fields' | 'statuses' | 'tags' | 'team'
  >('details');
  protected readonly viewTab = signal<'list' | 'board'>('list');
  protected readonly editingTask = signal<Task | null>(null);
  protected readonly selectedSubTaskId = signal<number | null>(null);
  protected readonly creatingSubTaskInPanel = signal(false);
  protected readonly creatingParentTaskId = signal<number | null>(null);
  protected readonly tagError = signal<string | null>(null);
  protected readonly showSaveTemplateModal = signal(false);
  protected readonly templateName = signal('');
  protected readonly templateDescription = signal('');
  protected readonly selectedAssigneeEmails = signal<Set<string>>(new Set());
  protected readonly selectedTaskIds = signal<Set<number>>(new Set());
  protected readonly saveTemplateError = signal<string | null>(null);
  protected readonly currentUserEmail = signal<string | null>(null);
  protected readonly showSubTasksOnBoard = signal<boolean | null>(null);
  protected readonly effectiveShowSubTasksOnBoard = computed(
    () => this.showSubTasksOnBoard() ?? !this.store.userSettings().hideSubTasksInBoard,
  );

  protected readonly project = computed(
    () => this.store.projects().find((p) => p.id === this.projectId()) || null,
  );

  protected readonly projectCustomFields = computed(() => {
    const id = this.projectId();
    if (!id) return [];
    return this.store.projectCustomFields().get(id) ?? [];
  });

  protected readonly isAdmin = computed(() => this.project()?.currentUserRole === 'Admin');

  protected readonly projectTasks = computed(() =>
    this.store.tasks().filter((t) => t.projectId === this.projectId()),
  );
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
  protected readonly isSubTaskPanelOpen = computed(
    () => !!this.selectedSubTask() || this.creatingSubTaskInPanel(),
  );
  protected readonly subTaskPanelProjectId = computed(
    () => this.selectedSubTaskProjectId() ?? this.editingTask()?.projectId ?? this.projectId(),
  );
  protected readonly subTaskPanelParentTaskId = computed(() => {
    if (this.selectedSubTask()) {
      return this.selectedSubTask()?.parentTaskId ?? null;
    }
    if (this.creatingSubTaskInPanel()) {
      return this.editingTask()?.id ?? null;
    }
    return null;
  });

  protected readonly tasks = computed(() => {
    let tasks = this.store.tasks().filter((t) => t.projectId === this.projectId());
    const filter = this.store.taskFilter().toLowerCase().trim();
    const view = this.viewTab();

    if (view === 'board' && !this.effectiveShowSubTasksOnBoard()) {
      tasks = tasks.filter((t) => !t.parentTaskId);
    }

    if (filter) {
      tasks = tasks.filter(
        (t) =>
          t.title.toLowerCase().includes(filter) ||
          t.description?.toLowerCase().includes(filter) ||
          t.tags?.some((tag) => tag.name.toLowerCase().includes(filter)),
      );
    }

    if (this.store.hideCompleted()) {
      tasks = tasks.filter((t) => t.status !== 'Completed');
    }

    const selectedEmails = this.selectedAssigneeEmails();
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

  protected readonly projectMembers = computed(
    () =>
      this.project()?.members?.map((m) => ({
        userId: m.user.id,
        email: m.user.email,
        displayName: m.user.displayName,
        photoUrl: m.user.photoUrl,
        role: m.role,
      })) || [],
  );
  protected readonly projectMemberFilterOptions = computed(() =>
    this.projectMembers().map((member) => ({
      id: member.userId,
      email: member.email,
      name: member.displayName,
      photoUrl: member.photoUrl,
      role: member.role,
    })),
  );
  protected readonly projectAssigneeOptions = computed(() =>
    this.projectMembers().map((member) => ({
      id: member.userId,
      email: member.email,
      displayName: member.displayName,
      photoUrl: member.photoUrl,
    })),
  );

  protected readonly columnConfig = computed(() => {
    const id = this.projectId();
    if (!id) return [] as TaskListColumnViewModel[];
    return this.store.projectColumns().get(id) ?? [];
  });

  protected readonly boardCardFields = computed(() => {
    const id = this.projectId();
    if (!id) return [] as BoardCardField[];
    const config = this.store.boardCardConfig().get(id);
    return config?.visibleFields ?? DEFAULT_BOARD_CARD_FIELDS;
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
  protected readonly currentProjectSubTasksEnabled = computed(
    () => this.project()?.subTasksEnabled ?? false,
  );

  protected toggleAssigneeFilter(email: string) {
    this.selectedAssigneeEmails.update((set) => {
      const next = new Set(set);
      if (next.has(email)) {
        next.delete(email);
      } else {
        next.add(email);
      }
      return next;
    });
  }

  protected clearAssigneeFilter() {
    this.selectedAssigneeEmails.set(new Set());
  }

  constructor() {
    effect(() => {
      const loading = this.store.loadingTasks();

      if (!loading) {
        untracked(() => {
          const tasks = this.tasks();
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

  ngOnInit() {
    this.currentUserService.getUser().subscribe((user) => {
      this.currentUserEmail.set(user.name || null);
    });
    this.route.params.subscribe((params) => {
      const id = +params['projectId'];
      this.projectId.set(id);
      this.store.loadProjectCustomFields(id);
      this.store.selectProject(id);
      this.store.loadProject(id);
    });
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

  protected onManageSettings() {
    const id = this.projectId();
    if (id) {
      this.store.loadProject(id);
      this.store.loadProjectColumns(id);
    }
    this.showSettingsModal.set(true);
  }

  protected onManageTeam() {
    this.settingsTab.set('team');
    this.onManageSettings();
  }

  protected onManageTags() {
    this.tagError.set(null);
    this.settingsTab.set('tags');
    this.onManageSettings();
  }

  protected onManageCustomFields() {
    this.settingsTab.set('fields');
    this.onManageSettings();
  }

  protected onManageColumns() {
    this.settingsTab.set('columns');
    this.onManageSettings();
  }

  protected onSaveColumns(columns: TaskListColumnViewModel[]) {
    const id = this.projectId();
    if (!id) return;

    this.store.saveProjectColumns(id, columns).subscribe(() => {
      this.store.loadProjectTasks(id);
    });
  }

  protected onResetColumns() {
    const id = this.projectId();
    if (!id) return;

    this.store.resetProjectColumns(id).subscribe(() => {
      this.store.loadProjectTasks(id);
    });
  }

  protected onFieldCreated(request: CreateCustomFieldRequest) {
    const id = this.projectId();
    if (!id) return;
    this.store.createCustomField(request).subscribe();
  }

  protected onFieldUpdated(fieldId: number, request: UpdateCustomFieldRequest) {
    const id = this.projectId();
    if (!id) return;
    this.store.updateCustomField(fieldId, id, request).subscribe();
  }

  protected onFieldDeleted(fieldId: number) {
    const id = this.projectId();
    if (!id) return;
    if (
      confirm(
        'Are you sure you want to delete this custom field? This will remove it from all tasks in this project.',
      )
    ) {
      this.store.deleteCustomField(fieldId, id).subscribe();
    }
  }

  protected onOptionAdded(fieldId: number, value: string) {
    const id = this.projectId();
    if (!id) return;
    this.store.addCustomFieldOption(fieldId, id, value).subscribe();
  }

  protected onOptionDeleted(optionId: number) {
    const id = this.projectId();
    if (!id) return;
    this.store.deleteCustomFieldOption(optionId, id).subscribe();
  }

  protected onStatusCreated(request: { name: string; color: string }) {
    const id = this.projectId();
    if (!id) return;
    this.store
      .createStatus({
        projectId: id,
        name: request.name,
        color: request.color,
      })
      .subscribe();
  }

  protected onStatusUpdated(request: { id: number; name: string; color: string }) {
    const id = this.projectId();
    if (!id) return;
    this.store
      .updateStatus(request.id, id, {
        name: request.name,
        color: request.color,
      })
      .subscribe();
  }

  protected onStatusDeleted(statusId: number) {
    const id = this.projectId();
    if (!id) return;
    if (
      confirm(
        'Are you sure you want to delete this status? Tasks with this status should be moved first.',
      )
    ) {
      this.store.deleteStatus(statusId, id).subscribe();
    }
  }

  protected onStatusReordered(statusIds: number[]) {
    const id = this.projectId();
    if (!id) return;
    this.store.reorderStatuses(id, statusIds).subscribe();
  }

  protected onDeleteProject() {
    const project = this.project();
    if (
      project &&
      confirm(`Are you sure you want to delete the project "${project.name}" and all its tasks?`)
    ) {
      this.store.deleteProject(project.id).subscribe(() => {
        this.router.navigate(['/task-tracker']);
      });
    }
  }

  protected onCreateTask() {
    this.editingTask.set(null);
    this.selectedSubTaskId.set(null);
    this.creatingSubTaskInPanel.set(false);
    this.creatingParentTaskId.set(null);
    this.showTaskModal.set(true);
  }

  protected onCreateSubTask(parentTaskId: number) {
    this.creatingParentTaskId.set(parentTaskId);
    this.selectedSubTaskId.set(null);
    this.creatingSubTaskInPanel.set(false);
    this.editingTask.set(null);
    this.showTaskModal.set(true);
  }

  protected onAddSubTaskFromEditModal(parentTaskId: number) {
    const editingTask = this.editingTask();
    if (!editingTask || editingTask.id !== parentTaskId || editingTask.parentTaskId) {
      this.onCreateSubTask(parentTaskId);
      return;
    }
    this.selectedSubTaskId.set(null);
    this.creatingParentTaskId.set(null);
    this.creatingSubTaskInPanel.set(true);
  }

  protected onEditTask(task: Task) {
    this.editingTask.set(task);
    this.selectedSubTaskId.set(null);
    this.creatingSubTaskInPanel.set(false);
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
    this.creatingSubTaskInPanel.set(false);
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

  protected onTaskStatusChanged(event: { taskId: number; newStatus: string; newIndex: number }) {
    setTimeout(() => {
      this.store.updateTaskStatus(event.taskId, event.newStatus, event.newIndex).subscribe({
        next: () => this.toastService.success(`Task status updated successfully`),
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
    this.store.saveBoardCardConfig(this.projectId()!, fields).subscribe();
  }

  protected onHideSubTasksChanged(hideSubTasksInBoard: boolean) {
    this.store.updateUserSettings({ hideSubTasksInBoard }).subscribe();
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
        this.onCloseSubTaskPanel();
        this.refreshEditingTask();
      });
    }
  }

  protected onTaskFormSubmit(taskData: Partial<Task>) {
    const editingTask = this.editingTask();
    const obs = editingTask
      ? this.store.updateTask(editingTask.id, taskData)
      : this.store.createTask({
          ...taskData,
          projectId: this.projectId()!,
          parentTaskId: this.creatingParentTaskId() || taskData.parentTaskId || undefined,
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

  protected onProjectFormSubmit(projectData: Partial<Project>) {
    const id = this.projectId();
    if (id) {
      this.store.updateProject(id, projectData).subscribe(() => {
        this.showSettingsModal.set(false);
      });
    }
  }

  protected onSaveAsTemplateFromSettings() {
    const project = this.project();
    if (!project) return;

    this.saveTemplateError.set(null);
    this.templateName.set(`${project.name} Template`);
    this.templateDescription.set(project.description || '');

    const incompleteTasks = this.store
      .tasks()
      .filter((t) => t.projectId === project.id && t.status !== 'Completed');
    this.selectedTaskIds.set(new Set(incompleteTasks.map((t) => t.id)));

    this.showSaveTemplateModal.set(true);
  }

  protected toggleTaskSelection(taskId: number) {
    this.selectedTaskIds.update((set) => {
      const next = new Set(set);
      if (next.has(taskId)) {
        next.delete(taskId);
      } else {
        next.add(taskId);
      }
      return next;
    });
  }

  protected toggleAllTasks(selected: boolean) {
    if (selected) {
      this.selectedTaskIds.set(new Set(this.projectTasks().map((t) => t.id)));
    } else {
      this.selectedTaskIds.set(new Set());
    }
  }

  protected confirmSaveAsTemplate() {
    const project = this.project();
    if (!project) return;

    this.saveTemplateError.set(null);

    this.store
      .createTemplateFromProject(
        project.id,
        this.templateName(),
        this.templateDescription(),
        Array.from(this.selectedTaskIds()),
      )
      .subscribe({
        next: () => {
          this.showSaveTemplateModal.set(false);
          this.showSettingsModal.set(false);
        },
        error: (err) => {
          this.saveTemplateError.set(
            err.error?.message ||
              err.message ||
              'Failed to create template. Please check the console for details.',
          );
        },
      });
  }

  protected onSubTaskFormSubmit(taskData: Partial<Task>) {
    const selectedSubTask = this.selectedSubTask();
    if (!selectedSubTask && !this.creatingSubTaskInPanel()) {
      return;
    }
    const obs = selectedSubTask
      ? this.store.updateTask(selectedSubTask.id, taskData)
      : this.store.createTask({
          ...taskData,
          projectId: this.subTaskPanelProjectId()!,
          parentTaskId: this.subTaskPanelParentTaskId() ?? undefined,
        });

    obs.subscribe({
      next: (updatedTask) => {
        if (!selectedSubTask) {
          this.creatingSubTaskInPanel.set(false);
          this.selectedSubTaskId.set(updatedTask.id);
        }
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
    this.onCloseSubTaskPanel();
  }

  protected onCloseSubTaskPanel() {
    this.creatingSubTaskInPanel.set(false);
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

  protected onMemberAdded(member: {
    userId: string;
    email: string;
    displayName: string;
    role: string;
  }) {
    const id = this.projectId();
    if (id) {
      this.store.addProjectMember(id, member).subscribe();
    }
  }

  protected onMemberRemoved(email: string) {
    const id = this.projectId();
    if (id) {
      this.store.removeProjectMember(id, email).subscribe();
    }
  }

  protected onRoleChanged(email: string, role: string) {
    const id = this.projectId();
    if (id) {
      this.store.updateMemberRole(id, email, role).subscribe();
    }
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
    const projectId = this.projectId();
    this.store.deleteTag(tagId, projectId ?? undefined).subscribe();
  }
}
