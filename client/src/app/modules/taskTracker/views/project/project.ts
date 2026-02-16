import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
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

import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { Modal } from 'app/components/modal/modal';
import { Avatar } from 'app/components/user/avatar/avatar';
import { CurrentUserService } from 'app/services/current-user/current-user-service';

import { MemberPicker } from 'app/components/user/member-picker/member-picker';
import { BoardCardSettings } from '../../components/board-card-settings/board-card-settings';
import { CustomFieldManager } from '../../components/custom-field-manager/custom-field-manager';
import { KeyboardShortcutsHelp } from '../../components/keyboard-shortcuts-help/keyboard-shortcuts-help';
import { ProjectForm } from '../../components/project-form/project-form';
import { TagManager } from '../../components/tag-manager/tag-manager';
import { TaskBoard } from '../../components/task-board/task-board';
import { TaskForm } from '../../components/task-form/task-form';
import { TaskListColumnSettingsModal } from '../../components/task-list-column-settings-modal/task-list-column-settings-modal';
import { TaskList } from '../../components/task-list/task-list';
import { TaskTrackerStore } from '../../services/store';
import { BoardCardField, DEFAULT_BOARD_CARD_FIELDS } from '../../viewmodels/board-config';
import { CreateCustomFieldRequest, UpdateCustomFieldRequest } from '../../viewmodels/custom-field';
import { Project, Tag, Task } from '../../viewmodels/task';
import { TaskListColumnViewModel } from '../../viewmodels/task-list-column';

