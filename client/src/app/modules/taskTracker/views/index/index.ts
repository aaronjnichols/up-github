import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  OnInit,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';

import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { Modal } from 'app/components/modal/modal';

import { BoardCardSettings } from '../../components/board-card-settings/board-card-settings';
import { CustomFieldManager } from '../../components/custom-field-manager/custom-field-manager';
import { KeyboardShortcutsHelp } from '../../components/keyboard-shortcuts-help/keyboard-shortcuts-help';
import { TagManager } from '../../components/tag-manager/tag-manager';
import { TaskBoard } from '../../components/task-board/task-board';
import { TaskForm } from '../../components/task-form/task-form';
import { TaskListColumnSettingsModal } from '../../components/task-list-column-settings-modal/task-list-column-settings-modal';
import { TaskList } from '../../components/task-list/task-list';
import { TaskTrackerStore } from '../../services/store';
import { BoardCardField } from '../../viewmodels/board-config';
import { CreateCustomFieldRequest, UpdateCustomFieldRequest } from '../../viewmodels/custom-field';
import { Tag, Task } from '../../viewmodels/task';
import { TaskListColumnViewModel } from '../../viewmodels/task-list-column';

@Component({
  selector: 'app-task-tracker-index',
  imports: [
    BoardCardSettings,
    Button,
    CommonModule,
    CustomFieldManager,
    FormsModule,
    Icon,
    KeyboardShortcutsHelp,
    Modal,
    TagManager,
    TaskForm,
    TaskBoard,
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
                    [tasks]="filteredTasks()"
                    [isLoading]="store.loadingTasks()"
                    [visibleColumns]="store.visibleColumns()"
                    (toggleComplete)="onToggleTaskStatus($event)"
                    (edit)="onEditTask($event)"
                    (addTask)="onCreateTask()"
                    (refresh)="store.loadMyTasks()" />
                }
              }
              @case ('board') {
                <app-task-board
                  [tasks]="filteredTasks()"
                  [visibleFields]="store.personalBoardCardFields()"
                  [isLoading]="store.loadingTasks()"
                  (taskClicked)="onEditTask($event)"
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
      width="Large"
      [overflowVisible]="false">
      @if (showTaskModal()) {
        <app-task-form
          [task]="editingTask()"
          [projectId]="store.selectedProjectId()"
          (submitted)="onTaskFormSubmit($event)"
          (cancelled)="showTaskModal.set(false)"
          (deleted)="onDeleteTask($event)" />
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
            <div class="tabs-boxed tabs bg-base-300/50">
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
                  (fieldsChanged)="onSaveBoardFields($event)" />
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

  protected readonly searchInput = viewChild<ElementRef<HTMLInputElement>>('searchInput');
  protected readonly taskListComponent = viewChild(TaskList);

  protected readonly showTaskModal = signal(false);
  protected readonly showShortcutsModal = signal(false);
  protected readonly showSettingsModal = signal(false);
  protected readonly settingsTab = signal<'board' | 'columns' | 'fields' | 'tags'>('columns');
  protected readonly viewTab = signal<'list' | 'board'>('list');
  protected readonly editingTask = signal<Task | null>(null);
  protected readonly tagError = signal<string | null>(null);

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

  ngOnInit() {
    this.store.selectProject(null);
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

  protected onCreateTask() {
    this.editingTask.set(null);
    this.showTaskModal.set(true);
  }

  protected onEditTask(task: Task) {
    this.editingTask.set(task);
    this.showTaskModal.set(true);
  }

  protected onToggleTaskStatus(task: Task) {
    const operation =
      task.status === 'Completed'
        ? this.store.uncompleteTask(task.id)
        : this.store.completeTask(task.id);

    operation.subscribe();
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
      : this.store.createTask({
          ...taskData,
          projectId: taskData.projectId || this.store.selectedProjectId() || undefined,
        });

    obs.subscribe((updatedTask) => {
      if (editingTask) {
        this.taskListComponent()?.updateTask(updatedTask);
      }
      this.showTaskModal.set(false);
      this.editingTask.set(null);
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
      this.store.updateTaskStatus(event.taskId, event.newStatus, event.newIndex).subscribe();
    }, 0);
  }

  protected onTaskReordered(event: { taskId: number; newIndex: number }) {
    setTimeout(() => {
      this.store.reorderTask(event.taskId, event.newIndex).subscribe();
    }, 0);
  }

  protected onSaveBoardFields(fields: BoardCardField[]) {
    this.store.saveBoardCardConfig(null, fields).subscribe();
  }
}
