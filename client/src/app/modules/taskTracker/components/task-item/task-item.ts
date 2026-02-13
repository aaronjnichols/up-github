import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

import { Icon } from 'app/components/icon/icon';

import { Task } from '../../viewmodels/task';

import { Avatar } from 'app/components/user/avatar/avatar';

@Component({
  selector: 'app-task-item',
  imports: [Avatar, CommonModule, Icon],
  template: `
    <div
      class="group flex h-[52px] items-center gap-4 border-b border-base-200 bg-base-100 px-4 transition-all hover:bg-base-200/50"
      [class.bg-primary/5]="focused()"
      [class.border-l-4]="focused()"
      [class.border-l-primary]="focused()"
      [class.opacity-60]="task().status === 'Completed'"
      (click)="edit.emit(task())"
      (keydown.enter)="edit.emit(task())"
      (keydown.space)="$event.preventDefault(); edit.emit(task())"
      tabindex="0"
      role="button">
      <button
        class="flex h-5 w-5 shrink-0 cursor-pointer items-center justify-center rounded-full border-2 transition-all"
        [class.border-success]="task().status === 'Completed'"
        [class.bg-success]="task().status === 'Completed'"
        [class.text-white]="task().status === 'Completed'"
        [class.border-base-300]="task().status !== 'Completed'"
        [class.hover:border-primary]="task().status !== 'Completed'"
        (click)="onToggleComplete($event)"
        title="Toggle Complete">
        @if (task().status === 'Completed') {
          <app-icon iconCode="check" class="text-[12px]! font-bold" />
        }
      </button>

      <div class="flex min-w-0 flex-1 items-center gap-4">
        <div class="flex min-w-0 flex-1 flex-col justify-center">
          <span
            class="truncate text-sm leading-tight font-medium"
            [class.line-through]="task().status === 'Completed'">
            {{ task().title }}
          </span>
          <div class="flex items-center gap-2 truncate">
            @if (showProject() && task().projectName) {
              <span class="shrink-0 text-[10px] font-bold text-base-content/40 uppercase">{{
                task().projectName
              }}</span>
            }
            @if (task().tags && task().tags.length > 0) {
              <div class="flex items-center gap-1 truncate">
                @for (tag of task().tags; track tag.id) {
                  <span
                    class="shrink-0 rounded-full px-1.5 py-0 text-[8px] font-black text-white uppercase shadow-sm"
                    [style.background-color]="tag.color || '#6b7280'">
                    {{ tag.name }}
                  </span>
                }
              </div>
            }
          </div>
        </div>

        <div class="flex shrink-0 items-center gap-6">
          <div class="flex w-20 shrink-0 items-center -space-x-1.5">
            @for (assignee of task().assignees; track assignee.user.email) {
              <app-avatar
                [photoUrl]="assignee.user.photoUrl"
                [displayName]="assignee.user.displayName"
                [size]="24"
                [title]="assignee.user.displayName"
                class="rounded-full ring-2 ring-base-100" />
            }
          </div>

          <div
            class="flex w-24 shrink-0 items-center gap-1.5 text-xs"
            [class.text-error]="isOverdue()"
            [class.text-warning]="isDueSoon()">
            @if (task().dueDate) {
              <app-icon iconCode="calendar_today" class="text-[14px]" />
              <span class="truncate">{{ task().dueDate | date: 'MMM d' }}</span>
            }
          </div>

          <div class="w-20 shrink-0">
            <span
              class="rounded px-2 py-0.5 text-[10px] font-bold tracking-wider uppercase"
              [class.bg-error/10]="task().priority === 'High'"
              [class.text-error]="task().priority === 'High'"
              [class.bg-warning/10]="task().priority === 'Medium'"
              [class.text-warning]="task().priority === 'Medium'"
              [class.bg-info/10]="task().priority === 'Low'"
              [class.text-info]="task().priority === 'Low'">
              {{ task().priority }}
            </span>
          </div>

          <div class="w-24 shrink-0">
            <span
              class="rounded-full px-2.5 py-0.5 text-[10px] font-bold tracking-wider uppercase"
              [class.bg-success/10]="task().status === 'Completed'"
              [class.text-success]="task().status === 'Completed'"
              [class.bg-primary/10]="task().status === 'In Progress'"
              [class.text-primary]="task().status === 'In Progress'"
              [class.bg-base-200]="task().status === 'To Do'"
              [class.text-base-content/60]="task().status === 'To Do'">
              {{ task().status }}
            </span>
          </div>
        </div>
      </div>

      <div class="w-12 shrink-0"></div>
    </div>
  `,
  host: {
    class: 'block cursor-pointer h-[52px]',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskItem {
  /** The task to display */
  readonly task = input.required<Task>();

  /** Whether to show the project name */
  readonly showProject = input(false);

  /** Whether the task item is currently focused */
  readonly focused = input(false);

  /** Emitted when the task status is toggled */
  readonly toggleComplete = output<Task>();

  /** Emitted when the task edit action is triggered */
  readonly edit = output<Task>();

  protected readonly isOverdue = computed(() => {
    const dueDate = this.task().dueDate;
    if (!dueDate || this.task().status === 'Completed') return false;
    const now = new Date();
    now.setHours(0, 0, 0, 0);
    return new Date(dueDate) < now;
  });

  protected readonly isDueSoon = computed(() => {
    const dueDateStr = this.task().dueDate;
    if (!dueDateStr || this.task().status === 'Completed' || this.isOverdue()) return false;

    const dueDate = new Date(dueDateStr);
    dueDate.setHours(0, 0, 0, 0);
    const now = new Date();
    now.setHours(0, 0, 0, 0);

    const threeDaysFromNow = new Date(now);
    threeDaysFromNow.setDate(now.getDate() + 3);

    return dueDate <= threeDaysFromNow;
  });

  protected onToggleComplete(event: MouseEvent) {
    event.stopPropagation();
    this.toggleComplete.emit(this.task());
  }
}
