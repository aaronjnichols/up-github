import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  OnDestroy,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { JSONContent } from '@tiptap/core';
import { forkJoin, map, startWith } from 'rxjs';

import { Button } from 'app/components/button/button';
import { DropDown } from 'app/components/dropdown/dropdown';
import { Icon } from 'app/components/icon/icon';
import {
  RichTextEditor,
  type RichTextToolbarConfig,
} from 'app/components/rich-text-editor/rich-text-editor';
import { ToastService } from 'app/components/toast/toast.service';
import { MemberPicker } from 'app/components/user/member-picker/member-picker';
import { SingleUserPicker } from 'app/components/user/single-user-picker/single-user-picker';
import { TaskTrackerStore } from '../../services/store';
import {
  isTaskDueDateOverdue,
  normalizeDateOnlyString,
  toNoonIsoDateString,
} from '../../utils/date-utils';
import { resolvePhotoUrl } from '../../utils/photo-utils';
import { TaskCustomFieldValue } from '../../viewmodels/custom-field';
import {
  StatusDefinition,
  Tag,
  Task,
  TaskAssignee,
  TaskAttachment,
  UserSearchResult,
} from '../../viewmodels/task';
import { CustomFieldInput } from '../custom-field-input/custom-field-input';
import { TagManager } from '../tag-manager/tag-manager';
import { TagPicker } from '../tag-picker/tag-picker';
import { TaskCommentFeed } from '../task-comment-feed/task-comment-feed';
import { TaskAttachmentsModal } from './task-attachments-modal';
import { TaskEditorDraftStore } from './task-editor-draft-store';
import { TaskFormHeader } from './task-form-header';
import { TaskHistoryView } from './task-history-view';
import { TaskSubTasksPanel } from './task-sub-tasks-panel';

const TASK_DESCRIPTION_RICH_TEXT_TOOLBAR_CONFIG: RichTextToolbarConfig = {
  textColor: false,
  textOpacity: false,
  fontSize: false,
  undo: false,
  redo: false,
};

type TaskFormUser = {
  userId: string;
  email: string;
  displayName: string;
  photoUrl?: string;
};

type ImmediateTaskState = {
  status: string;
  priority: string;
  dueDate: string;
  requestor: TaskFormUser | null;
  requestorEmail: string;
  assignees: TaskFormUser[];
  tags: Tag[];
};

export type TaskFormDraft = {
  title: string;
  description: JSONContent | string | null;
  dueDate: string;
  priority: string;
  projectId: number | null;
  status: string;
  parentTaskId: number | null;
  requestor: TaskFormUser | null;
  requestorEmail: string;
  assignees: TaskFormUser[];
  tags: Tag[];
  customFieldValues: TaskCustomFieldValue[];
  customFieldsTouched: number[];
  newTaskDestination: string;
  detailsExpanded: boolean;
  sidebarVisible: boolean;
};

