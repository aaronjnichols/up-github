import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { Icon } from 'app/components/icon/icon';
import { TaskTrackerStore } from '../../services/store';
import { Task } from '../../viewmodels/task';

@Component({
  selector: 'app-task-form-header',
  imports: [CommonModule, Icon],
  template: `
    <div class="mb-4 flex items-center justify-between">
      <div class="flex items-center gap-3">
        @if (task()) {
          <button
            type="button"
            class="btn gap-2 rounded-lg border-2 btn-sm"
            [class.bg-success/5]="status() === 'Completed'"
            [class.border-success/20]="status() === 'Completed'"
            [class.text-success]="status() === 'Completed'"
            [class.btn-ghost]="status() !== 'Completed'"
            [disabled]="isSubmitting() || readOnly()"
            (click)="statusToggle.emit()">
            <app-icon
              [iconCode]="status() === 'Completed' ? 'check_circle' : 'circle'"
              class="text-lg" />
            <span class="font-bold">
              {{ status() === 'Completed' ? 'Completed' : 'Mark Complete' }}
            </span>
          </button>
        } @else {
          <div class="badge font-bold tracking-widest uppercase badge-primary">New Task</div>
        }

        <div class="flex items-center gap-1.5 text-xs font-bold text-base-content/40 uppercase">
          <app-icon iconCode="folder" class="text-sm" />
          <span class="tracking-widest">{{ projectName() }}</span>
        </div>
      </div>

      @if (task() && !readOnly()) {
        <div class="dropdown dropdown-end">
          <button
            tabindex="0"
            type="button"
            class="btn btn-circle btn-ghost btn-sm"
            [disabled]="isSubmitting()">
            <app-icon iconCode="more_vert" />
          </button>
          <ul
            tabindex="0"
            class="dropdown-content menu z-70 mt-1 w-64 rounded-xl border border-base-300 bg-base-100 p-2 shadow-2xl">
            @if (canChangeProject()) {
              <li class="menu-title text-[10px] uppercase">Move to Project</li>
              @for (p of store.projects(); track p.id) {
                @if (p.id !== task()?.projectId) {
                  <li>
                    <button
                      type="button"
                      (click)="onMove(p.id)"
                      class="flex w-full items-center gap-2 text-xs font-medium">
                      <app-icon iconCode="work_outline" class="text-sm" />
                      {{ p.name }}
                    </button>
                  </li>
                }
              }
              @if (task()?.projectId) {
                <li>
                  <button
                    type="button"
                    (click)="onMove(null)"
                    class="flex w-full items-center gap-2 text-xs font-medium text-warning">
                    <app-icon iconCode="person_outline" class="text-sm" />
                    Personal Tasks
                  </button>
                </li>
              }
              <div class="divider my-1"></div>
            }
            @if (subTasksEnabled() && !hasSubTasks()) {
              <li class="menu-title text-[10px] uppercase">Change Parent</li>
              <div class="max-h-40 overflow-y-auto">
                @if (currentParentTaskId()) {
                  <li>
                    <button
                      type="button"
                      (click)="onChangeParent(null)"
                      class="flex w-full items-center gap-2 text-xs font-medium text-warning">
                      <app-icon iconCode="remove_circle_outline" class="text-sm" />
                      Remove Parent
                    </button>
                  </li>
                }
                @for (t of parentTaskOptions(); track t.id) {
                  <li>
                    <button
                      type="button"
                      (click)="onChangeParent(t.id)"
                      class="flex w-full items-center gap-2 text-xs font-medium">
                      <app-icon
                        [iconCode]="currentParentTaskId() === t.id ? 'check' : 'rebase_edit'"
                        class="text-sm"
                        [class.text-primary]="currentParentTaskId() === t.id" />
                      <span class="truncate">{{ t.title }} ({{ t.status }})</span>
                    </button>
                  </li>
                }
              </div>
              <div class="divider my-1"></div>
            }
            <li>
              <button
                type="button"
                (click)="delete.emit()"
                class="flex w-full items-center gap-2 text-xs font-bold text-error">
                <app-icon iconCode="delete" class="text-sm" />
                Delete Task
              </button>
            </li>
          </ul>
        </div>
      }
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

  /** Emitted when the status toggle button is clicked */
  readonly statusToggle = output<void>();

  /** Emitted when the task is being moved to a different project */
  readonly moveProject = output<number | null>();

  /** Emitted when the parent task is changed */
  readonly parentTaskChanged = output<number | null>();

  /** Emitted when the delete button is clicked */
  readonly delete = output<void>();

  protected onMove(projectId: number | null) {
    this.moveProject.emit(projectId);
  }

  protected onChangeParent(parentTaskId: number | null) {
    this.parentTaskChanged.emit(parentTaskId);
  }
}
