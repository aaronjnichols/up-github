import { CdkDrag, CdkDragPlaceholder, DragDropModule } from '@angular/cdk/drag-drop';
import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

import { Icon } from 'app/components/icon/icon';
import { Avatar } from 'app/components/user/avatar/avatar';
import { BoardCardField } from '../../viewmodels/board-config';
import { Task } from '../../viewmodels/task';
import { TaskPriorityRenderer } from '../task-priority-renderer/task-priority-renderer';

@Component({
  selector: 'app-task-card',
  imports: [
    CdkDrag,
    CdkDragPlaceholder,
    CommonModule,
    DragDropModule,
    Icon,
    Avatar,
    TaskPriorityRenderer,
  ],
  template: `
    <div
      class="task-card group cursor-pointer rounded-xl border border-base-300 bg-base-100 p-3 shadow-sm transition-colors duration-200 hover:border-primary/30 hover:shadow-md"
      [class.border-l-4]="task().priority === 'High' || task().priority === 'Medium'"
      [class.border-l-error]="task().priority === 'High'"
      [class.border-l-warning]="task().priority === 'Medium'"
      cdkDrag
      [cdkDragData]="task()"
      tabindex="0"
      (click)="clicked.emit(task())"
      (keydown.enter)="clicked.emit(task())"
      (keydown.space)="$event.preventDefault(); clicked.emit(task())">
      <h4
        class="mb-2 line-clamp-2 text-sm font-bold tracking-tight text-base-content/80 group-hover:text-primary">
        {{ task().title }}
      </h4>

      <div class="space-y-2">
        @if (showField('priority')) {
          <app-task-priority-renderer [priority]="task().priority" />
        }

        @if (showField('dueDate') && task().dueDate) {
          <div
            class="flex items-center gap-1.5 text-[10px] font-bold tracking-wider text-base-content/40 uppercase">
            <app-icon iconCode="calendar_today" class="text-xs" />
            <span>{{ formatDate(task().dueDate) }}</span>
          </div>
        }

        @if (showField('assignees') && task().assignees.length > 0) {
          <div class="mt-3 flex items-center gap-2">
            <div class="flex -space-x-1.5">
              @for (assignee of task().assignees.slice(0, 3); track assignee.id) {
                <app-avatar
                  [photoUrl]="assignee.user.photoUrl"
                  [displayName]="assignee.user.displayName"
                  [size]="24"
                  class="rounded-full ring-2 ring-base-100" />
              }
            </div>
            @if (task().assignees.length > 3) {
              <span class="text-[10px] font-black text-base-content/30"
                >+{{ task().assignees.length - 3 }}</span
              >
            }
          </div>
        }

        @if (showField('tags') && task().tags.length > 0) {
          <div class="mt-2 flex flex-wrap gap-1">
            @for (tag of task().tags.slice(0, 2); track tag.id) {
              <span
                class="rounded px-1.5 py-0.5 text-[9px] font-black tracking-wider text-white uppercase"
                [style.background-color]="tag.color || '#94a3b8'">
                {{ tag.name }}
              </span>
            }
            @if (task().tags.length > 2) {
              <span class="text-[10px] font-black text-base-content/30"
                >+{{ task().tags.length - 2 }}</span
              >
            }
          </div>
        }

        @if (showField('description') && task().description) {
          <p class="line-clamp-2 text-[11px] leading-relaxed text-base-content/50">
            {{ task().description }}
          </p>
        }
      </div>

      <div
        *cdkDragPlaceholder
        class="h-24 w-full rounded-xl border-2 border-dashed border-primary/20 bg-primary/5"></div>
    </div>
  `,
  host: {
    class: 'block w-full',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskCard {
  /** The task to display */
  readonly task = input.required<Task>();

  /** Array of field keys to display */
  readonly visibleFields = input<BoardCardField[]>(['title', 'priority', 'dueDate', 'assignees']);

  /** Emitted when card is clicked */
  readonly clicked = output<Task>();

  protected showField(field: BoardCardField): boolean {
    return this.visibleFields().includes(field);
  }

  protected formatDate(dateStr: string | undefined): string {
    if (!dateStr) return '';
    return new Date(dateStr).toLocaleDateString([], { month: 'short', day: 'numeric' });
  }
}
