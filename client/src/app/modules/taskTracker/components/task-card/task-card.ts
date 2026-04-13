import { CdkDrag, CdkDragPlaceholder, DragDropModule } from '@angular/cdk/drag-drop';
import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

import { Avatar } from 'app/components/avatar/avatar';
import { Icon } from 'app/components/icon/icon';
import { TiptapUtils } from 'app/components/rich-text-editor/tiptap-utils';
import { isTaskDueDateOverdue } from '../../utils/date-utils';
import { BoardCardField } from '../../viewmodels/board-config';
import { Task } from '../../viewmodels/task';
import { TagItem } from '../tag-item/tag-item';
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
    TagItem,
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
      cdkDragPreviewClass="task-tracker-drag-preview"
      tabindex="0"
      (click)="clicked.emit(task())"
      (keydown.enter)="clicked.emit(task())"
      (keydown.space)="$event.preventDefault(); clicked.emit(task())">
      @if (task().parentTaskId) {
        <div
          class="mb-1 flex items-center gap-1 text-[10px] font-bold tracking-tight text-base-content/40 uppercase">
          <app-icon iconCode="subdirectory_arrow_right" class="text-[12px]" />
          <span class="truncate"
            >Parent: {{ task().parentTaskTitle || '#' + task().parentTaskId }}</span
          >
        </div>
      }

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
            class="flex items-center gap-1.5 text-[10px] font-bold tracking-wider text-base-content/40 uppercase"
            [style.color]="isOverdue() ? 'var(--color-atwell-red)' : null">
            <app-icon iconCode="calendar_today" class="text-xs" />
            <span>{{ formatDate(task().dueDate) }}</span>
          </div>
        }

        @if (showField('assignees') && task().assignees.length > 0) {
          <div class="mt-3 flex items-center gap-2">
            <div class="flex items-center -space-x-1.5">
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
              <app-tag-item [tag]="tag" [clickable]="false" />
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
            {{ displayDescription }}
          </p>
        }

        @if (task().subTasks && task().subTasks!.length > 0) {
          <div class="mt-3 flex items-center justify-between gap-3">
            <div class="h-1.5 flex-1 overflow-hidden rounded-full bg-base-200">
              <div
                class="h-full rounded-full transition-all duration-500"
                [class.bg-success]="subTasksProgress() === 100"
                [class.bg-primary]="subTasksProgress() < 100"
                [style.width.%]="subTasksProgress()"></div>
            </div>
            <div
              class="flex shrink-0 items-center gap-1.5 text-[9px] font-black tracking-wider text-base-content/40 uppercase">
              <app-icon iconCode="checklist" class="text-[12px]" />
              <span>{{ completedSubTasksCount() }}/{{ task().subTasks!.length }}</span>
            </div>
            @if (canAddSubTask()) {
              <button
                class="btn btn-circle opacity-0 btn-ghost transition-opacity btn-xs group-hover:opacity-100 hover:bg-primary/10 hover:text-primary"
                (click)="$event.stopPropagation(); addSubTask.emit(task().id)"
                title="Add Sub-task">
                <app-icon iconCode="add" class="text-[14px]" />
              </button>
            }
          </div>
        } @else if (canAddSubTask()) {
          <div class="mt-3 flex items-center justify-end">
            <button
              class="btn gap-1 opacity-0 btn-ghost transition-opacity btn-xs group-hover:opacity-100 hover:bg-primary/10 hover:text-primary"
              (click)="$event.stopPropagation(); addSubTask.emit(task().id)">
              <app-icon iconCode="add" class="text-[14px]" />
              <span class="text-[9px] font-black tracking-widest uppercase">Add Sub-task</span>
            </button>
          </div>
        }
      </div>

      <div
        *cdkDragPlaceholder
        class="task-tracker-placeholder h-24 w-full rounded-xl border-2 border-dashed border-primary/20 bg-primary/5"></div>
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
  readonly personalSubTasksEnabled = input(false);
  readonly projectSubTasksEnabled = input<Map<number, boolean>>(new Map());

  /** Emitted when card is clicked */
  readonly clicked = output<Task>();

  /** Emitted when "Add Sub-task" button is clicked */
  readonly addSubTask = output<number>();

  protected readonly isOverdue = computed(() =>
    isTaskDueDateOverdue(this.task().dueDate, this.task().status),
  );
  protected readonly subTasksProgressCount = computed(() => {
    const subTasks = this.task().subTasks;
    if (!subTasks || subTasks.length === 0) return 0;
    const completed = subTasks.filter((st) => !!st.completedAt).length;
    return Math.round((completed / subTasks.length) * 100);
  });

  protected readonly completedSubTasksCount = computed(() => {
    return this.task().subTasks?.filter((st) => !!st.completedAt).length || 0;
  });

  protected readonly subTasksProgress = computed(() => this.subTasksProgressCount());
  protected readonly canAddSubTask = computed(() => {
    const task = this.task();
    if (task.parentTaskId) {
      return false;
    }
    if (task.projectId) {
      return this.projectSubTasksEnabled().get(task.projectId) ?? false;
    }
    return true;
  });

  protected showField(field: BoardCardField): boolean {
    return this.visibleFields().includes(field);
  }

  protected get displayDescription(): string {
    return TiptapUtils.getPlainText(this.task().description);
  }

  protected formatDate(dateStr: string | null | undefined): string {
    if (!dateStr) return '';
    return new Date(dateStr).toLocaleDateString([], { month: 'short', day: 'numeric' });
  }
}
