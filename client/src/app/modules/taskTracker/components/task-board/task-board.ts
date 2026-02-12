import { CdkDragDrop, DragDropModule } from '@angular/cdk/drag-drop';
import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

import { Icon } from 'app/components/icon/icon';
import { BoardCardField } from '../../viewmodels/board-config';
import { Task } from '../../viewmodels/task';
import { BoardColumn } from '../board-column/board-column';

@Component({
  selector: 'app-task-board',
  imports: [CommonModule, DragDropModule, BoardColumn, Icon],
  template: `
    <div class="flex h-full flex-col">
      <div class="flex flex-1 gap-5 overflow-x-auto overflow-y-hidden p-2" cdkDropListGroup>
        @for (status of statuses; track status) {
          <app-board-column
            class="w-80 min-w-[20rem] shrink-0"
            [status]="status"
            [tasks]="tasksByStatus()[status]"
            [visibleFields]="visibleFields()"
            [isLoading]="isLoading()"
            (taskClicked)="taskClicked.emit($event)"
            (taskDropped)="onTaskDropped($event, status)" />
        }
      </div>

      <div class="mt-4 flex items-center justify-between border-t border-base-300/30 px-2 pt-4">
        <button
          class="flex cursor-pointer items-center gap-2 rounded-xl border border-transparent px-4 py-2.5 text-sm font-black text-primary transition-all hover:bg-primary/10 active:scale-95"
          (click)="addTask.emit()">
          <app-icon iconCode="add_circle" class="text-lg" />
          <span class="tracking-widest uppercase">Create New Task</span>
        </button>
      </div>
    </div>
  `,
  host: {
    class: 'block h-full w-full',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskBoard {
  /** All tasks to display */
  readonly tasks = input<Task[]>([]);

  /** Visible fields on cards */
  readonly visibleFields = input<BoardCardField[]>(['title', 'priority', 'dueDate', 'assignees']);

  /** Whether the project is loading */
  readonly isLoading = input(false);

  /** Emitted when a task is clicked */
  readonly taskClicked = output<Task>();

  /** Emitted when a task's status is changed via drag-drop */
  readonly taskStatusChanged = output<{ taskId: number; newStatus: string; newIndex: number }>();

  /** Emitted when tasks are reordered within the same column */
  readonly taskReordered = output<{ taskId: number; newIndex: number }>();

  /** Emitted when the add task button is clicked */
  readonly addTask = output<void>();

  protected readonly statuses: ('To Do' | 'In Progress' | 'Completed')[] = [
    'To Do',
    'In Progress',
    'Completed',
  ];

  protected readonly tasksByStatus = computed(() => {
    const allTasks = this.tasks();
    return {
      'To Do': allTasks.filter((t) => t.status === 'To Do'),
      'In Progress': allTasks.filter((t) => t.status === 'In Progress'),
      Completed: allTasks.filter((t) => t.status === 'Completed'),
    };
  });

  protected onTaskDropped(event: CdkDragDrop<Task[]>, newStatus: string): void {
    const task = event.item.data as Task;

    if (event.previousContainer === event.container) {
      if (event.previousIndex !== event.currentIndex) {
        this.taskReordered.emit({ taskId: task.id, newIndex: event.currentIndex });
      }
    } else {
      this.taskStatusChanged.emit({
        taskId: task.id,
        newStatus: newStatus,
        newIndex: event.currentIndex,
      });
    }
  }
}
