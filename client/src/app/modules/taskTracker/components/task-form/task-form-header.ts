import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { Icon } from 'app/components/icon/icon';
import { TaskTrackerStore } from '../../services/store';
import { Task } from '../../viewmodels/task';

@Component({
  selector: 'app-task-form-header',
  imports: [CommonModule, Icon],
  template: `
    <div class="mb-1 flex items-center justify-between">
      <div class="flex items-center gap-3">
        @if (!task()) {
          <div
            class="rounded bg-primary/10 px-2 py-0.5 text-[11px] font-bold tracking-widest text-primary uppercase">
            New Task
          </div>
        }

        <div class="flex items-center gap-1.5 text-[14px] leading-none text-base-content/40">
          <app-icon iconCode="folder" [size]="14" class="self-center leading-none" />
          <span class="leading-none">{{ projectName() }}</span>
          @if (showParentTaskBreadcrumb() && parentTaskTitle()) {
            <span
              class="flex items-center gap-1.5 tracking-normal text-base-content/55 normal-case">
              <app-icon
                iconCode="chevron_right"
                [size]="14"
                class="self-center leading-none text-base-content/30" />
              <button
                type="button"
                class="max-w-[320px] truncate rounded px-1 py-0.5 text-left leading-none text-base-content/60 transition-colors hover:bg-base-200/50 hover:text-base-content"
                (click)="onParentTaskClick()"
                [title]="'Open parent task: ' + parentTaskTitle()">
                {{ parentTaskTitle() }}
              </button>
            </span>
          }
        </div>
      </div>

      <div class="ml-2 flex items-center gap-2">
        @if (task() && !readOnly()) {
          <div class="dropdown dropdown-end">
            <button
              tabindex="0"
              type="button"
              title="More options"
              class="btn h-7 min-h-0 w-7 rounded-md p-0 text-base-content/50 btn-ghost btn-xs hover:bg-base-200/50 hover:text-base-content"
              [disabled]="isSubmitting()">
              <app-icon iconCode="more_horiz" class="text-[18px]" />
            </button>
            <ul
              tabindex="0"
              class="dropdown-content menu z-70 mt-1 w-56 rounded-lg border border-base-200/60 bg-base-100 p-1.5 shadow-xl">
              @if (canChangeProject()) {
                <li
                  class="mb-1 border-b border-base-100 menu-title px-2 py-1.5 text-[10px] tracking-wider text-base-content/40 uppercase">
                  Move to Project
                </li>
                @for (p of store.projects(); track p.id) {
                  @if (p.id !== task()?.projectId) {
                    <li>
                      <button
                        type="button"
                        (click)="onMove(p.id)"
                        class="flex w-full items-start gap-2 rounded-md px-2.5 py-1.5 text-left text-[13px] font-medium transition-colors hover:bg-base-200/50">
                        <app-icon
                          iconCode="work_outline"
                          class="mt-0.5 shrink-0 text-[16px] text-base-content/50" />
                        <span class="min-w-0 break-words whitespace-normal">{{ p.name }}</span>
                      </button>
                    </li>
                  }
                }
                @if (task()?.projectId) {
                  <li>
                    <button
                      type="button"
                      (click)="onMove(null)"
                      class="flex w-full items-start gap-2 rounded-md px-2.5 py-1.5 text-left text-[13px] font-medium transition-colors hover:bg-base-200/50">
                      <app-icon
                        iconCode="person_outline"
                        class="mt-0.5 shrink-0 text-[16px] text-base-content/50" />
                      <span class="min-w-0 break-words whitespace-normal">Personal Tasks</span>
                    </button>
                  </li>
                }
              }
              @if (subTasksEnabled() && !hasSubTasks()) {
                @if (canChangeProject()) {
                  <div class="my-1 h-px w-full bg-base-200/50"></div>
                }
                <li
                  class="mb-1 border-b border-base-100 menu-title px-2 py-1.5 text-[10px] tracking-wider text-base-content/40 uppercase">
                  Change Parent
                </li>
                <div class="custom-scrollbar max-h-48 overflow-y-auto">
                  @if (currentParentTaskId()) {
                    <li>
                      <button
                        type="button"
                        (click)="onChangeParent(null)"
                        class="flex w-full items-center gap-2 rounded-md px-2.5 py-1.5 text-[13px] font-medium text-warning transition-colors hover:bg-warning/10">
                        <app-icon iconCode="remove_circle_outline" class="text-[16px]" />
                        Remove Parent
                      </button>
                    </li>
                  }
                  @for (t of parentTaskOptions(); track t.id) {
                    <li>
                      <button
                        type="button"
                        (click)="onChangeParent(t.id)"
                        class="flex w-full items-start gap-2 rounded-md px-2.5 py-1.5 text-left text-[13px] font-medium transition-colors hover:bg-base-200/50">
                        <app-icon
                          [iconCode]="currentParentTaskId() === t.id ? 'check' : 'rebase_edit'"
                          class="mt-0.5 shrink-0 text-[16px]"
                          [class.text-primary]="currentParentTaskId() === t.id"
                          [class.text-base-content/50]="currentParentTaskId() !== t.id" />
                        <span class="min-w-0 break-words whitespace-normal">{{ t.title }}</span>
                      </button>
                    </li>
                  }
                </div>
              }
              <div class="my-1 h-px w-full bg-base-200/50"></div>
              <li>
                <button
                  type="button"
                  (click)="delete.emit()"
                  class="flex w-full items-center gap-2 rounded-md px-2.5 py-1.5 text-[13px] font-medium text-error transition-colors hover:bg-error/10">
                  <app-icon iconCode="delete_outline" class="text-[16px]" />
                  Delete Task
                </button>
              </li>
            </ul>
          </div>
        }

        @if (showCloseButton()) {
          <button
            type="button"
            class="btn h-7 min-h-0 w-7 rounded-md p-0 text-base-content/40 btn-ghost btn-xs hover:bg-base-200/50 hover:text-base-content"
            (click)="closeRequested.emit()"
            title="Close Panel">
            <app-icon iconCode="close" class="text-[18px]" />
          </button>
        }

        @if (showSidebarToggle()) {
          <button
            type="button"
            class="btn h-7 min-h-0 w-7 rounded-md p-0 text-base-content/40 btn-ghost btn-xs hover:bg-base-200/50 hover:text-base-content"
            [class.text-primary]="sidebarVisible()"
            (click)="sidebarToggle.emit()"
            [title]="sidebarVisible() ? 'Close Sidebar' : 'Open Sidebar'">
            <app-icon
              [iconCode]="sidebarVisible() ? 'view_sidebar' : 'view_sidebar'"
              class="text-[18px]" />
          </button>
        }
      </div>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskFormHeader {
  protected readonly store = inject(TaskTrackerStore);

  /** Current task being edited */
  readonly task = input<Task | null>(null);

  /** Current status of the task */
  readonly status = input.required<string>();

  /** Current project name to display */
  readonly projectName = input.required<string>();

  /** Parent task title to show as breadcrumb context */
  readonly parentTaskTitle = input<string | null>(null);

  /** Whether the parent task breadcrumb should be shown */
  readonly showParentTaskBreadcrumb = input(false);

  /** Whether the project can be changed */
  readonly canChangeProject = input<boolean>(true);

  /** Whether the form is submitting */
  readonly isSubmitting = input<boolean>(false);

  /** Whether the task is read-only */
  readonly readOnly = input<boolean>(false);

  /** Whether sub-tasks are enabled for this project */
  readonly subTasksEnabled = input<boolean>(false);

  /** Whether the current task has sub-tasks */
  readonly hasSubTasks = input<boolean>(false);

  /** Potential parent tasks to choose from */
  readonly parentTaskOptions = input<Task[]>([]);

  /** Currently selected parent task ID */
  readonly currentParentTaskId = input<number | null>(null);

  /** Whether the sidebar is visible */
  readonly sidebarVisible = input<boolean>(true);

  /** Whether the sidebar toggle should be shown */
  readonly showSidebarToggle = input<boolean>(true);

  /** Whether the close button should be shown */
  readonly showCloseButton = input<boolean>(false);

  /** Emitted when the sidebar toggle button is clicked */
  readonly sidebarToggle = output<void>();

  /** Emitted when the close button is clicked */
  readonly closeRequested = output<void>();

  /** Emitted when the task is being moved to a different project */
  readonly moveProject = output<number | null>();

  /** Emitted when the parent task is changed */
  readonly parentTaskChanged = output<number | null>();

  /** Emitted when the parent breadcrumb is clicked */
  readonly parentTaskClicked = output<number>();

  /** Emitted when the delete button is clicked */
  readonly delete = output<void>();

  protected onMove(projectId: number | null) {
    this.moveProject.emit(projectId);
  }

  protected onChangeParent(parentTaskId: number | null) {
    this.parentTaskChanged.emit(parentTaskId);
  }

  protected onParentTaskClick() {
    const parentTaskId = this.currentParentTaskId();
    if (!parentTaskId) {
      return;
    }
    this.parentTaskClicked.emit(parentTaskId);
  }
}
