import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { JSONContent } from '@tiptap/core';
import { forkJoin, startWith } from 'rxjs';

import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { TaskTrackerStore } from '../../services/store';
import { TaskService } from '../../services/task-service';
import { normalizeDateOnlyString, toNoonIsoDateString } from '../../utils/date-utils';
import { resolvePhotoUrl } from '../../utils/photo-utils';
import { TaskCustomFieldValue } from '../../viewmodels/custom-field';
import { StatusDefinition, Tag, Task, TaskAssignee, UserSearchResult } from '../../viewmodels/task';
import { CustomFieldInput } from '../custom-field-input/custom-field-input';
import { TagManager } from '../tag-manager/tag-manager';
import { TaskCommentFeed } from '../task-comment-feed/task-comment-feed';
import { TaskFormHeader } from './task-form-header';
import { TaskHistoryView } from './task-history-view';
import { TaskPropertyGrid } from './task-property-grid';

@Component({
  selector: 'app-task-form',
  imports: [
    Button,
    CommonModule,
    CustomFieldInput,
    Icon,
    ReactiveFormsModule,
    RichTextEditor,
    TagManager,
    TaskCommentFeed,
    TaskFormHeader,
    TaskHistoryView,
    TaskPropertyGrid,
  ],
  styles: [
    `
      .custom-scrollbar {
        scrollbar-width: thin;
        scrollbar-color: oklch(var(--bc) / 0.1) transparent;
      }
      .custom-scrollbar::-webkit-scrollbar {
        width: 4px;
      }
      .custom-scrollbar::-webkit-scrollbar-track {
        background: transparent;
      }
      .custom-scrollbar::-webkit-scrollbar-thumb {
        background-color: oklch(var(--bc) / 0.1);
        border-radius: 10px;
      }
      .custom-scrollbar::-webkit-scrollbar-thumb:hover {
        background-color: oklch(var(--bc) / 0.2);
      }
      .compact-picker ::ng-deep .flex-col.gap-6 {
        gap: 0.5rem !important;
      }
      .compact-picker ::ng-deep .relative.pb-2 {
        padding-bottom: 0 !important;
      }
    `,
  ],
  template: `
    <div class="flex h-full flex-col overflow-hidden bg-base-100 text-base-content">
      <form [formGroup]="taskForm" (ngSubmit)="onSubmit()" class="flex h-full flex-col">
        <div class="custom-scrollbar min-h-0 flex-1 overflow-y-auto px-6 py-4">
          <app-task-form-header
            [task]="task()"
            [status]="taskForm.get('status')?.value ?? 'To Do'"
            [projectName]="currentProjectName()"
            [canChangeProject]="canChangeProject()"
            [isSubmitting]="isSubmitting()"
            [readOnly]="readOnly()"
            [subTasksEnabled]="subTasksEnabled()"
            [hasSubTasks]="(task()?.subTasks?.length ?? 0) > 0"
            [parentTaskOptions]="parentTaskOptions()"
            [currentParentTaskId]="formValue()?.parentTaskId ?? null"
            (statusToggle)="toggleStatus()"
            (moveProject)="onMoveToProject($event)"
            (parentTaskChanged)="taskForm.patchValue({ parentTaskId: $event })"
            (delete)="deleted.emit(task()!)" />

          @if (!task() && destinationSelectionRequired()) {
            <div class="mb-4">
              <label
                for="newTaskDestination"
                class="label-text mb-2 flex items-center gap-2 text-xs font-bold text-base-content/40 uppercase">
                <app-icon iconCode="folder" class="text-sm" />
                Task Destination
              </label>
              <select
                id="newTaskDestination"
                class="select-bordered select w-full transition-all focus:select-primary"
                [value]="newTaskDestination()"
                [disabled]="readOnly()"
                (change)="onNewTaskDestinationChanged($event)">
                <option value="">Select destination (Project or Personal)</option>
                <option value="personal">Personal Task</option>
                @for (project of destinationProjects(); track project.id) {
                  <option [value]="'project:' + project.id">Project: {{ project.name }}</option>
                }
              </select>
            </div>
          }

          <div class="mb-4">
            <input
              #titleInput
              type="text"
              formControlName="title"
              placeholder="Task name"
              class="w-full border-none bg-transparent px-0 text-2xl leading-tight font-bold tracking-tight outline-none placeholder:text-base-content/20 focus:outline-none"
              [class.text-error]="
                taskForm.get('title')?.invalid && taskForm.get('title')?.touched
              " />
          </div>

          <div class="mb-4 flex items-center gap-3">
            <span class="text-xs font-bold tracking-wider text-base-content/50 uppercase"
              >Status</span
            >
            <div class="flex flex-wrap gap-1.5">
              @for (status of availableStatuses(); track status.id) {
                @if (!status.isSystem || status.name !== 'Completed') {
                  <button
                    type="button"
                    class="flex items-center gap-1.5 rounded-full border px-3 py-1 text-xs font-semibold transition-all"
                    [class.border-primary]="taskForm.get('status')?.value === status.name"
                    [class.bg-primary/10]="taskForm.get('status')?.value === status.name"
                    [class.border-base-300]="taskForm.get('status')?.value !== status.name"
                    [class.hover:bg-base-200]="taskForm.get('status')?.value !== status.name"
                    (click)="taskForm.patchValue({ status: status.name })">
                    <span
                      class="inline-block h-2 w-2 rounded-full"
                      [style.background-color]="status.color"></span>
                    {{ status.name }}
                  </button>
                }
              }
            </div>
          </div>

          <div class="mb-6">
            <app-rich-text-editor
              formControlName="description"
              label="Description"
              placeholder="Add a detailed description..."
              [minHeight]="200"
              [control]="$any(taskForm.get('description'))" />
          </div>

          <!-- Custom Fields Section (under Description) -->
          @if (projectCustomFields().length > 0) {
            <div class="mb-8 grid grid-cols-1 gap-x-8 gap-y-6 md:grid-cols-2">
              @for (field of projectCustomFields(); track field.id) {
                <div>
                  <app-custom-field-input
                    [field]="field"
                    [value]="getCustomFieldValue(field.id)"
                    [touched]="customFieldsTouched().has(field.id)"
                    (valueChange)="onCustomFieldValueChange(field.id, $event)" />
                </div>
              }
            </div>
          }

          <div class="mb-6">
            <button
              type="button"
              class="flex w-full items-center justify-between rounded-lg bg-base-200/30 px-4 py-2.5 text-left transition-colors hover:bg-base-200/50"
              (click)="detailsExpanded.set(!detailsExpanded())">
              <div class="flex items-center gap-2">
                <app-icon iconCode="tune" class="text-base text-base-content/50" />
                <span class="text-sm font-semibold text-base-content/70">Additional Details</span>
              </div>
              <app-icon
                [iconCode]="detailsExpanded() ? 'expand_less' : 'expand_more'"
                class="text-base-content/50" />
            </button>

            @if (detailsExpanded()) {
              <div class="animate-in fade-in slide-in-from-top-2 mt-4 duration-200">
                <app-task-property-grid
                  [form]="taskForm"
                  [selectedAssignees]="selectedAssignees()"
                  [projectMembers]="projectUserOptions() || []"
                  [isProjectBound]="!!projectIdSignal()"
                  [showAssignees]="showAssigneeField()"
                  [selectedTags]="selectedTags()"
                  [availableTags]="availableTags()"
                  [showCreateNewTag]="false"
                  (assigneeAdded)="onAssigneeAdded($event)"
                  (assigneeRemoved)="onAssigneeRemoved($event)"
                  (tagAdded)="onTagAdded($event)"
                  (tagRemoved)="onTagRemoved($event)"
                  (tagCreated)="onTagCreated($event)"
                  (manageTagsClicked)="showTagManager.set(true)"
                  (tagSearchChanged)="tagError.set(null)" />
              </div>
            }
          </div>

          <!-- Sub-tasks Section -->
          @if (task() && subTasksEnabled() && !task()?.parentTaskId) {
            <div
              class="mb-8 overflow-hidden rounded-xl border border-base-content/10 bg-base-200/5">
              <div
                class="flex items-center justify-between border-b border-base-content/10 bg-base-200/30 px-4 py-2">
                <div class="flex items-center gap-2">
                  <app-icon iconCode="checklist" class="text-sm text-base-content/50" />
                  <span class="text-[10px] font-bold tracking-widest text-base-content/60 uppercase"
                    >Sub-tasks ({{ task()?.subTasks?.length || 0 }})</span
                  >
                </div>
                <button
                  type="button"
                  class="btn h-7 gap-1 text-[10px] font-bold text-primary uppercase btn-ghost btn-xs hover:bg-primary/10"
                  (click)="onAddSubTask()">
                  <app-icon iconCode="add" class="text-[14px]" />
                  Add
                </button>
              </div>

              <div class="custom-scrollbar max-h-48 divide-y divide-base-content/5 overflow-y-auto">
                @for (subTask of task()?.subTasks; track subTask.id) {
                  <div
                    class="group flex cursor-pointer items-center justify-between px-4 py-2.5 transition-colors hover:bg-base-200/50"
                    role="button"
                    tabindex="0"
                    (click)="onSubTaskClick(subTask.id)"
                    (keydown.enter)="onSubTaskClick(subTask.id)">
                    <div class="flex items-center gap-3">
                      <app-icon
                        [iconCode]="subTask.completedAt ? 'check_circle' : 'circle'"
                        [class.text-success]="!!subTask.completedAt"
                        [class.text-base-content/20]="!subTask.completedAt"
                        class="text-sm" />
                      <span
                        class="text-sm transition-colors group-hover:text-primary"
                        [class.text-base-content/40]="!!subTask.completedAt"
                        [class.line-through]="!!subTask.completedAt"
                        >{{ subTask.title }}</span
                      >
                    </div>
                    <app-icon
                      iconCode="chevron_right"
                      class="text-sm opacity-0 transition-opacity group-hover:opacity-40" />
                  </div>
                } @empty {
                  <div class="px-4 py-6 text-center">
                    <p class="text-[11px] font-medium text-base-content/30 italic">
                      No sub-tasks yet. Break this task into smaller pieces.
                    </p>
                  </div>
                }
              </div>
            </div>
          }

          <!-- Task History at the bottom -->
          @if (task()) {
            <div class="mt-8 border-t border-base-content/5 pt-8">
              <app-task-comment-feed [taskId]="task()!.id" [projectId]="projectIdSignal()" />
              <app-task-history-view [taskId]="task()!.id" />
            </div>
          }
        </div>

        <div class="flex shrink-0 items-center justify-between border-t border-base-200 px-6 py-4">
          <div class="text-[10px] font-bold tracking-widest text-base-content/30 uppercase">
            @if (task()) {
              Created by {{ task()?.createdBy }}
            }
          </div>
          <div class="flex gap-3">
            <app-button color="Ghost" size="Small" text="Cancel" (click)="cancelled.emit()" />
            @if (!readOnly()) {
              <app-button
                type="submit"
                size="Small"
                text="{{ task() ? 'Save Changes' : 'Create Task' }}"
                classes="px-6 shadow-lg shadow-primary/20"
                [disabled]="
                  taskForm.invalid ||
                  isSubmitting() ||
                  !hasRequiredCustomFields() ||
                  !hasChanges() ||
                  !hasRequiredDestinationSelection()
                "
                [loading]="isSubmitting()" />
            }
          </div>
        </div>
      </form>

      <!-- Tag Manager Modal -->
      <div class="modal modal-bottom sm:modal-middle" [class.modal-open]="showTagManager()">
        <div class="modal-box max-w-2xl bg-base-100 p-6 shadow-2xl">
          <app-tag-manager
            [tags]="availableTags()"
            [projectId]="task()?.projectId ?? undefined"
            (formChanged)="onTagFormChanged()"
            (tagCreated)="onTagCreatedFromManager($event)"
            (tagUpdated)="onTagUpdated($event.id, $event.tag)"
            (tagDeleted)="onTagDeleted($event)"
            [allowCancel]="true" />
          <div class="modal-action">
            <button class="btn btn-ghost btn-sm" (click)="showTagManager.set(false)">Close</button>
          </div>
        </div>
      </div>
    </div>
  `,
  host: {
    class: 'block h-full',
    '(keydown.control.enter)': 'onSubmit()',
    '(keydown.meta.enter)': 'onSubmit()',
    '(keydown.control.s)': '$event.preventDefault(); onSubmit()',
    '(keydown.meta.s)': '$event.preventDefault(); onSubmit()',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskForm {
  private readonly fb = inject(FormBuilder);
  private readonly taskService = inject(TaskService);
  protected readonly store = inject(TaskTrackerStore);

  /** Existing task to edit */
  readonly task = input<Task | null>(null);

  /** Pre-selected project ID */
  readonly projectId = input<number | null>(null);

  /** Pre-selected parent task ID */
  readonly parentTaskId = input<number | null>(null);

  /** Whether form should be rendered in read-only mode */
  readonly readOnly = input(false);

  /** Whether new-task destination selection is required */
  readonly destinationSelectionRequired = input(false);

  /** Emitted when the form is submitted */
  readonly submitted = output<Partial<Task>>();

  /** Emitted when the form is cancelled */
  readonly cancelled = output<void>();

  /** Emitted when the task is deleted */
  readonly deleted = output<Task>();

  /** Emitted when a sub-task is clicked */
  readonly subTaskClicked = output<number>();

  /** Emitted when the user wants to add a sub-task to this parent */
  readonly addSubTask = output<number>();

  protected readonly titleInput = viewChild<ElementRef<HTMLInputElement>>('titleInput');

  protected readonly taskForm = this.fb.group({
    title: ['', [Validators.required, Validators.maxLength(200)]],
    description: [null as JSONContent | string | null],
    dueDate: [''],
    priority: ['Medium', Validators.required],
    projectId: [null as number | null],
    status: ['To Do'],
    parentTaskId: [null as number | null],
  });

  protected readonly isSubmitting = signal(false);
  protected readonly detailsExpanded = signal(false);
  protected readonly selectedAssignees = signal<
    { userId: string; email: string; displayName: string; photoUrl?: string }[]
  >([]);
  protected readonly selectedTags = signal<Tag[]>([]);
  protected readonly tagError = signal<string | null>(null);

  protected readonly customFieldValues = signal<TaskCustomFieldValue[]>([]);
  protected readonly customFieldsTouched = signal<Set<number>>(new Set());

  protected readonly formValue = toSignal(
    this.taskForm.valueChanges.pipe(startWith(this.taskForm.value)),
  );

  protected readonly showTagManager = signal(false);
  protected readonly newTaskDestination = signal('');

  protected readonly subTasksEnabled = computed(() => {
    const projectId = this.projectIdSignal();
    if (projectId) {
      const project = this.store.projects().find((p) => p.id === Number(projectId));
      return project?.subTasksEnabled ?? false;
    }
    return true;
  });
  protected readonly subTaskAssigneesEnabled = computed(() => {
    const projectId = this.projectIdSignal();
    if (!projectId) {
      return true;
    }
    const project = this.store.projects().find((p) => p.id === Number(projectId));
    return project?.subTaskAssigneesEnabled ?? true;
  });
  protected readonly showAssigneeField = computed(() => {
    if (!this.projectIdSignal()) {
      return false;
    }
    const parentTaskId = this.formValue()?.parentTaskId ?? this.task()?.parentTaskId ?? null;
    if (!parentTaskId) {
      return true;
    }
    return this.subTaskAssigneesEnabled();
  });

  protected readonly parentTaskOptions = computed(() => {
    const currentTask = this.task();
    const projectId = this.projectIdSignal();

    return this.store
      .tasks()
      .filter(
        (t) =>
          t.id !== currentTask?.id &&
          !t.parentTaskId &&
          (projectId ? t.projectId === Number(projectId) : !t.projectId),
      );
  });

  protected readonly hasChanges = computed(() => {
    const task = this.task();
    if (!task) return true;

    const currentForm = this.formValue();
    if (!currentForm) return false;

    const titleChanged = currentForm.title !== task.title;
    const currentDescValue = currentForm.description;
    const currentDesc =
      typeof currentDescValue === 'string'
        ? currentDescValue || ''
        : currentDescValue
          ? JSON.stringify(currentDescValue)
          : '';
    const initialDesc = task.description || '';
    const descChanged = currentDesc !== initialDesc;
    const priorityChanged = currentForm.priority !== task.priority;
    const projectChanged = (currentForm.projectId ?? null) !== (task.projectId ?? null);
    const statusChanged = currentForm.status !== task.status;

    const date1 = normalizeDateOnlyString(currentForm.dueDate);
    const date2 = normalizeDateOnlyString(task.dueDate);
    const dateChanged = date1 !== date2;

    const initialAssigneeEmails = new Set(
      (task.assignees || []).map((a) => a.user.email.toLowerCase()),
    );
    const currentAssigneeEmails = new Set(
      this.selectedAssignees().map((a) => a.email.toLowerCase()),
    );
    const assigneesChanged =
      initialAssigneeEmails.size !== currentAssigneeEmails.size ||
      [...currentAssigneeEmails].some((email) => !initialAssigneeEmails.has(email));

    const initialTagIds = new Set((task.tags || []).map((t) => t.id));
    const currentTagIds = new Set(this.selectedTags().map((t) => t.id));
    const tagsChanged =
      initialTagIds.size !== currentTagIds.size ||
      [...currentTagIds].some((id) => !initialTagIds.has(id));

    // Custom fields comparison
    const initialFields = JSON.stringify(
      (task.customFieldValues || [])
        .map((v) => ({
          id: v.customFieldDefinitionId,
          text: v.textValue,
          num: v.numberValue,
          opt: v.optionId,
          bool: v.booleanValue,
        }))
        .sort((a, b) => a.id - b.id),
    );
    const currentFields = JSON.stringify(
      this.customFieldValues()
        .map((v) => ({
          id: v.customFieldDefinitionId,
          text: v.textValue,
          num: v.numberValue,
          opt: v.optionId,
          bool: v.booleanValue,
        }))
        .sort((a, b) => a.id - b.id),
    );
    const fieldsChanged = initialFields !== currentFields;

    return (
      titleChanged ||
      descChanged ||
      priorityChanged ||
      projectChanged ||
      statusChanged ||
      dateChanged ||
      assigneesChanged ||
      tagsChanged ||
      fieldsChanged
    );
  });

  protected readonly projectUserOptions = computed<UserSearchResult[] | null>(() => {
    const projects = this.store.projects();
    const projectId = this.projectIdSignal();
    if (!projectId) return null;

    const project = projects.find((p) => p.id === Number(projectId));
    if (!project) return null;

    return project.members.map((m) => m.user);
  });

  protected readonly availableTags = computed<Tag[]>(() => {
    const projectId = this.projectIdSignal();
    const projects = this.store.projects();

    if (projectId) {
      const project = projects.find((p) => p.id === Number(projectId));
      return project?.tags ?? [];
    }

    return this.store.myTags();
  });

  protected readonly canChangeProject = computed(() => {
    const task = this.task();
    if (!task || !task.projectId) return true;

    const project = this.store.projects().find((p) => p.id === task.projectId);
    return project?.currentUserRole === 'Admin';
  });

  protected readonly currentProjectName = computed(() => {
    const projectId = this.projectIdSignal();
    if (!projectId) return 'Personal Task';
    const project = this.store.projects().find((p) => p.id === Number(projectId));
    return project?.name || 'Unknown Project';
  });

  protected readonly projectCustomFields = computed(() => {
    const projectId = this.projectIdSignal();
    if (!projectId) return this.store.personalCustomFields();
    return this.store.projectCustomFields().get(Number(projectId)) ?? [];
  });

  protected readonly projectIdSignal = computed(() => this.formValue()?.projectId ?? null);

  protected readonly hasRequiredCustomFields = computed(() => {
    const fields = this.projectCustomFields();
    if (fields.length === 0) return true;
    const values = this.customFieldValues();
    return fields.every((f) => {
      if (!f.isRequired) return true;
      const val = values.find((v) => v.customFieldDefinitionId === f.id);
      if (!val) return false;

      switch (f.fieldType) {
        case 'Boolean':
          return true; // Boolean is always valid since it has a default
        case 'Text':
          return !!val.textValue?.trim();
        case 'Number':
          return val.numberValue !== undefined && val.numberValue !== null;
        case 'Dropdown':
          return !!val.optionId;
        default:
          return false;
      }
    });
  });

  protected readonly availableStatuses = computed(() => {
    const projectId = this.projectIdSignal();
    let statuses: StatusDefinition[];

    if (projectId) {
      statuses = [...(this.store.projectStatuses().get(Number(projectId)) ?? [])];
    } else {
      statuses = [...this.store.personalStatuses()];
    }

    statuses.sort((a, b) => a.sortOrder - b.sortOrder);

    const completedIndex = statuses.findIndex((s) => s.name === 'Completed');
    if (completedIndex !== -1 && completedIndex !== statuses.length - 1) {
      const [completed] = statuses.splice(completedIndex, 1);
      statuses.push(completed);
    }

    return statuses;
  });
  protected readonly destinationProjects = computed(() => this.store.projects());
  protected readonly hasRequiredDestinationSelection = computed(
    () => !this.destinationSelectionRequired() || !!this.newTaskDestination(),
  );

  private tagsLoaded = false;

  constructor() {
    effect(() => {
      if (this.detailsExpanded() && !this.projectIdSignal() && !this.tagsLoaded) {
        this.tagsLoaded = true;
        this.store.loadMyTags();
      }
    });

    effect(() => {
      const projectId = this.projectIdSignal();
      if (projectId) {
        this.store.loadProjectCustomFields(Number(projectId));
      } else {
        this.store.loadPersonalCustomFields();
      }
    });

    effect(() => {
      this.isSubmitting.set(false);
      const task = this.task();

      if (task) {
        this.taskForm.patchValue({
          title: task.title,
          description: this.parseDescription(task.description),
          dueDate: normalizeDateOnlyString(task.dueDate),
          priority: task.priority,
          projectId: task.projectId ?? null,
          status: task.status,
          parentTaskId: task.parentTaskId ?? null,
        });

        this.newTaskDestination.set(task.projectId ? `project:${task.projectId}` : 'personal');

        this.selectedAssignees.set(
          task.assignees?.map((a) => ({
            userId: a.user.id,
            email: a.user.email,
            displayName: a.user.displayName,
            photoUrl: resolvePhotoUrl(a.user.photoUrl),
          })) ?? [],
        );

        this.selectedTags.set(task.tags ?? []);
        this.customFieldValues.set(task.customFieldValues ?? []);
        this.customFieldsTouched.set(new Set());
      } else {
        this.taskForm.reset({
          priority: 'Medium',
          status: 'To Do',
          projectId: this.projectId() ?? null,
          parentTaskId: this.parentTaskId() ?? null,
        });
        if (this.destinationSelectionRequired()) {
          this.newTaskDestination.set('');
        } else {
          this.newTaskDestination.set(
            this.projectId() ? `project:${this.projectId()}` : 'personal',
          );
        }
        this.selectedAssignees.set([]);
        this.selectedTags.set([]);
        this.customFieldValues.set([]);
        this.customFieldsTouched.set(new Set());
      }

      if (this.readOnly()) {
        this.taskForm.disable({ emitEvent: false });
      } else if (task && !this.canChangeProject()) {
        this.taskForm.enable({ emitEvent: false });
        this.taskForm.get('projectId')?.disable({ emitEvent: false });
      } else {
        this.taskForm.enable({ emitEvent: false });
      }

      setTimeout(() => {
        this.titleInput()?.nativeElement.focus();
      }, 50);
    });
  }

  private parseDescription(description: string | undefined): JSONContent | string | null {
    if (!description) return null;
    if (description.startsWith('{')) {
      try {
        return JSON.parse(description);
      } catch {
        return description;
      }
    }
    return description;
  }

  protected onAssigneeAdded(member: {
    userId: string;
    email: string;
    displayName: string;
    photoUrl?: string;
  }) {
    if (this.readOnly()) {
      return;
    }
    this.selectedAssignees.update((assignees) => [
      ...assignees,
      {
        userId: member.userId,
        email: member.email,
        displayName: member.displayName,
        photoUrl: resolvePhotoUrl(member.photoUrl),
      },
    ]);
  }

  protected onAssigneeRemoved(email: string) {
    if (this.readOnly()) {
      return;
    }
    this.selectedAssignees.update((assignees) => assignees.filter((a) => a.email !== email));
  }

  protected onTagAdded(tag: Tag) {
    if (this.readOnly()) {
      return;
    }
    this.selectedTags.update((tags) => [...tags, tag]);
  }

  protected onTagRemoved(tagId: number) {
    if (this.readOnly()) {
      return;
    }
    this.selectedTags.update((tags) => tags.filter((t) => t.id !== tagId));
  }

  protected onTagCreated(name: string) {
    if (this.readOnly()) {
      return;
    }
    this.tagError.set(null);
    const lowerName = name.trim().toLowerCase();
    const projectId = this.taskForm.get('projectId')?.value;
    const colors = [
      '#ae132a',
      '#1c2b39',
      '#475d76',
      '#6e80a9',
      '#72808a',
      '#e1b74c',
      '#2563eb',
      '#10b981',
      '#f59e0b',
      '#ef4444',
    ];
    const randomColor = colors[Math.floor(Math.random() * colors.length)];

    this.store
      .createTag({
        name: lowerName,
        color: randomColor,
        projectId: projectId || undefined,
      })
      .subscribe({
        next: (newTag) => {
          this.selectedTags.update((tags) => [...tags, newTag]);
        },
        error: () => {
          this.tagError.set('Failed to create tag. Please try again.');
        },
      });
  }

  protected onTagColorChanged(event: { id: number; color: string }) {
    if (this.readOnly()) {
      return;
    }
    this.store.updateTag(event.id, { color: event.color });
    this.selectedTags.update((tags) =>
      tags.map((t) => (t.id === event.id ? { ...t, color: event.color } : t)),
    );
  }

  protected onMoveToProject(projectId: number | null, event?: Event) {
    if (this.readOnly()) {
      return;
    }
    if (event) event.stopPropagation();
    this.closeDropdown();
    setTimeout(() => {
      this.moveTaskToProject(projectId);
    }, 100);
  }

  protected onAddSubTask() {
    if (this.readOnly()) {
      return;
    }
    const task = this.task();
    if (task) {
      this.addSubTask.emit(task.id);
    }
  }

  protected onSubTaskClick(subTaskId: number) {
    this.subTaskClicked.emit(subTaskId);
  }

  protected moveTaskToProject(projectId: number | null) {
    if (this.readOnly()) return;
    if (!this.canChangeProject()) return;

    if (this.taskForm.get('projectId')?.value === projectId) {
      return;
    }

    const isPersonalTask = projectId === null;
    const targetProjectName = isPersonalTask
      ? 'Personal Task'
      : this.store.projects().find((p) => p.id === projectId)?.name || 'Project';

    let confirmMessage = `Are you sure you want to move this task to ${targetProjectName}?`;
    if (isPersonalTask && this.selectedAssignees().length > 0) {
      confirmMessage +=
        '\n\nNote: All current assignees will be removed as personal tasks cannot have assignees.';
    }

    if (!confirm(confirmMessage)) {
      return;
    }

    if (isPersonalTask) {
      this.selectedAssignees.set([]);
      this.taskForm.patchValue({ projectId: null });
      if (this.task()) {
        this.onSubmit();
      }
    } else {
      const targetProject = this.store.projects().find((p) => p.id === projectId);
      if (targetProject) {
        const currentAssignees = this.selectedAssignees();
        const existingMemberEmails = new Set(
          targetProject.members.map((m) => m.user.email.toLowerCase()),
        );

        const unauthorizedAssignees = currentAssignees.filter(
          (a) => !existingMemberEmails.has(a.email.toLowerCase()),
        );

        if (unauthorizedAssignees.length > 0) {
          const names = unauthorizedAssignees.map((a) => a.displayName).join(', ');
          const message = `The following assignees do not have access to "${targetProject.name}":\n\n${names}\n\nWould you like to add them to "${targetProject.name}"? (Selecting "No" will remove them from the task)`;

          if (confirm(message)) {
            const additions = unauthorizedAssignees.map((user) =>
              this.store.addProjectMember(projectId, {
                userId: user.userId,
                email: user.email,
                displayName: user.displayName,
                role: 'User',
              }),
            );

            forkJoin(additions).subscribe(() => {
              this.taskForm.patchValue({ projectId });
              if (this.task()) {
                this.onSubmit();
              }
            });
          } else {
            this.selectedAssignees.update((assignees) =>
              assignees.filter((a) => !unauthorizedAssignees.some((u) => u.email === a.email)),
            );
            this.taskForm.patchValue({ projectId });
            if (this.task()) {
              this.onSubmit();
            }
          }
        } else {
          this.taskForm.patchValue({ projectId });
          if (this.task()) {
            this.onSubmit();
          }
        }
      }
    }
  }

  protected closeDropdown() {
    const activeElement = document.activeElement as HTMLElement;
    if (activeElement) {
      activeElement.blur();
    }
  }

  protected toggleStatus() {
    if (this.readOnly()) {
      return;
    }
    const currentStatus = this.taskForm.get('status')?.value;
    const firstStatus =
      this.availableStatuses().find((s) => s.name !== 'Completed')?.name ?? 'To Do';
    const newStatus = currentStatus === 'Completed' ? firstStatus : 'Completed';
    this.taskForm.patchValue({ status: newStatus });
  }

  protected onCustomFieldValueChange(definitionId: number, value: TaskCustomFieldValue | null) {
    if (this.readOnly()) {
      return;
    }
    if (!value) return;

    this.customFieldValues.update((values) => {
      const existingIndex = values.findIndex((v) => v.customFieldDefinitionId === definitionId);
      const newValues = [...values];

      const mergedValue = {
        ...value,
        customFieldDefinitionId: definitionId,
      };

      if (existingIndex >= 0) {
        newValues[existingIndex] = mergedValue;
      } else {
        newValues.push(mergedValue);
      }

      return newValues;
    });

    this.customFieldsTouched.update((touched) => {
      const newTouched = new Set(touched);
      newTouched.add(definitionId);
      return newTouched;
    });
  }

  protected onAddCustomFieldOption(definitionId: number, optionValue: string) {
    if (this.readOnly()) {
      return;
    }
    const projectId = this.projectIdSignal();
    this.store
      .addCustomFieldOption(definitionId, projectId ? Number(projectId) : null, optionValue)
      .subscribe();
  }

  protected validateCustomFields(): boolean {
    return this.hasRequiredCustomFields();
  }

  protected getCustomFieldValue(definitionId: number): TaskCustomFieldValue | null {
    return this.customFieldValues().find((v) => v.customFieldDefinitionId === definitionId) ?? null;
  }

  protected hasCustomFieldValue(definitionId: number): boolean {
    const val = this.customFieldValues().find((v) => v.customFieldDefinitionId === definitionId);
    if (!val) return false;

    const field = this.projectCustomFields().find((f) => f.id === definitionId);
    if (!field) return false;

    switch (field.fieldType) {
      case 'Boolean':
        return true;
      case 'Text':
        return !!val.textValue?.trim();
      case 'Number':
        return val.numberValue !== undefined && val.numberValue !== null;
      case 'Dropdown':
        return !!val.optionId;
      default:
        return false;
    }
  }

  protected onSubmit() {
    if (this.readOnly()) {
      return;
    }
    if (this.destinationSelectionRequired() && !this.newTaskDestination()) {
      return;
    }
    if (this.taskForm.invalid || !this.hasRequiredCustomFields()) {
      this.projectCustomFields().forEach((f) => {
        if (f.isRequired) {
          this.customFieldsTouched.update((touched) => {
            const newTouched = new Set(touched);
            newTouched.add(f.id);
            return newTouched;
          });
        }
      });
      return;
    }

    this.isSubmitting.set(true);
    const formValue = this.taskForm.value;

    const result: Partial<Task> = {
      title: formValue.title!,
      description:
        typeof formValue.description === 'string'
          ? formValue.description
          : formValue.description
            ? JSON.stringify(formValue.description)
            : undefined,
      dueDate: toNoonIsoDateString(formValue.dueDate) ?? undefined,
      priority: formValue.priority as Task['priority'],
      projectId: formValue.projectId ?? undefined,
      status: formValue.status as Task['status'],
      parentTaskId: formValue.parentTaskId ?? undefined,
      assignees: formValue.projectId
        ? this.selectedAssignees().map(
            (a) =>
              ({
                user: {
                  id: a.userId,
                  email: a.email,
                  displayName: a.displayName,
                },
              }) as TaskAssignee,
          )
        : [],
      tags: this.selectedTags(),
      customFieldValues: this.customFieldValues(),
    };

    this.submitted.emit(result);
  }

  protected onTagFormChanged() {
    this.tagError.set(null);
  }

  protected onTagCreatedFromManager(tag: Partial<Tag>) {
    if (this.readOnly()) {
      return;
    }
    this.store.createTag(tag).subscribe((newTag) => {
      this.selectedTags.update((tags) => [...tags, newTag]);
    });
  }

  protected onTagUpdated(id: number, tag: Partial<Tag>) {
    if (this.readOnly()) {
      return;
    }
    this.store.updateTag(id, tag).subscribe((updatedTag) => {
      this.selectedTags.update((tags) =>
        tags.map((t) => (t.id === updatedTag.id ? updatedTag : t)),
      );
    });
  }

  protected onTagDeleted(tagId: number) {
    if (this.readOnly()) {
      return;
    }
    const projectId = this.projectIdSignal();
    this.store.deleteTag(tagId, projectId ? Number(projectId) : undefined).subscribe(() => {
      this.selectedTags.update((tags) => tags.filter((t) => t.id !== tagId));
    });
  }

  protected onNewTaskDestinationChanged(event: Event) {
    if (this.readOnly()) {
      return;
    }
    const value = (event.target as HTMLSelectElement).value;
    this.newTaskDestination.set(value);
    if (!value) {
      this.taskForm.patchValue({ projectId: null });
      return;
    }
    if (value === 'personal') {
      this.taskForm.patchValue({ projectId: null });
      return;
    }
    const projectIdValue = Number(value.replace('project:', ''));
    this.taskForm.patchValue({
      projectId: Number.isNaN(projectIdValue) ? null : projectIdValue,
    });
  }
}