@Component({
  selector: 'app-task-form',
  imports: [
    Button,
    CommonModule,
    CustomFieldInput,
    DropDown,
    Icon,
    MemberPicker,
    ReactiveFormsModule,
    RichTextEditor,
    SingleUserPicker,
    TagManager,
    TagPicker,
    TaskAttachmentsModal,
    TaskCommentFeed,
    TaskFormHeader,
    TaskHistoryView,
    TaskSubTasksPanel,
  ],
  styles: [
    `
      .custom-scrollbar {
        scrollbar-width: thin;
        scrollbar-color: oklch(var(--bc) / 0.1) transparent;
      }
      .custom-scrollbar::-webkit-scrollbar {
        width: 6px;
      }
      .custom-scrollbar::-webkit-scrollbar-track {
        background: transparent;
      }
      .custom-scrollbar::-webkit-scrollbar-thumb {
        background-color: oklch(var(--bc) / 0.15);
        border-radius: 12px;
      }
      .custom-scrollbar::-webkit-scrollbar-thumb:hover {
        background-color: oklch(var(--bc) / 0.25);
      }
      .sidebar-label {
        display: flex;
        align-items: center;
        gap: 0.5rem;
        font-size: 0.7rem;
        font-weight: 700;
        color: oklch(var(--bc) / 0.45);
        text-transform: uppercase;
        letter-spacing: 0.08em;
        margin-bottom: 0.5rem;
      }
      .sidebar-value {
        margin-bottom: 1.5rem;
      }
      .sidebar-scroll {
        scrollbar-width: thin;
        scrollbar-color: oklch(var(--bc) / 0.08) transparent;
      }
      .sidebar-scroll::-webkit-scrollbar {
        width: 4px;
      }
      .sidebar-scroll::-webkit-scrollbar-track {
        background: transparent;
      }
      .sidebar-scroll::-webkit-scrollbar-thumb {
        background-color: oklch(var(--bc) / 0.1);
        border-radius: 10px;
      }
    `,
  ],
  template: `
    <div
      class="relative flex h-full flex-col overflow-hidden bg-base-100 font-sans text-base-content selection:bg-primary/20">
      <form [formGroup]="taskForm" (ngSubmit)="onSubmit()" class="flex h-full flex-col">
        <!-- Main Scrollable Content Area -->
        <div class="flex min-h-0 flex-1 flex-col" [class.lg:flex-row]="!stackedLayout()">
          <!-- Left Side: Main Content -->
          <div
            class="custom-scrollbar h-full min-h-0 flex-1 overflow-y-auto px-4 pt-2 pb-24 md:px-4"
            [class.lg:px-4]="!stackedLayout()"
            [class.lg:px-4]="stackedLayout()">
            <app-task-form-header
              [task]="task()"
              [status]="taskForm.get('status')?.value ?? 'To Do'"
              [projectName]="currentProjectName()"
              [parentTaskTitle]="parentTaskBreadcrumbTitle()"
              [showParentTaskBreadcrumb]="showParentTaskBreadcrumb()"
              [canChangeProject]="canChangeProject()"
              [isSubmitting]="isSubmitting()"
              [readOnly]="readOnly()"
              [subTasksEnabled]="subTasksEnabled()"
              [hasSubTasks]="(task()?.subTasks?.length ?? 0) > 0"
              [parentTaskOptions]="parentTaskOptions()"
              [currentParentTaskId]="formValue()?.parentTaskId ?? null"
              [sidebarVisible]="sidebarVisible()"
              [showCloseButton]="!stackedLayout()"
              [showSidebarToggle]="!stackedLayout()"
              (closeRequested)="cancelled.emit()"
              (sidebarToggle)="onSidebarToggle()"
              (moveProject)="onMoveToProject($event)"
              (parentTaskChanged)="taskForm.patchValue({ parentTaskId: $event })"
              (parentTaskClicked)="onParentTaskClicked($event)"
              (delete)="deleted.emit(task()!)" />

            @if (!task() && effectiveDestinationSelectionRequired()) {
              <div class="mb-8 flex items-center gap-3 border-b border-base-200 pb-4">
                <app-icon iconCode="folder_open" class="text-[18px] text-base-content/40" />
                <select
                  id="newTaskDestination"
                  class="select w-full max-w-xs select-ghost select-sm font-medium text-base-content/80 hover:bg-base-200/50 focus:bg-base-200/50 focus:ring-0 focus:outline-none"
                  [value]="newTaskDestination()"
                  [disabled]="readOnly()"
                  (change)="onNewTaskDestinationChanged($event)">
                  <option value="" disabled>Select destination (Project or Personal)</option>
                  <option value="personal">Personal Task</option>
                  @for (project of destinationProjects(); track project.id) {
                    <option [value]="'project:' + project.id">{{ project.name }}</option>
                  }
                </select>
              </div>
            }

            <div class="mb-4">
              <input
                #titleInput
                type="text"
                formControlName="title"
                placeholder="Task title"
                class="w-full bg-transparent py-1 text-2xl font-bold tracking-tight text-base-content placeholder:text-base-content/25 focus:outline-none"
                [class.text-error]="
                  taskForm.get('title')?.invalid && taskForm.get('title')?.touched
                " />
            </div>

            <div class="mb-4">
              <app-rich-text-editor
                formControlName="description"
                placeholder="Add more detail to this task..."
                [minHeight]="200"
                [toolbarConfig]="descriptionToolbarConfig"
                class="border-none"
                [control]="$any(taskForm.get('description'))" />
            </div>

            @if (stackedLayout()) {
              <section class="mb-4 rounded-xl border border-base-200/70 bg-base-100/30 p-3">
                <div class="grid grid-cols-1 gap-3">
                  <app-dropdown
                    [items]="filteredStatuses()"
                    [selectedItem]="currentStatusObject()"
                    (selectionChange)="onStatusSelected($event)"
                    [controlSize]="34"
                    [itemSize]="36"
                    [clearable]="false"
                    class="w-full">
                    <ng-template #selected let-status>
                      <div class="flex items-center gap-2">
                        <div
                          class="h-2 w-2 rounded-full"
                          [style.background-color]="status?.color || '#ccc'"></div>
                        <span class="text-[13px] font-semibold">{{
                          status?.name || 'Select Status'
                        }}</span>
                      </div>
                    </ng-template>
                    <ng-template #item let-status>
                      <div class="flex items-center gap-2 px-3 py-1.5">
                        <div
                          class="h-2 w-2 rounded-full"
                          [style.background-color]="status.color"></div>
                        <span class="text-[13px] font-medium">{{ status.name }}</span>
                      </div>
                    </ng-template>
                  </app-dropdown>

                  @if (showAssigneeField()) {
                    <app-member-picker
                      [members]="selectedAssignees()"
                      [userOptions]="projectUserOptions() || []"
                      [onlyShowOptions]="!!projectIdSignal()"
                      (memberAdded)="onAssigneeAdded($any($event))"
                      (memberRemoved)="onAssigneeRemoved($any($event))" />
                  } @else {
                    <div
                      class="rounded-xl border border-base-200/60 bg-base-100/40 px-3 py-2 text-center text-[12px] text-base-content/45 italic">
                      Select a project to assign users
                    </div>
                  }

                  <div>
                    <div class="sidebar-label">
                      <app-icon iconCode="person_search" class="text-[14px]" />
                      Requestor
                    </div>
                    <div class="space-y-3">
                      @if (externalRequestorEmail(); as requestorEmail) {
                        <div
                          class="flex items-center justify-between gap-3 rounded-xl border border-base-200/70 bg-base-100 px-3 py-2">
                          <div class="flex min-w-0 items-center gap-3">
                            <div
                              class="flex h-7 w-7 shrink-0 items-center justify-center rounded-full bg-base-200 text-base-content/55">
                              <app-icon iconCode="alternate_email" [size]="16" />
                            </div>
                            <div class="min-w-0">
                              <div class="truncate text-sm font-semibold">
                                {{ requestorEmail }}
                              </div>
                            </div>
                          </div>
                          @if (!readOnly()) {
                            <button
                              type="button"
                              class="flex h-6 w-6 shrink-0 items-center justify-center rounded-full text-base-content/45 transition-colors hover:bg-error hover:text-error-content"
                              (click)="clearRequestorSelection()">
                              <app-icon iconCode="close" [size]="16" />
                            </button>
                          }
                        </div>
                      } @else {
                        <app-single-user-picker
                          [excludeEmails]="requestorExcludeEmails()"
                          [modulePath]="'task-tracker'"
                          [placeholder]="'Search requestor...'"
                          [readOnly]="readOnly()"
                          [value]="selectedRequestorUser()"
                          (cleared)="clearRequestorSelection()"
                          (userSelected)="onRequestorSelected($event)" />
                      }
                    </div>
                  </div>

                  <div class="grid grid-cols-2 gap-3">
                    <div>
                      <label class="sidebar-label" for="task-priority-mobile"
                        ><app-icon iconCode="flag" class="text-[14px]" /> Priority</label
                      >
                      <select
                        id="task-priority-mobile"
                        formControlName="priority"
                        class="select h-9 min-h-0 w-full rounded-lg border-base-200 bg-base-100 select-sm text-[13px] font-semibold hover:border-base-300 focus:ring-0">
                        <option value="Low">Low</option>
                        <option value="Medium">Medium</option>
                        <option value="High">High</option>
                      </select>
                    </div>
                    <div>
                      <label class="sidebar-label" for="task-due-date-mobile"
                        ><app-icon iconCode="calendar_today" class="text-[14px]" /> Due Date</label
                      >
                      <input
                        id="task-due-date-mobile"
                        type="date"
                        formControlName="dueDate"
                        class="input input-sm h-9 min-h-0 w-full rounded-lg border-base-200 bg-base-100 text-[13px] font-semibold hover:border-base-300 focus:ring-0"
                        [style.color]="isDueDateOverdue() ? 'var(--color-atwell-red)' : null" />
                    </div>
                  </div>

                  <div>
                    <div class="sidebar-label">
                      <app-icon iconCode="label_outline" class="text-[14px]" />
                      Tags
                    </div>
                    <app-tag-picker
                      [tags]="selectedTags()"
                      [availableTags]="availableTags()"
                      [showCreateNew]="false"
                      (tagAdded)="onTagAddedEvent($event)"
                      (tagRemoved)="onTagRemovedEvent($event)"
                      (tagCreated)="onTagCreatedEvent($event)"
                      (createNewClicked)="showTagManager.set(true)"
                      (searchChanged)="tagError.set(null)" />
                  </div>

                  @for (field of projectCustomFields(); track field.id) {
                    <div>
                      <app-custom-field-input
                        [field]="field"
                        [value]="getCustomFieldValue(field.id)"
                        [touched]="customFieldsTouched().has(field.id)"
                        (valueChange)="onCustomFieldValueChange(field.id, $event)" />
                    </div>
                  }

                  @if (task()) {
                    <div class="border-t border-base-200 pt-3">
                      <div class="sidebar-label mb-3 flex items-center gap-2">
                        <app-icon iconCode="attach_file" class="text-[14px]" />
                        Attachments
                      </div>
                      <button
                        type="button"
                        class="flex w-full items-center justify-between rounded-xl border border-base-200/70 bg-base-100 px-3 py-3 text-left transition hover:border-base-300 hover:bg-base-200/30"
                        (click)="showAttachmentsManager.set(true)">
                        <div>
                          <div class="text-sm font-semibold text-base-content">
                            {{ readOnly() ? 'View Attachments' : 'Manage Attachments' }}
                          </div>
                          <div class="text-xs text-base-content/45">
                            {{
                              attachments().length > 0
                                ? attachments().length +
                                  (attachments().length === 1 ? ' attachment' : ' attachments')
                                : 'No attachments yet'
                            }}
                          </div>
                        </div>
                        <app-icon iconCode="chevron_right" class="text-base-content/35" />
                      </button>
                    </div>
                  }
                </div>
              </section>
            }

            @if (
              task() &&
              !task()?.parentTaskId &&
              (subTasksEnabled() || (task()?.subTasks?.length ?? 0) > 0)
            ) {
              <app-task-sub-tasks-panel
                [subTasks]="task()?.subTasks ?? []"
                [canAddSubTasks]="subTasksEnabled()"
                [readOnly]="readOnly()"
                (addSubTaskClicked)="onAddSubTask()"
                (subTaskClicked)="onSubTaskClick($event)" />
            }

            @if (task()) {
              <app-task-comment-feed [taskId]="task()!.id" [projectId]="projectIdSignal()" />
              <app-task-history-view
                [taskId]="task()!.id"
                [taskVersion]="taskWithAttachmentOverrides()" />
            }
          </div>

          <!-- Right Side: Metadata Sidebar -->
          @if (!stackedLayout()) {
            <div
              class="bg-base-50/10 h-full shrink-0 overflow-hidden border-l border-base-200 transition-all duration-300"
              [class.w-0]="!sidebarVisible()"
              [class.opacity-0]="!sidebarVisible()"
              [class.invisible]="!sidebarVisible()"
              [class.border-l-0]="!sidebarVisible()"
              [class.w-full]="sidebarVisible()"
              [class.lg:w-[250px]]="sidebarVisible()">
              <div class="sidebar-scroll h-full overflow-y-auto px-4">
                <div class="mb-6 flex items-center justify-end">
                  <button
                    type="button"
                    class="btn btn-circle text-base-content/30 btn-ghost btn-xs hover:bg-base-200 hover:text-base-content/70"
                    (click)="sidebarVisible.set(false)">
                    <app-icon iconCode="chevron_right" class="text-xl" />
                  </button>
                </div>

                <div class="sidebar-value">
                  <div class="py-1">
                    <app-dropdown
                      [items]="filteredStatuses()"
                      [selectedItem]="currentStatusObject()"
                      (selectionChange)="onStatusSelected($event)"
                      [controlSize]="36"
                      [itemSize]="36"
                      [clearable]="false"
                      class="w-full">
                      <ng-template #selected let-status>
                        <div class="flex items-center gap-2">
                          <div
                            class="h-2 w-2 rounded-full"
                            [style.background-color]="status?.color || '#ccc'"></div>
                          <span class="text-[13px] font-semibold">{{
                            status?.name || 'Select Status'
                          }}</span>
                        </div>
                      </ng-template>
                      <ng-template #item let-status>
                        <div class="flex items-center gap-2 px-3 py-1.5">
                          <div
                            class="h-2 w-2 rounded-full"
                            [style.background-color]="status.color"></div>
                          <span class="text-[13px] font-medium">{{ status.name }}</span>
                        </div>
                      </ng-template>
                    </app-dropdown>
                  </div>
                </div>

                <div class="sidebar-value">
                  @if (showAssigneeField()) {
                    <app-member-picker
                      [members]="selectedAssignees()"
                      [userOptions]="projectUserOptions() || []"
                      [onlyShowOptions]="!!projectIdSignal()"
                      (memberAdded)="onAssigneeAdded($any($event))"
                      (memberRemoved)="onAssigneeRemoved($any($event))" />
                  } @else {
                    <div
                      class="rounded-xl border border-base-200/60 bg-base-100/40 p-3 shadow-sm transition-all hover:border-base-300 hover:bg-base-100/60">
                      <div class="py-2 text-center text-[13px] text-base-content/40 italic">
                        Select a project to assign users
                      </div>
                    </div>
                  }
                </div>

                <div class="sidebar-value">
                  <div class="sidebar-label">
                    <app-icon iconCode="person_search" class="text-[14px]" />
                    Requestor
                  </div>
                  <div class="space-y-3">
                    @if (externalRequestorEmail(); as requestorEmail) {
                      <div
                        class="flex items-center justify-between gap-3 rounded-xl border border-base-200/70 bg-base-100 px-3 py-2">
                        <div class="flex min-w-0 items-center gap-3">
                          <div
                            class="flex h-7 w-7 shrink-0 items-center justify-center rounded-full bg-base-200 text-base-content/55">
                            <app-icon iconCode="alternate_email" [size]="16" />
                          </div>
                          <div class="min-w-0">
                            <div class="truncate text-sm font-semibold">
                              {{ requestorEmail }}
                            </div>
                          </div>
                        </div>
                        @if (!readOnly()) {
                          <button
                            type="button"
                            class="flex h-6 w-6 shrink-0 items-center justify-center rounded-full text-base-content/45 transition-colors hover:bg-error hover:text-error-content"
                            (click)="clearRequestorSelection()">
                            <app-icon iconCode="close" [size]="16" />
                          </button>
                        }
                      </div>
                    } @else {
                      <app-single-user-picker
                        [excludeEmails]="requestorExcludeEmails()"
                        [modulePath]="'task-tracker'"
                        [placeholder]="'Search requestor...'"
                        [readOnly]="readOnly()"
                        [value]="selectedRequestorUser()"
                        (cleared)="clearRequestorSelection()"
                        (userSelected)="onRequestorSelected($event)" />
                    }
                  </div>
                </div>

                <div class="sidebar-value">
                  <label class="sidebar-label" for="task-priority-sidebar"
                    ><app-icon iconCode="flag" class="text-[14px]" /> Priority</label
                  >
                  <select
                    id="task-priority-sidebar"
                    formControlName="priority"
                    class="select h-9 min-h-0 w-full rounded-lg border-base-200 bg-base-100 select-sm text-[13px] font-semibold hover:border-base-300 focus:ring-0">
                    <option value="Low">Low</option>
                    <option value="Medium">Medium</option>
                    <option value="High">High</option>
                  </select>
                </div>

                <div class="sidebar-value">
                  <label class="sidebar-label" for="task-due-date-sidebar"
                    ><app-icon iconCode="calendar_today" class="text-[14px]" /> Due Date</label
                  >
                  <input
                    id="task-due-date-sidebar"
                    type="date"
                    formControlName="dueDate"
                    class="input input-sm h-9 min-h-0 w-full rounded-lg border-base-200 bg-base-100 text-[13px] font-semibold hover:border-base-300 focus:ring-0"
                    [style.color]="isDueDateOverdue() ? 'var(--color-atwell-red)' : null" />
                </div>

                <div class="sidebar-value">
                  <div class="sidebar-label">
                    <app-icon iconCode="label_outline" class="text-[14px]" />
                    Tags
                  </div>
                  <app-tag-picker
                    [tags]="selectedTags()"
                    [availableTags]="availableTags()"
                    [showCreateNew]="false"
                    (tagAdded)="onTagAddedEvent($event)"
                    (tagRemoved)="onTagRemovedEvent($event)"
                    (tagCreated)="onTagCreatedEvent($event)"
                    (createNewClicked)="showTagManager.set(true)"
                    (searchChanged)="tagError.set(null)" />
                </div>

                @for (field of projectCustomFields(); track field.id) {
                  <div class="sidebar-value">
                    <app-custom-field-input
                      [field]="field"
                      [value]="getCustomFieldValue(field.id)"
                      [touched]="customFieldsTouched().has(field.id)"
                      (valueChange)="onCustomFieldValueChange(field.id, $event)" />
                  </div>
                }

                @if (task()) {
                  <div class="sidebar-value">
                    <div class="sidebar-label mb-5 flex items-center gap-2">
                      <app-icon iconCode="attach_file" class="text-[14px]" />
                      Attachments
                    </div>
                    <button
                      type="button"
                      class="flex w-full items-center justify-between rounded-xl border border-base-200/70 bg-base-100 px-3 py-3 text-left transition hover:border-base-300 hover:bg-base-200/30"
                      (click)="showAttachmentsManager.set(true)">
                      <div>
                        <div class="text-sm font-semibold text-base-content">
                          {{ readOnly() ? 'View Attachments' : 'Manage Attachments' }}
                        </div>
                        <div class="text-xs text-base-content/45">
                          {{
                            attachments().length > 0
                              ? attachments().length +
                                (attachments().length === 1 ? ' attachment' : ' attachments')
                              : 'No attachments yet'
                          }}
                        </div>
                      </div>
                      <app-icon iconCode="chevron_right" class="text-base-content/35" />
                    </button>
                  </div>
                }
              </div>
            </div>
          }
        </div>

        <!-- Sticky Footer -->
        <div
          class="absolute right-0 bottom-0 left-0 z-20 flex shrink-0 items-center justify-end border-t border-base-200 bg-base-100/90 px-4 pt-4 pb-2 backdrop-blur-xl">
          <div class="flex items-center gap-2">
            <app-button color="Ghost" size="Small" text="Cancel" (click)="cancelled.emit()" />
            @if (!readOnly()) {
              <app-button
                type="submit"
                size="Small"
                color="Primary"
                classes="btn-soft"
                text="{{ task() ? 'Save Changes' : 'Create Task' }}"
                classes="px-6 font-bold transition-transform active:scale-95"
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

      <div class="modal modal-bottom sm:modal-middle" [class.modal-open]="showTagManager()">
        <div class="modal-box max-w-2xl overflow-hidden rounded-xl bg-base-100 p-0 shadow-2xl">
          <div
            class="bg-base-50 flex items-center justify-between border-b border-base-200 px-6 py-4">
            <h3 class="text-sm font-semibold text-base-content/80">Manage Tags</h3>
            <button
              class="btn btn-circle text-base-content/50 btn-ghost transition-colors btn-xs hover:text-base-content"
              (click)="showTagManager.set(false)">
              <app-icon iconCode="close" class="text-[18px]" />
            </button>
          </div>
          <div class="p-6">
            <app-tag-manager
              [tags]="availableTags()"
              [projectId]="task()?.projectId ?? undefined"
              (formChanged)="onTagFormChanged()"
              (tagCreated)="onTagCreatedFromManager($event)"
              (tagUpdated)="onTagUpdated($event.id, $event.tag)"
              (tagDeleted)="onTagDeleted($event)"
              [allowCancel]="true" />
            <div class="modal-action mt-6">
              <button
                class="btn text-[13px] font-medium btn-ghost btn-sm"
                (click)="showTagManager.set(false)">
                Close
              </button>
            </div>
          </div>
        </div>
        <button
          type="button"
          aria-label="Close tag manager"
          class="modal-backdrop bg-base-content/10 backdrop-blur-[2px]"
          (click)="showTagManager.set(false)"
          (keydown.enter)="showTagManager.set(false)"
          (keydown.space)="showTagManager.set(false)"></button>
      </div>

      @if (task()) {
        <app-task-attachments-modal
          [(visible)]="showAttachmentsManager"
          [taskId]="task()!.id"
          [attachments]="attachments()"
          [readOnly]="readOnly()"
          (attachmentsChanged)="onAttachmentsChanged($event)" />
      }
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
export class TaskForm implements OnDestroy {
  private readonly fb = inject(FormBuilder);
  private readonly taskEditorDraftStore = inject(TaskEditorDraftStore, { optional: true });
  private readonly destroyRef = inject(DestroyRef);
  private readonly toastService = inject(ToastService);
  private immediatePersistenceDepth = 0;
  protected readonly store = inject(TaskTrackerStore);

  /** Existing task to edit */
  readonly task = input<Task | null>(null);

  /** Pre-selected project ID */
  readonly projectId = input<number | null>(null);

  /** Pre-selected parent task ID */
  readonly parentTaskId = input<number | null>(null);

  /** Whether the parent task is currently open in another panel */
  readonly parentTaskOpen = input(false);

  /** Whether form should be rendered in read-only mode */
  readonly readOnly = input(false);

  /** Draft state to restore when the editor remounts */
  readonly initialDraft = input<TaskFormDraft | null>(null);

  /** Whether new-task destination selection is required */
  readonly destinationSelectionRequired = input(false);

  /** Whether to use stacked condensed metadata layout */
  readonly stackedLayout = input(false);

  /** Whether the metadata sidebar should be visible by default */
  readonly defaultSidebarVisible = input(true);

  /** Emitted when the form is submitted */
  readonly submitted = output<Partial<Task>>();

  /** Emitted when the form is cancelled */
  readonly cancelled = output<void>();

  /** Emitted when the task is deleted */
  readonly deleted = output<Task>();

  /** Emitted whenever the current draft changes */
  readonly draftChange = output<TaskFormDraft | null>();

  /** Emitted when a sub-task is clicked */
  readonly subTaskClicked = output<number>();

  /** Emitted when the parent breadcrumb is clicked */
  readonly parentTaskClicked = output<number>();

  /** Emitted when the user wants to add a sub-task to this parent */
  readonly addSubTask = output<number>();

  protected readonly titleInput = viewChild<ElementRef<HTMLInputElement>>('titleInput');

  protected readonly taskForm = this.fb.group({
    title: ['', [Validators.required, Validators.maxLength(200)]],
    description: [null as JSONContent | string | null],
    dueDate: [''],
    priority: ['Medium', Validators.required],
    projectId: [null as number | null],
    requestorEmail: ['', Validators.email],
    status: ['To Do'],
    parentTaskId: [null as number | null],
  });

  protected readonly isSubmitting = signal(false);
  protected readonly detailsExpanded = signal(false);
  protected readonly selectedRequestor = signal<{
    userId: string;
    email: string;
    displayName: string;
    photoUrl?: string;
  } | null>(null);
  protected readonly selectedAssignees = signal<
    { userId: string; email: string; displayName: string; photoUrl?: string }[]
  >([]);
  protected readonly sidebarVisible = signal(true);
  protected readonly selectedTags = signal<Tag[]>([]);
  protected readonly tagError = signal<string | null>(null);

  protected readonly customFieldValues = signal<TaskCustomFieldValue[]>([]);
  protected readonly customFieldsTouched = signal<Set<number>>(new Set());
  protected readonly initialTaskSnapshot = signal<string | null>(null);
  protected readonly persistedImmediateTaskState = signal<ImmediateTaskState | null>(null);
  protected readonly descriptionToolbarConfig = TASK_DESCRIPTION_RICH_TEXT_TOOLBAR_CONFIG;

  protected readonly formValue = toSignal(
    this.taskForm.valueChanges.pipe(
      startWith(this.taskForm.getRawValue()),
      map(() => this.taskForm.getRawValue()),
    ),
  );

  protected readonly showTagManager = signal(false);
  protected readonly showAttachmentsManager = signal(false);
  protected readonly newTaskDestination = signal('');
  protected readonly localAttachments = signal<TaskAttachment[] | null>(null);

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
  protected readonly currentTaskSnapshot = computed(() => {
    if (!this.task()) {
      return null;
    }
    const currentForm = this.formValue();
    if (!currentForm) {
      return null;
    }
    return this.serializeTaskSnapshot(currentForm);
  });

  protected readonly hasChanges = computed(() => {
    const task = this.task();
    if (!task) return true;
    const initialSnapshot = this.initialTaskSnapshot();
    const currentSnapshot = this.currentTaskSnapshot();
    if (!initialSnapshot || !currentSnapshot) {
      return false;
    }
    return initialSnapshot !== currentSnapshot;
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
  protected readonly taskWithAttachmentOverrides = computed<Task | null>(() => {
    const task = this.task();
    const localAttachments = this.localAttachments();
    if (!task || localAttachments === null) {
      return task;
    }
    return {
      ...task,
      attachments: localAttachments,
    };
  });
  protected readonly attachments = computed<TaskAttachment[]>(
    () => this.taskWithAttachmentOverrides()?.attachments ?? [],
  );

  protected readonly canChangeProject = computed(() => {
    const parentTaskId = this.formValue()?.parentTaskId ?? this.task()?.parentTaskId ?? null;
    if (parentTaskId) {
      return false;
    }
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
  protected readonly parentTaskBreadcrumbTitle = computed(() => {
    const parentTaskId = this.formValue()?.parentTaskId ?? this.task()?.parentTaskId ?? null;
    if (!parentTaskId) {
      return null;
    }
    const task = this.task();
    if (task?.parentTaskId === parentTaskId && task.parentTaskTitle?.trim()) {
      return task.parentTaskTitle.trim();
    }
    const parentTask = this.store.tasks().find((t) => t.id === parentTaskId);
    return parentTask?.title ?? `#${parentTaskId}`;
  });
  protected readonly showParentTaskBreadcrumb = computed(() => {
    const parentTaskId = this.formValue()?.parentTaskId ?? this.task()?.parentTaskId ?? null;
    return !!parentTaskId && !this.parentTaskOpen();
  });

  protected readonly projectCustomFields = computed(() => {
    const projectId = this.projectIdSignal();
    if (!projectId) return this.store.personalCustomFields();
    return this.store.projectCustomFields().get(Number(projectId)) ?? [];
  });

  protected readonly projectIdSignal = computed(() => this.formValue()?.projectId ?? null);
  protected readonly effectiveDestinationSelectionRequired = computed(
    () =>
      this.destinationSelectionRequired() &&
      !(this.formValue()?.parentTaskId ?? this.task()?.parentTaskId ?? this.parentTaskId()),
  );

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
        case 'Date':
          return !!normalizeDateOnlyString(val.dateValue);
        case 'Employee':
          return !!val.employeeValue?.id && !!val.employeeValue.email;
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

  protected readonly filteredStatuses = computed(() => {
    return this.availableStatuses();
  });

  protected readonly currentStatusObject = computed(() => {
    const currentName = this.formValue()?.status;
    return this.availableStatuses().find((s) => s.name === currentName) || null;
  });
  protected readonly isDueDateOverdue = computed(() =>
    isTaskDueDateOverdue(this.formValue()?.dueDate, this.formValue()?.status),
  );

  protected readonly destinationProjects = computed(() => this.store.projects());
  protected readonly hasRequiredDestinationSelection = computed(
    () => !this.effectiveDestinationSelectionRequired() || !!this.newTaskDestination(),
  );
  protected readonly externalRequestorEmail = computed(() => {
    if (this.selectedRequestor()) {
      return null;
    }
    const requestorEmail = this.formValue()?.requestorEmail?.trim();
    return requestorEmail ? requestorEmail : null;
  });
  protected readonly requestorExcludeEmails = computed(() => {
    const requestor = this.selectedRequestor();
    return requestor ? [requestor.email] : [];
  });
  protected readonly selectedRequestorUser = computed<UserSearchResult | null>(() => {
    const requestor = this.selectedRequestor();
    if (!requestor) {
      return null;
    }

    return {
      id: requestor.userId,
      email: requestor.email,
      displayName: requestor.displayName,
      photoUrl: requestor.photoUrl,
    };
  });

  private tagsLoaded = false;

  constructor() {
    this.taskForm
      .get('priority')
      ?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.persistImmediateTaskChanges(
          'Task priority updated successfully',
          'Failed to update task priority',
        );
      });

    this.taskForm
      .get('dueDate')
      ?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.persistImmediateTaskChanges(
          'Task due date updated successfully',
          'Failed to update task due date',
        );
      });

    effect(() => {
      if (this.stackedLayout()) {
        this.sidebarVisible.set(true);
        return;
      }
      this.sidebarVisible.set(this.defaultSidebarVisible());
    });

    effect(() => {
      if (!this.projectIdSignal() && !this.tagsLoaded) {
        this.tagsLoaded = true;
        this.store.loadMyTags();
      }
    });

    effect(() => {
      const projectId = this.projectIdSignal();
      if (projectId) {
        this.store.loadProjectStatuses(Number(projectId));
        this.store.loadProjectCustomFields(Number(projectId));
      } else {
        this.store.loadPersonalStatuses();
        this.store.loadPersonalCustomFields();
      }
    });

    effect(() => {
      this.isSubmitting.set(false);
      this.localAttachments.set(null);
      this.showAttachmentsManager.set(false);
      const task = this.task();
      const initialDraft = untracked(
        () => this.taskEditorDraftStore?.draft() ?? this.initialDraft(),
      );
      const persistedImmediateTaskState = this.createImmediateTaskState(task);

      this.withImmediatePersistenceSuspended(() => {
        if (initialDraft) {
          this.applyDraft(initialDraft);
        } else if (task) {
          this.taskForm.patchValue({
            title: task.title,
            description: this.parseDescription(task.description),
            dueDate: normalizeDateOnlyString(task.dueDate),
            priority: task.priority,
            projectId: task.projectId ?? null,
            requestorEmail: task.requestorEmail ?? task.requestor?.email ?? '',
            status: task.status,
            parentTaskId: task.parentTaskId ?? null,
          });

          this.newTaskDestination.set(task.projectId ? `project:${task.projectId}` : 'personal');
          this.selectedRequestor.set(
            task.requestor
              ? {
                  userId: task.requestor.id,
                  email: task.requestor.email,
                  displayName: task.requestor.displayName,
                  photoUrl: resolvePhotoUrl(task.requestor.photoUrl),
                }
              : null,
          );

          this.selectedAssignees.set(
            task.assignees?.map((a) => ({
              userId: a.user.id,
              email: a.user.email,
              displayName: a.user.displayName,
              photoUrl: resolvePhotoUrl(a.user.photoUrl),
            })) ?? [],
          );

          this.selectedTags.set(task.tags ?? []);
          if ((task.tags?.length ?? 0) > 0 || (task.assignees?.length ?? 0) > 0) {
            this.detailsExpanded.set(true);
          }
          this.customFieldValues.set(task.customFieldValues ?? []);
          this.customFieldsTouched.set(new Set());
        } else {
          const initialParentTaskId = this.parentTaskId() ?? null;
          const initialProjectId = this.projectId() ?? null;
          const requiresDestinationSelection = untracked(() =>
            this.effectiveDestinationSelectionRequired(),
          );
          this.taskForm.reset({
            priority: 'Medium',
            status: 'To Do',
            projectId: initialProjectId,
            parentTaskId: initialParentTaskId,
            requestorEmail: '',
          });
          if (initialParentTaskId) {
            this.newTaskDestination.set(initialProjectId ? `project:${initialProjectId}` : '');
          } else if (requiresDestinationSelection) {
            this.newTaskDestination.set('');
          } else {
            this.newTaskDestination.set(
              this.projectId() ? `project:${this.projectId()}` : 'personal',
            );
          }
          this.selectedRequestor.set(null);
          this.selectedAssignees.set([]);
          this.selectedTags.set([]);
          this.detailsExpanded.set(false);
          this.customFieldValues.set([]);
          this.customFieldsTouched.set(new Set());
          this.initialTaskSnapshot.set(null);
        }
      });

      const canChangeProject = untracked(() => this.canChangeProject());
      if (this.readOnly()) {
        this.taskForm.disable({ emitEvent: false });
      } else if ((task || this.parentTaskId()) && !canChangeProject) {
        this.taskForm.enable({ emitEvent: false });
        this.taskForm.get('projectId')?.disable({ emitEvent: false });
      } else {
        this.taskForm.enable({ emitEvent: false });
      }
      this.taskForm.markAsPristine();
      this.taskForm.markAsUntouched();

      this.initialTaskSnapshot.set(this.createTaskSnapshot(task));
      this.persistedImmediateTaskState.set(persistedImmediateTaskState);

      if (!task && !initialDraft) {
        setTimeout(() => {
          this.titleInput()?.nativeElement.focus();
        }, 50);
      }
    });

    effect(() => {
      const requestor = this.selectedRequestor();
      const requestorEmail = this.normalizeRequestorEmail(this.formValue()?.requestorEmail);
      if (!requestor || requestorEmail === requestor.email.toLowerCase()) {
        return;
      }
      this.selectedRequestor.set(null);
    });
  }

  ngOnDestroy() {
    const draft = this.createDraftSnapshot();
    this.taskEditorDraftStore?.draft.set(draft);
    this.draftChange.emit(draft);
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

  private normalizeDescriptionForComparison(
    description: JSONContent | string | null | undefined,
  ): string {
    if (!description) {
      return '';
    }
    if (typeof description === 'string') {
      const trimmed = description.trim();
      if (trimmed.startsWith('{') || trimmed.startsWith('[')) {
        try {
          return JSON.stringify(JSON.parse(trimmed));
        } catch {
          return description;
        }
      }
      return description;
    }
    return JSON.stringify(description);
  }

  private createTaskSnapshot(task: Task | null): string | null {
    if (!task) {
      return null;
    }
    return JSON.stringify({
      title: task.title ?? '',
      description: this.normalizeDescriptionForComparison(this.parseDescription(task.description)),
      projectId: task.projectId ?? null,
      parentTaskId: task.parentTaskId ?? null,
      customFields: (task.customFieldValues ?? [])
        .map((value) => ({
          id: value.customFieldDefinitionId,
          employeeId: value.employeeValue?.id ?? null,
          text: value.textValue,
          num: value.numberValue,
          date: normalizeDateOnlyString(value.dateValue),
          opt: value.optionId,
          bool: value.booleanValue,
        }))
        .sort((a, b) => a.id - b.id),
    });
  }

  private serializeTaskSnapshot(formValue: {
    title?: string | null;
    description?: JSONContent | string | null;
    projectId?: number | null;
    parentTaskId?: number | null;
  }): string {
    return JSON.stringify({
      title: formValue.title ?? '',
      description: this.normalizeDescriptionForComparison(formValue.description),
      projectId: formValue.projectId ?? null,
      parentTaskId: formValue.parentTaskId ?? null,
      customFields: this.customFieldValues()
        .map((value) => ({
          id: value.customFieldDefinitionId,
          employeeId: value.employeeValue?.id ?? null,
          text: value.textValue,
          num: value.numberValue,
          date: normalizeDateOnlyString(value.dateValue),
          opt: value.optionId,
          bool: value.booleanValue,
        }))
        .sort((a, b) => a.id - b.id),
    });
  }

  private createImmediateTaskState(task: Task | null): ImmediateTaskState | null {
    if (!task) {
      return null;
    }

    return {
      status: task.status ?? 'To Do',
      priority: task.priority ?? 'Medium',
      dueDate: normalizeDateOnlyString(task.dueDate),
      requestor: task.requestor
        ? {
            userId: task.requestor.id,
            email: task.requestor.email,
            displayName: task.requestor.displayName,
            photoUrl: resolvePhotoUrl(task.requestor.photoUrl),
          }
        : null,
      requestorEmail: task.requestorEmail ?? task.requestor?.email ?? '',
      assignees:
        task.assignees?.map((assignee) => ({
          userId: assignee.user.id,
          email: assignee.user.email,
          displayName: assignee.user.displayName,
          photoUrl: resolvePhotoUrl(assignee.user.photoUrl),
        })) ?? [],
      tags: [...(task.tags ?? [])],
    };
  }

  private getCurrentImmediateTaskState(): ImmediateTaskState {
    return {
      status: this.taskForm.get('status')?.value ?? 'To Do',
      priority: this.taskForm.get('priority')?.value ?? 'Medium',
      dueDate: normalizeDateOnlyString(this.taskForm.get('dueDate')?.value),
      requestor: this.selectedRequestor(),
      requestorEmail: this.taskForm.get('requestorEmail')?.value ?? '',
      assignees: [...this.selectedAssignees()],
      tags: [...this.selectedTags()],
    };
  }

  private serializeImmediateTaskState(state: ImmediateTaskState | null): string {
    if (!state) {
      return '';
    }

    return JSON.stringify({
      status: state.status,
      priority: state.priority,
      dueDate: normalizeDateOnlyString(state.dueDate),
      requestorEmail: this.normalizeRequestorEmail(state.requestorEmail) ?? '',
      requestorId: state.requestor?.userId ?? null,
      assigneeEmails: state.assignees.map((assignee) => assignee.email.toLowerCase()).sort(),
      tagIds: state.tags.map((tag) => tag.id).sort((a, b) => a - b),
    });
  }

  private applyImmediateTaskState(state: ImmediateTaskState) {
    this.withImmediatePersistenceSuspended(() => {
      this.taskForm.patchValue({
        dueDate: state.dueDate,
        priority: state.priority,
        requestorEmail: state.requestorEmail,
        status: state.status,
      });
      this.selectedRequestor.set(state.requestor);
      this.selectedAssignees.set([...state.assignees]);
      this.selectedTags.set([...state.tags]);
    });
  }

  private buildImmediateTaskPatch(state: ImmediateTaskState): Partial<Task> {
    const projectId = this.taskForm.get('projectId')?.value ?? this.task()?.projectId ?? null;

    return {
      dueDate: toNoonIsoDateString(state.dueDate) ?? undefined,
      priority: state.priority as Task['priority'],
      requestor:
        state.requestor === null
          ? null
          : {
              id: state.requestor.userId,
              email: state.requestor.email,
              displayName: state.requestor.displayName,
              photoUrl: state.requestor.photoUrl,
            },
      requestorEmail: this.normalizeRequestorEmail(state.requestorEmail) ?? null,
      status: state.status as Task['status'],
      assignees: projectId
        ? state.assignees.map(
            (assignee) =>
              ({
                user: {
                  id: assignee.userId,
                  email: assignee.email,
                  displayName: assignee.displayName,
                },
              }) as TaskAssignee,
          )
        : [],
      tags: [...state.tags],
    };
  }

  private shouldPersistImmediateChanges() {
    return !!this.task() && !this.readOnly() && this.immediatePersistenceDepth === 0;
  }

  private withImmediatePersistenceSuspended<T>(callback: () => T): T {
    this.immediatePersistenceDepth += 1;
    try {
      return callback();
    } finally {
      this.immediatePersistenceDepth -= 1;
    }
  }

  private persistImmediateTaskChanges(successMessage: string, fallbackErrorMessage: string) {
    const task = this.task();
    const previousState = this.persistedImmediateTaskState();
    if (!task || !previousState || !this.shouldPersistImmediateChanges()) {
      return;
    }

    const nextState = this.getCurrentImmediateTaskState();
    const previousSnapshot = this.serializeImmediateTaskState(previousState);
    const nextSnapshot = this.serializeImmediateTaskState(nextState);

    if (previousSnapshot === nextSnapshot) {
      return;
    }

    this.store
      .updateTask(task.id, this.buildImmediateTaskPatch(nextState))
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.persistedImmediateTaskState.set(nextState);
          this.toastService.success(successMessage);
        },
        error: (err) => {
          const rollbackState = this.persistedImmediateTaskState();
          if (
            this.serializeImmediateTaskState(this.getCurrentImmediateTaskState()) === nextSnapshot
          ) {
            if (rollbackState) {
              this.applyImmediateTaskState(rollbackState);
            }
          }
          this.toastService.error('Update Failed', err.error?.error || fallbackErrorMessage);
        },
      });
  }

  private createDraftSnapshot(): TaskFormDraft {
    const formValue = this.taskForm.getRawValue();
    return {
      title: formValue.title ?? '',
      description: formValue.description,
      dueDate: formValue.dueDate ?? '',
      priority: formValue.priority ?? 'Medium',
      projectId: formValue.projectId ?? null,
      status: formValue.status ?? 'To Do',
      parentTaskId: formValue.parentTaskId ?? null,
      requestor: this.selectedRequestor(),
      requestorEmail: formValue.requestorEmail ?? '',
      assignees: [...this.selectedAssignees()],
      tags: [...this.selectedTags()],
      customFieldValues: [...this.customFieldValues()],
      customFieldsTouched: Array.from(this.customFieldsTouched()),
      newTaskDestination: this.newTaskDestination(),
      detailsExpanded: this.detailsExpanded(),
      sidebarVisible: this.sidebarVisible(),
    };
  }

  private applyDraft(draft: TaskFormDraft) {
    this.taskForm.reset({
      title: draft.title,
      description: draft.description,
      dueDate: draft.dueDate,
      priority: draft.priority,
      projectId: draft.projectId,
      requestorEmail: draft.requestorEmail,
      status: draft.status,
      parentTaskId: draft.parentTaskId,
    });
    this.selectedRequestor.set(draft.requestor);
    this.selectedAssignees.set([...draft.assignees]);
    this.selectedTags.set([...draft.tags]);
    this.customFieldValues.set([...draft.customFieldValues]);
    this.customFieldsTouched.set(new Set(draft.customFieldsTouched));
    this.newTaskDestination.set(draft.newTaskDestination);
    this.detailsExpanded.set(draft.detailsExpanded);
    this.sidebarVisible.set(draft.sidebarVisible);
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
    this.persistImmediateTaskChanges(
      'Task assignees updated successfully',
      'Failed to update task assignees',
    );
  }

  protected onAssigneeRemoved(email: string) {
    if (this.readOnly()) {
      return;
    }
    this.selectedAssignees.update((assignees) => assignees.filter((a) => a.email !== email));
    this.persistImmediateTaskChanges(
      'Task assignees updated successfully',
      'Failed to update task assignees',
    );
  }

  protected onRequestorSelected(user: UserSearchResult) {
    if (this.readOnly()) {
      return;
    }
    this.selectedRequestor.set({
      userId: user.id,
      email: user.email,
      displayName: user.displayName,
      photoUrl: resolvePhotoUrl(user.photoUrl),
    });
    this.taskForm.patchValue({ requestorEmail: user.email });
    this.persistImmediateTaskChanges(
      'Task requestor updated successfully',
      'Failed to update task requestor',
    );
  }

  protected clearRequestorSelection() {
    if (this.readOnly()) {
      return;
    }
    const hasRequestor = !!this.selectedRequestor() || !!this.externalRequestorEmail();
    if (hasRequestor && !confirm('Are you sure you want to remove the requestor?')) {
      return;
    }
    this.selectedRequestor.set(null);
    this.taskForm.patchValue({ requestorEmail: '' });
    this.persistImmediateTaskChanges(
      'Task requestor updated successfully',
      'Failed to update task requestor',
    );
  }

  protected onTagAdded(tag: Tag) {
    if (this.readOnly()) {
      return;
    }
    this.selectedTags.update((tags) => [...tags, tag]);
    this.persistImmediateTaskChanges(
      'Task tags updated successfully',
      'Failed to update task tags',
    );
  }

  protected onTagRemoved(tagId: number) {
    if (this.readOnly()) {
      return;
    }
    this.selectedTags.update((tags) => tags.filter((t) => t.id !== tagId));
    this.persistImmediateTaskChanges(
      'Task tags updated successfully',
      'Failed to update task tags',
    );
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
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (newTag) => {
          this.selectedTags.update((tags) => [...tags, newTag]);
          this.persistImmediateTaskChanges(
            'Task tags updated successfully',
            'Failed to update task tags',
          );
        },
        error: () => {
          this.tagError.set('Failed to create tag. Please try again.');
        },
      });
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
    if (!this.stackedLayout()) {
      this.sidebarVisible.set(false);
    }
    const task = this.task();
    if (task) {
      this.addSubTask.emit(task.id);
    }
  }

  protected onSidebarToggle() {
    if (this.stackedLayout()) {
      return;
    }
    this.sidebarVisible.set(!this.sidebarVisible());
  }

  protected onSubTaskClick(subTaskId: number) {
    this.subTaskClicked.emit(subTaskId);
  }

  protected onParentTaskClicked(parentTaskId: number) {
    this.parentTaskClicked.emit(parentTaskId);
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

            forkJoin(additions)
              .pipe(takeUntilDestroyed(this.destroyRef))
              .subscribe(() => {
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

  protected onStatusSelected(status: StatusDefinition) {
    if (this.readOnly()) {
      return;
    }

    if (status.name === 'Completed' && this.hasIncompleteSubTasks()) {
      const incompleteSubTaskCount = this.getIncompleteSubTaskCount();
      alert(
        `Complete all ${incompleteSubTaskCount} incomplete sub-task${incompleteSubTaskCount === 1 ? '' : 's'} before completing this parent task.`,
      );
      return;
    }

    this.taskForm.patchValue({ status: status.name });
    this.persistImmediateTaskChanges(
      'Task status updated successfully',
      'Failed to update task status',
    );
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
      .pipe(takeUntilDestroyed(this.destroyRef))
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
      case 'Date':
        return !!normalizeDateOnlyString(val.dateValue);
      case 'Employee':
        return !!val.employeeValue?.id && !!val.employeeValue.email;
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
    if (this.effectiveDestinationSelectionRequired() && !this.newTaskDestination()) {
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
    if (
      (this.taskForm.get('status')?.value ?? '') === 'Completed' &&
      this.hasIncompleteSubTasks()
    ) {
      const incompleteSubTaskCount = this.getIncompleteSubTaskCount();
      alert(
        `Complete all ${incompleteSubTaskCount} incomplete sub-task${incompleteSubTaskCount === 1 ? '' : 's'} before completing this parent task.`,
      );
      return;
    }

    this.isSubmitting.set(true);
    const formValue = this.taskForm.getRawValue();
    const requestorEmail = formValue.requestorEmail?.trim() || null;
    const selectedRequestor = this.selectedRequestor();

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
      requestor:
        selectedRequestor === null
          ? null
          : {
              id: selectedRequestor.userId,
              email: selectedRequestor.email,
              displayName: selectedRequestor.displayName,
              photoUrl: selectedRequestor.photoUrl,
            },
      requestorEmail,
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

  protected onAttachmentsChanged(attachments: TaskAttachment[]) {
    const task = this.task();
    if (task) {
      this.store.patchLocalTask(task.id, { attachments });
    }
    this.localAttachments.set(attachments);
  }

  protected onTagAddedEvent(event: Tag) {
    this.onTagAdded(event);
  }

  protected onTagRemovedEvent(event: number) {
    this.onTagRemoved(event);
  }

  protected onTagCreatedEvent(event: string) {
    this.onTagCreated(event);
  }

  protected onTagCreatedFromManager(tag: Partial<Tag>) {
    if (this.readOnly()) {
      return;
    }
    this.store
      .createTag(tag)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((newTag) => {
        this.selectedTags.update((tags) => [...tags, newTag]);
        this.persistImmediateTaskChanges(
          'Task tags updated successfully',
          'Failed to update task tags',
        );
      });
  }

  protected onTagUpdated(id: number, tag: Partial<Tag>) {
    if (this.readOnly()) {
      return;
    }
    this.store
      .updateTag(id, tag)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((updatedTag) => {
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
    this.store
      .deleteTag(tagId, projectId ? Number(projectId) : undefined)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.selectedTags.update((tags) => tags.filter((t) => t.id !== tagId));
        this.persistImmediateTaskChanges(
          'Task tags updated successfully',
          'Failed to update task tags',
        );
      });
  }

  protected onNewTaskDestinationChanged(event: Event) {
    if (this.readOnly()) {
      return;
    }
    if (!this.canChangeProject()) {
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

  private hasIncompleteSubTasks() {
    return this.getIncompleteSubTaskCount() > 0;
  }

  private getIncompleteSubTaskCount() {
    return this.task()?.subTasks?.filter((subTask) => !subTask.completedAt).length ?? 0;
  }

  private normalizeRequestorEmail(value: string | null | undefined): string | null {
    const normalizedValue = value?.trim();
    return normalizedValue ? normalizedValue.toLowerCase() : null;
  }
}
