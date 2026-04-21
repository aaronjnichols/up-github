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
import { UserClaims } from 'app/services/current-user/viewmodels/user-viewmodel';

import { ToastService } from 'app/components/toast/toast.service';
import { MemberPicker } from 'app/components/user/member-picker/member-picker';
import { BoardCardSettings } from '../../components/board-card-settings/board-card-settings';
import { CustomFieldManager } from '../../components/custom-field-manager/custom-field-manager';
import { KeyboardShortcutsHelp } from '../../components/keyboard-shortcuts-help/keyboard-shortcuts-help';
import { MailboxConnectionManager } from '../../components/mailbox-connection-manager/mailbox-connection-manager';
import { ProjectForm } from '../../components/project-form/project-form';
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
import { toAssigneeEmailKey } from '../../utils/assignee-email-key';
import { BoardCardField, DEFAULT_BOARD_CARD_FIELDS } from '../../viewmodels/board-config';
import {
  CreateCustomFieldRequest,
  TaskCustomFieldValue,
  UpdateCustomFieldRequest,
} from '../../viewmodels/custom-field';
import {
  Project,
  ProjectNotificationSettings,
  Tag,
  Task,
  TaskAssignee,
} from '../../viewmodels/task';
import { TaskListColumnViewModel } from '../../viewmodels/task-list-column';

type ProjectSettingsTab =
  | 'board'
  | 'columns'
  | 'details'
  | 'email'
  | 'fields'
  | 'notifications'
  | 'statuses'
  | 'tags'
  | 'team';
type ProjectViewTab = 'list' | 'board';

const PROJECT_VIEW_TABS = [
  { value: 'list', label: 'List' },
  { value: 'board', label: 'Board' },
] satisfies readonly TaskTrackerTabOption[];

const PROJECT_MEMBER_SETTINGS_TABS = [
  { value: 'details', label: 'General' },
  { value: 'notifications', label: 'Notifications' },
] satisfies readonly TaskTrackerTabOption[];

const PROJECT_ADMIN_SETTINGS_TABS = [
  { value: 'details', label: 'General' },
  { value: 'columns', label: 'Layout & Columns' },
  { value: 'notifications', label: 'Notifications' },
  { value: 'team', label: 'Team Members' },
  { value: 'fields', label: 'Custom Fields' },
  { value: 'statuses', label: 'Statuses' },
  { value: 'tags', label: 'Tags' },
  { value: 'board', label: 'Board' },
] satisfies readonly TaskTrackerTabOption[];

