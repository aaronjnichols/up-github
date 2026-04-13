import { CdkDragDrop, DragDropModule } from '@angular/cdk/drag-drop';
import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

import { Icon } from 'app/components/icon/icon';
import { BoardCardField } from '../../viewmodels/board-config';
import { StatusDefinition, Task } from '../../viewmodels/task';
import { BoardColumn } from '../board-column/board-column';

@Component({
  selector: 'app-task-board',
  imports: [CommonModule, DragDropModule, BoardColumn, Icon],
  template: `
    <div class="task-tracker-board flex h-full flex-col">
      <div class="flex flex-1 gap-5 overflow-x-auto overflow-y-hidden p-2" cdkDropListGroup>
        @for (status of statusDefinitions(); track status.id) {
          <app-board-column
            class="w-80 min-w-[20rem] shrink-0"
            [status]="status.name"
            [statusColor]="status.color"
            [tasks]="tasksByStatus()[status.name] || []"
            [visibleFields]="visibleFields()"
            [personalSubTasksEnabled]="personalSubTasksEnabled()"
            [projectSubTasksEnabled]="projectSubTasksEnabled()"
            [isLoading]="isLoading()"
            (taskClicked)="taskClicked.emit($event)"
            (createSubTask)="createSubTask.emit($event)"
            (taskDropped)="onTaskDropped($event, status.name)" />
        }
      </div>

      <div class="mt-2 flex items-center justify-between bg-base-100/95">
        <button
          (click)="addTask.emit()"
          class="flex cursor-pointer items-center gap-2 rounded-xl px-4 py-3 text-sm font-bold text-primary transition-colors hover:bg-primary/10">
          <app-icon iconCode="add" class="text-xs" />
          <span>Add Task</span>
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
  readonly personalSubTasksEnabled = input(false);
  readonly projectSubTasksEnabled = input<Map<number, boolean>>(new Map());

  /** Whether the project is loading */
  readonly isLoading = input(false);

  /** Emitted when a task is clicked */
  readonly taskClicked = output<Task>();

  /** Emitted when a task's status is changed via drag-drop */
  readonly taskStatusChanged = output<{ taskId: number; newStatus: string; newIndex: number }>();

  /** Emitted when tasks are reordered within the same column */
  readonly taskReordered = output<{
    taskOrders: { taskId: number; orderIndex: number }[];
    movedTaskId: number;
  }>();

  /** Emitted when the add task button is clicked */
  readonly addTask = output<void>();

  /** Emitted when a sub-task should be created */
  readonly createSubTask = output<number>();

  /** Status definitions for dynamic columns */
  readonly statusDefinitions = input<StatusDefinition[]>([]);

  protected readonly tasksByStatus = computed(() => {
    const allTasks = this.tasks();
    const grouped: Record<string, Task[]> = {};
    for (const status of this.statusDefinitions()) {
      grouped[status.name] = [];
    }
    for (const task of allTasks) {
      if (grouped[task.status]) {
        grouped[task.status].push(task);
      }
    }
    return grouped;
  });

  protected onTaskDropped(event: CdkDragDrop<Task[]>, newStatus: string): void {
    const task = event.item.data as Task;

    if (event.previousContainer === event.container) {
      if (event.previousIndex !== event.currentIndex) {
        const containerTasks = event.container.data || [];
        const taskOrders: { taskId: number; orderIndex: number }[] = containerTasks.map(
          (t, idx) => ({
            taskId: t.id,
            orderIndex: idx,
          }),
        );
        this.taskReordered.emit({ movedTaskId: task.id, taskOrders });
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