@Component({
  selector: 'app-project-view',
  imports: [
    Avatar,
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
    TagManager,
    TaskForm,
    TaskBoard,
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
        <div class="tabs-boxed tabs bg-base-300/50">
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

      <div class="mb-4 flex flex-wrap items-center justify-between gap-4">
        <div class="flex flex-wrap items-center gap-2">
          <div
            class="flex w-72 items-center gap-2 rounded-full border border-base-300 bg-base-100 px-4 py-1.5 shadow-sm transition-all focus-within:border-primary focus-within:ring-2 focus-within:ring-primary/20">
            <app-icon iconCode="search" class="text-xs text-base-content/60" />
            <input
              #searchInput
              type="text"
              placeholder="Filter Tasks... (/)"
              class="flex-1 border-none bg-transparent text-sm font-bold outline-none placeholder:text-base-content/60"
              [ngModel]="store.taskFilter()"
              (ngModelChange)="store.taskFilter.set($event)"
              (keydown.arrowdown)="onSearchKeyDown($any($event))"
              (keydown.enter)="onSearchKeyDown($any($event))" />
            @if (store.taskFilter()) {
              <button
                class="btn btn-circle text-base-content/30 btn-ghost btn-xs hover:text-error"
                (click)="store.taskFilter.set('')">
                <app-icon iconCode="close" class="text-[10px]" />
              </button>
            }
          </div>
        </div>

        <div class="flex gap-2">
          <div
            class="flex items-center gap-2 rounded-full border border-base-300 bg-base-100 px-3 py-1.5 shadow-sm">
            <span class="text-xs font-bold tracking-widest text-base-content/50 uppercase"
              >Hide Completed</span
            >
            <input
              type="checkbox"
              class="toggle toggle-primary toggle-sm"
              [ngModel]="store.hideCompleted()"
              (ngModelChange)="store.hideCompleted.set($event)" />
          </div>

          @if (projectMembers().length > 0) {
            <div
              class="flex items-center gap-3 rounded-full border border-base-300 bg-base-100 px-3 py-1 shadow-sm">
              <div class="flex -space-x-1">
                @for (member of projectMembers(); track member.email) {
                  <button
                    (click)="toggleAssigneeFilter(member.email)"
                    class="relative flex transition-all hover:z-10 hover:scale-110 active:scale-95"
                    [title]="member.displayName">
                    <app-avatar
                      [photoUrl]="member.photoUrl"
                      [displayName]="member.displayName"
                      [size]="30"
                      class="rounded-full ring-2 ring-base-100 transition-all"
                      [class.ring-primary]="selectedAssigneeEmails().has(member.email)"
                      [class.opacity-40]="
                        selectedAssigneeEmails().size > 0 &&
                        !selectedAssigneeEmails().has(member.email)
                      " />
                  </button>
                }
              </div>
              @if (selectedAssigneeEmails().size > 0) {
                <app-button
                  color="Ghost"
                  shape="Circle"
                  size="ExtraSmall"
                  icon="filter_alt_off"
                  text=""
                  classes="text-error hover:bg-error/10"
                  (click)="clearAssigneeFilter()"
                  title="Clear member filter" />
              }
            </div>
          }
        </div>
      </div>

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
                    [visibleColumns]="store.visibleColumns()"
                    (toggleComplete)="onToggleTaskStatus($event)"
                    (edit)="onEditTask($event)"
                    (addTask)="onCreateTask()"
                    (refresh)="store.loadProjectTasks(projectId()!)" />
                }
              }
              @case ('board') {
                <app-task-board
                  [tasks]="tasks()"
                  [visibleFields]="boardCardFields()"
                  [isLoading]="store.loadingTasks()"
                  (taskClicked)="onEditTask($event)"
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
          width="Large"
          height="Large"
          [overflowVisible]="true">
          @if (showSettingsModal()) {
            <div class="flex h-150 min-h-0 flex-col overflow-hidden">
              <div class="sticky -top-4 z-10 -mx-4 bg-base-100 px-4 pt-4 pb-2">
                <div class="tabs-boxed tabs bg-base-300/50">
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

              <div class="min-h-0 flex-1 overflow-y-auto px-2">
                @switch (settingsTab()) {
                  @case ('details') {
                    <div class="space-y-8">
                      <app-project-form
                        [project]="project()!"
                        (submitted)="onProjectFormSubmit($event)"
                        (cancelled)="showSettingsModal.set(false)"
                        (deleted)="onDeleteProject()" />

                      <div class="rounded-xl border border-base-300 bg-base-200/50 p-6">
                        <h3
                          class="mb-2 text-sm font-bold tracking-wider text-base-content/50 uppercase">
                          Project Templates
                        </h3>
                        <p class="mb-6 text-sm text-base-content/70">
                          Create a template from this project to quickly set up similar projects in
                          the future. This will capture custom fields, tags, and column layouts.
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
                  }
                  @case ('columns') {
                    <app-task-list-column-settings-modal
                      [columns]="columnConfig()"
                      (save)="onSaveColumns($event)"
                      (resetRequested)="onResetColumns()"
                      (closeRequested)="showSettingsModal.set(false)" />
                  }
                  @case ('team') {
                    <app-member-picker
                      class="py-4"
                      [members]="projectMembers()"
                      [showRoleSelector]="true"
                      [currentUserEmail]="currentUserEmail()"
                      (memberAdded)="onMemberAdded($event)"
                      (memberRemoved)="onMemberRemoved($event)"
                      (roleUpdated)="onRoleChanged($event.email, $event.role)" />
                  }
                  @case ('fields') {
                    <app-custom-field-manager
                      [projectId]="projectId()!"
                      [fields]="projectCustomFields()"
                      [isAdmin]="isAdmin()"
                      (fieldCreated)="onFieldCreated($event)"
                      (fieldUpdated)="onFieldUpdated($event.id, $event.field)"
                      (fieldDeleted)="onFieldDeleted($event)"
                      (optionAdded)="onOptionAdded($event.fieldId, $event.value)"
                      (optionDeleted)="onOptionDeleted($event)" />
                  }
                  @case ('tags') {
                    <app-tag-manager
                      [tags]="project()?.tags ?? []"
                      [projectId]="projectId() ?? undefined"
                      [error]="tagError()"
                      (tagCreated)="onTagCreated($event)"
                      (tagUpdated)="onTagUpdated($event.id, $event.tag)"
                      (tagDeleted)="onTagDeleted($event)"
                      (formChanged)="tagError.set(null)" />
                  }
                  @case ('board') {
                    <app-board-card-settings
                      [visibleFields]="boardCardFields()"
                      (fieldsChanged)="onSaveBoardFields($event)" />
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
          [overflowVisible]="false"
          width="Large">
          @if (showTaskModal()) {
            <app-task-form
              [task]="editingTask()"
              [projectId]="projectId()"
              (submitted)="onTaskFormSubmit($event)"
              (cancelled)="showTaskModal.set(false)"
              (deleted)="onDeleteTask($event)" />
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
  protected readonly currentUserService = inject(CurrentUserService);

  protected readonly searchInput = viewChild<ElementRef<HTMLInputElement>>('searchInput');
  protected readonly taskListComponent = viewChild(TaskList);

  protected readonly projectId = signal<number | null>(null);
  protected readonly showTaskModal = signal(false);
  protected readonly showShortcutsModal = signal(false);
  protected readonly showSettingsModal = signal(false);
  protected readonly settingsTab = signal<
    'board' | 'columns' | 'details' | 'fields' | 'tags' | 'team'
  >('details');
  protected readonly viewTab = signal<'list' | 'board'>('list');
  protected readonly editingTask = signal<Task | null>(null);
  protected readonly tagError = signal<string | null>(null);
  protected readonly showSaveTemplateModal = signal(false);
  protected readonly templateName = signal('');
  protected readonly templateDescription = signal('');
  protected readonly selectedAssigneeEmails = signal<Set<string>>(new Set());
  protected readonly selectedTaskIds = signal<Set<number>>(new Set());
  protected readonly saveTemplateError = signal<string | null>(null);
  protected readonly currentUserEmail = signal<string | null>(null);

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

  protected readonly tasks = computed(() => {
    let tasks = this.store.tasks().filter((t) => t.projectId === this.projectId());
    const filter = this.store.taskFilter().toLowerCase().trim();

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
      tasks = tasks.filter((t) => t.assignees.some((a) => selectedEmails.has(a.user.email)));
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
    const target = event.target as HTMLElement;
    const isInput = target.tagName === 'INPUT' || target.tagName === 'TEXTAREA';

    if (isInput && event.key !== 'Escape') {
      return;
    }

    if (event.key === 'Escape') {
      if (isInput) {
        target.blur();
      }
      this.showShortcutsModal.set(false);
      this.showTaskModal.set(false);
      this.showSettingsModal.set(false);
      event.preventDefault();
    } else if (event.key === '?') {
      this.showShortcutsModal.set(!this.showShortcutsModal());
      event.preventDefault();
    } else if (event.key === '/') {
      this.searchInput()?.nativeElement.focus();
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
    this.showTaskModal.set(true);
  }

  protected onEditTask(task: Task) {
    this.editingTask.set(task);
    this.showTaskModal.set(true);
  }

  protected onToggleTaskStatus(task: Task) {
    if (task.status === 'Completed') {
      this.store.uncompleteTask(task.id).subscribe();
    } else {
      this.store.completeTask(task.id).subscribe();
    }
  }

  protected onTaskStatusChanged(event: { taskId: number; newStatus: string; newIndex: number }) {
    setTimeout(() => {
      this.store.updateTaskStatus(event.taskId, event.newStatus, event.newIndex).subscribe();
    }, 0);
  }

  protected onTaskReordered(event: { taskId: number; newIndex: number }) {
    setTimeout(() => {
      this.store.reorderTask(event.taskId, event.newIndex).subscribe();
    }, 0);
  }

  protected onSaveBoardFields(fields: BoardCardField[]) {
    this.store.saveBoardCardConfig(this.projectId()!, fields).subscribe();
  }

  protected onDeleteTask(task: Task) {
    if (confirm(`Are you sure you want to delete "${task.title}"?`)) {
      this.store.deleteTask(task.id).subscribe(() => {
        this.showTaskModal.set(false);
        this.editingTask.set(null);
      });
    }
  }

  protected onTaskFormSubmit(taskData: Partial<Task>) {
    const editingTask = this.editingTask();
    const obs = editingTask
      ? this.store.updateTask(editingTask.id, taskData)
      : this.store.createTask({ ...taskData, projectId: this.projectId()! });

    obs.subscribe((updatedTask) => {
      if (editingTask) {
        this.taskListComponent()?.updateTask(updatedTask);
      }
      this.showTaskModal.set(false);
      this.editingTask.set(null);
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