const PROJECT_EXCHANGE_ADMIN_SETTINGS_TABS = [
  { value: 'email', label: 'Email Integration' },
] satisfies readonly TaskTrackerTabOption[];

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
    MailboxConnectionManager,
    MemberPicker,
    Modal,
    ProjectForm,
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
    <div class="flex h-full min-h-0 flex-1 flex-col overflow-hidden px-2">
      <header class="mb-4 flex flex-col gap-4 xl:flex-row xl:items-start xl:justify-between">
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

        <div class="flex min-w-0 flex-wrap items-start justify-end gap-2 xl:flex-1">
          <app-task-filter-panel
            #filterPanel
            [compact]="true"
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
              title="Project Settings" />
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
            [mobileTitle]="editingTask() ? 'Edit Task' : 'New Task'"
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
                      [tasks]="tasks()"
                      [isLoading]="store.loadingTasks()"
                      [personalSubTasksEnabled]="store.userSettings().subTasksEnabled"
                      [projectSubTasksEnabled]="projectSubTasksEnabled()"
                      [projectSubTaskAssigneesEnabled]="projectSubTaskAssigneesEnabled()"
                      [visibleColumns]="store.visibleColumns()"
                      [customFieldDefinitions]="projectCustomFields()"
                      [statusDefinitions]="store.currentStatuses()"
                      [projectStatuses]="store.projectStatuses()"
                      [assigneeOptions]="projectAssigneeOptions()"
                      (toggleComplete)="onToggleTaskStatus($event)"
                      (assigneesChanged)="onListTaskAssigneesChanged($event)"
                      (customFieldValuesChanged)="onListTaskCustomFieldValuesChanged($event)"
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

            <ng-template #taskEditor let-layout>
              @if (showTaskModal()) {
                <app-task-form
                  [class]="layout === 'desktop' ? 'h-full' : 'min-h-0 flex-1'"
                  [task]="editingTask()"
                  [projectId]="projectId()"
                  [parentTaskId]="creatingParentTaskId()"
                  [stackedLayout]="layout === 'mobile'"
                  [defaultSidebarVisible]="true"
                  (submitted)="onTaskFormSubmit($event)"
                  (cancelled)="onCloseTaskModal()"
                  (deleted)="onDeleteTask($event)"
                  (subTaskClicked)="onEditTaskById($event)"
                  (parentTaskClicked)="onEditTaskById($event)"
                  (addSubTask)="onAddSubTaskFromEditModal($event)" />
              }
            </ng-template>
          </app-task-editor-shell>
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
                <app-task-tracker-tabs
                  [tabs]="settingsTabs()"
                  [activeTab]="settingsTab()"
                  (activeTabChange)="setSettingsTab($event)" />
              </div>

              <div class="min-h-0 flex-1 overflow-y-auto px-2 py-4">
                @switch (settingsTab()) {
                  @case ('details') {
                    <div class="space-y-4">
                      <div
                        class="grid grid-cols-1 gap-6 xl:grid-cols-[minmax(0,1.6fr)_minmax(0,1fr)]">
                        <app-project-form
                          [project]="project()!"
                          [showActions]="false"
                          [showManagementActions]="isAdmin()"
                          (submitted)="onProjectFormSubmit($event)"
                          (archiveRequested)="onArchiveProject()"
                          (cancelled)="showSettingsModal.set(false)"
                          (deleted)="onDeleteProject()" />

                        <div
                          class="h-fit rounded-xl border border-base-300 bg-base-200/50 p-6 xl:sticky xl:top-4 xl:mt-5">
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
                        (fieldsReordered)="onFieldsReordered($event)"
                        (optionAdded)="onOptionAdded($event.fieldId, $event.value)"
                        (optionDeleted)="onOptionDeleted($event)" />
                    </div>
                  }
                  @case ('notifications') {
                    <div class="space-y-4">
                      <div>
                        <p class="text-xs text-base-content/50">
                          Choose whether Task Tracker should email you when you are assigned to a
                          task in this project.
                        </p>
                      </div>
                      <div class="rounded-xl border border-base-300 bg-base-200/40 p-5">
                        <label class="flex cursor-pointer items-start gap-4">
                          <input
                            type="checkbox"
                            class="toggle mt-1 toggle-primary"
                            [checked]="taskAssignmentEmailEnabled()"
                            (change)="onTaskAssignmentEmailChanged($event)" />
                          <div class="space-y-1">
                            <div class="font-semibold">Email me when I’m assigned a task</div>
                            <p class="text-sm text-base-content/60">
                              This applies only to this project and only when you are newly assigned
                              directly to a task.
                            </p>
                          </div>
                        </label>
                      </div>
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
                  @case ('email') {
                    <div class="space-y-4">
                      <div>
                        <p class="text-xs text-base-content/50">
                          Connect a shared mailbox to automatically create tasks from incoming
                          emails. Replies to email threads will be added as comments on the original
                          task.
                        </p>
                      </div>
                      <app-mailbox-connection-manager
                        [projectId]="project()!.id"
                        [canManageMailbox]="isExchangeAdmin()" />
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
          <ng-template #footer>
            @if (settingsTab() === 'details') {
              <div
                class="flex flex-col gap-3 border-t border-base-200 px-4 pt-4 sm:flex-row sm:items-center sm:justify-end">
                <div class="flex justify-end gap-3">
                  <app-button
                    color="Ghost"
                    text="Cancel"
                    classes="font-bold"
                    (click)="showSettingsModal.set(false)" />
                  @if (isAdmin()) {
                    <app-button
                      text="Update Project"
                      classes="px-8"
                      [disabled]="projectFormComponent()?.submitDisabled() ?? true"
                      (click)="projectFormComponent()?.submit()" />
                  }
                </div>
              </div>
            }
          </ng-template>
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
  providers: [TaskEditorDraftStore],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectView implements OnInit {
  protected readonly store = inject(TaskTrackerStore);
  protected readonly route = inject(ActivatedRoute);
  protected readonly router = inject(Router);
  protected readonly toastService = inject(ToastService);
  protected readonly currentUserService = inject(CurrentUserService);
  protected readonly taskEditorDraftStore = inject(TaskEditorDraftStore);

  protected readonly filterPanel = viewChild(TaskFilterPanel);
  protected readonly projectFormComponent = viewChild(ProjectForm);
  protected readonly taskListComponent = viewChild(TaskList);

  protected readonly projectId = signal<number | null>(null);
  protected readonly routeTaskId = signal<number | null>(null);
  protected readonly showTaskModal = signal(false);
  protected readonly showShortcutsModal = signal(false);
  protected readonly showSettingsModal = signal(false);
  protected readonly settingsTab = signal<ProjectSettingsTab>('details');
  protected readonly viewTab = signal<ProjectViewTab>('list');
  protected readonly editingTask = signal<Task | null>(null);
  protected readonly creatingParentTaskId = signal<number | null>(null);
  protected readonly tagError = signal<string | null>(null);
  protected readonly showSaveTemplateModal = signal(false);
  protected readonly templateName = signal('');
  protected readonly templateDescription = signal('');
  protected readonly selectedAssigneeEmails = signal<Set<string>>(new Set());
  protected readonly selectedTaskIds = signal<Set<number>>(new Set());
  protected readonly saveTemplateError = signal<string | null>(null);
  protected readonly currentUserEmail = signal<string | null>(null);
  protected readonly currentUserClaims = signal<UserClaims[]>([]);
  protected readonly showSubTasksOnBoard = signal<boolean | null>(null);
  protected readonly settingsTabs = computed(() => {
    if (this.isAdmin()) {
      return this.isExchangeAdmin()
        ? [...PROJECT_ADMIN_SETTINGS_TABS, ...PROJECT_EXCHANGE_ADMIN_SETTINGS_TABS]
        : PROJECT_ADMIN_SETTINGS_TABS;
    }

    return this.isExchangeAdmin()
      ? [...PROJECT_MEMBER_SETTINGS_TABS, ...PROJECT_EXCHANGE_ADMIN_SETTINGS_TABS]
      : PROJECT_MEMBER_SETTINGS_TABS;
  });
  protected readonly viewTabs = PROJECT_VIEW_TABS;
  private invalidRouteTaskId: number | null = null;
  protected readonly effectiveShowSubTasksOnBoard = computed(
    () => this.showSubTasksOnBoard() ?? !this.store.userSettings().hideSubTasksInBoard,
  );

  protected readonly project = computed(
    () => this.store.projects().find((p) => p.id === this.projectId()) || null,
  );
  protected readonly projectNotificationSetting = computed<ProjectNotificationSettings>(() => {
    const projectId = this.projectId();
    if (!projectId) {
      return { taskAssignmentEmailEnabled: true };
    }
    return (
      this.store.projectNotificationSettings().get(projectId) ?? {
        taskAssignmentEmailEnabled: true,
      }
    );
  });
  protected readonly taskAssignmentEmailEnabled = computed(
    () => this.projectNotificationSetting().taskAssignmentEmailEnabled,
  );

  protected readonly projectCustomFields = computed(() => {
    const id = this.projectId();
    if (!id) return [];
    return this.store.projectCustomFields().get(id) ?? [];
  });

  protected readonly isAdmin = computed(() => this.project()?.currentUserRole === 'Admin');
  protected readonly isExchangeAdmin = computed(() =>
    this.currentUserClaims().includes('TASKTRACKER_EXCHANGEADMIN'),
  );

  protected readonly projectTasks = computed(() =>
    this.store.tasks().filter((t) => t.projectId === this.projectId()),
  );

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
      if (this.showTaskModal()) {
        this.store.projectSidebarCollapsed.set(true);
      }
    });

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

    effect(() => {
      const project = this.project();
      const projectId = this.projectId();

      if (!projectId || !project?.isArchived) {
        return;
      }

      this.showSettingsModal.set(false);
      this.showTaskModal.set(false);
      void this.router.navigate(['/task-tracker']);
    });

    effect(() => {
      const projectId = this.projectId();
      const routeTaskId = this.routeTaskId();
      const tasks = this.store.tasks();
      const loadingTasks = this.store.loadingTasks();

      if (!projectId) {
        return;
      }

      if (routeTaskId === null) {
        this.invalidRouteTaskId = null;
        if (this.showTaskModal() && !!this.editingTask()) {
          this.closeTaskModalState();
        }
        return;
      }

      const routeTask = tasks.find(
        (task) => task.id === routeTaskId && task.projectId === projectId,
      );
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
      this.toastService.error(
        'Task Not Found',
        'The requested task does not exist in this project.',
      );
      this.navigateToProjectRoute(true);
    });
  }

  ngOnInit() {
    this.currentUserService.getUser().subscribe((user) => {
      this.currentUserEmail.set(user.name || null);
      this.currentUserClaims.set(user.claims ?? []);
    });
    this.route.paramMap.subscribe((params) => {
      const projectId = this.parseRouteId(params.get('projectId'));
      if (!projectId) {
        return;
      }
      const previousProjectId = this.projectId();
      const projectChanged = previousProjectId !== projectId;
      const taskId = this.parseRouteId(params.get('taskId'));

      this.projectId.set(projectId);
      this.routeTaskId.set(taskId);

      if (projectChanged) {
        this.store.selectProject(projectId);
        this.store.loadProject(projectId);
      }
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
      if (this.isAdmin()) {
        this.store.loadProjectColumns(id);
      }
      this.store.loadProjectNotificationSettings(id);
    }
    this.showSettingsModal.set(true);
  }

  protected setSettingsTab(tab: string) {
    this.settingsTab.set(tab as ProjectSettingsTab);
  }

  protected setViewTab(tab: string) {
    this.viewTab.set(tab as ProjectViewTab);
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
    if (!this.isAdmin()) {
      this.settingsTab.set('details');
      return;
    }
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

  protected onFieldsReordered(fieldIds: number[]) {
    const id = this.projectId();
    if (!id) return;
    this.store.reorderProjectCustomFields(id, fieldIds).subscribe();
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

  protected onArchiveProject() {
    const project = this.project();
    if (!project) {
      return;
    }

    if (!confirm(`Are you sure you want to archive the project "${project.name}"?`)) {
      return;
    }

    this.store.updateProject(project.id, { isArchived: true }).subscribe(() => {
      this.showSettingsModal.set(false);
    });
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

  protected onAddSubTaskFromEditModal(parentTaskId: number) {
    this.onCreateSubTask(parentTaskId);
  }

  protected onEditTask(task: Task) {
    this.navigateToTaskRoute(task.id);
  }

  protected onEditTaskById(taskId: number) {
    this.navigateToTaskRoute(taskId);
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

  protected onListTaskCustomFieldValuesChanged(event: {
    taskId: number;
    customFieldValues: TaskCustomFieldValue[];
  }) {
    this.store.updateTask(event.taskId, { customFieldValues: event.customFieldValues }).subscribe({
      next: (updatedTask) => {
        this.taskListComponent()?.updateTask(updatedTask);
        this.toastService.success('Task field updated successfully');
      },
      error: (err) => {
        const message = err.error?.error || 'Failed to update task field';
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
    this.store.saveBoardCardConfig(this.projectId()!, fields).subscribe();
  }

  protected onHideSubTasksChanged(hideSubTasksInBoard: boolean) {
    this.store.updateUserSettings({ hideSubTasksInBoard }).subscribe();
  }

  protected onTaskAssignmentEmailChanged(event: Event) {
    const id = this.projectId();
    if (!id) return;
    const taskAssignmentEmailEnabled = (event.target as HTMLInputElement).checked;
    this.store.updateProjectNotificationSettings(id, { taskAssignmentEmailEnabled }).subscribe();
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

  protected onCloseTaskModal() {
    const hasTaskRoute = this.routeTaskId() !== null;
    this.closeTaskModalState();
    if (hasTaskRoute) {
      this.routeTaskId.set(null);
      this.navigateToProjectRoute();
    }
  }

  private openTaskModal(task: Task) {
    const hydratedTask = this.hydrateTaskWithSubTasks(task);
    if (this.editingTask()?.id === hydratedTask.id && this.showTaskModal()) {
      return;
    }
    this.taskEditorDraftStore.clear();
    this.editingTask.set(hydratedTask);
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
    this.navigateToProjectRoute();
  }

  private navigateToTaskRoute(taskId: number, replaceUrl = false) {
    const projectId = this.projectId();
    if (!projectId) {
      return;
    }
    void this.router.navigate(['/task-tracker', 'projects', projectId, 'tasks', taskId], {
      replaceUrl,
    });
  }

  private navigateToProjectRoute(replaceUrl = false) {
    const projectId = this.projectId();
    if (!projectId) {
      return;
    }
    void this.router.navigate(['/task-tracker', 'projects', projectId], { replaceUrl });
  }

  private parseRouteId(value: string | null): number | null {
    if (!value) {
      return null;
    }
    const parsed = Number(value);
    return Number.isInteger(parsed) && parsed > 0 ? parsed : null;
  }

  private hydrateTaskWithSubTasks(task: Task): Task {
    if (task.parentTaskId) {
      return task;
    }
    const subTasks = this.store
      .tasks()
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
