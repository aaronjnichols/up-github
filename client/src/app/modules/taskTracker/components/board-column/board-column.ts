import { CdkDragDrop, DragDropModule } from '@angular/cdk/drag-drop';
import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

import { Icon } from 'app/components/icon/icon';
import { BoardCardField } from '../../viewmodels/board-config';
import { Task } from '../../viewmodels/task';
import { TaskCard } from '../task-card/task-card';

@Component({
  selector: 'app-board-column',
  imports: [CommonModule, DragDropModule, Icon, TaskCard],
  template: `
    <div
      class="flex h-full min-w-0 flex-col rounded-2xl border border-base-300 bg-base-200/40 shadow-sm">
      <div class="flex items-center justify-between border-b border-base-300 px-5 py-4">
        <div class="flex items-center gap-3">
          <span
            class="inline-block h-2.5 w-2.5 rounded-full"
            [style.background-color]="statusColor()"></span>
          <h3 class="text-xs font-black tracking-[0.2em] text-base-content/60 uppercase">
            {{ status() }}
          </h3>
          <span
            class="badge rounded-md border-none bg-base-300 px-1.5 badge-sm font-black text-base-content/40">
            {{ tasks().length }}
          </span>
        </div>
      </div>

      <div
        class="flex-1 overflow-x-hidden overflow-y-auto p-3 transition-colors"
        cdkDropList
        [cdkDropListData]="tasks()"
        [cdkDropListConnectedTo]="connectedLists()"
        (cdkDropListDropped)="onDrop($event)">
        @for (task of tasks(); track task.id) {
          <app-task-card
            class="mb-3 block"
            [task]="task"
            [visibleFields]="visibleFields()"
            [personalSubTasksEnabled]="personalSubTasksEnabled()"
            [projectSubTasksEnabled]="projectSubTasksEnabled()"
            (clicked)="taskClicked.emit($event)"
            (addSubTask)="createSubTask.emit($event)" />
        } @empty {
          @if (!isLoading()) {
            <div
              class="task-tracker-empty-state flex flex-col items-center justify-center py-12 text-base-content/20">
              <app-icon iconCode="inbox" class="mb-4 text-5xl opacity-30" />
              <span class="text-[10px] font-black tracking-widest uppercase">No tasks</span>
            </div>
          }
        }

        @if (isLoading()) {
          <div class="flex justify-center py-12">
            <span class="loading loading-md loading-spinner text-primary/40"></span>
          </div>
        }
      </div>
    </div>
  `,
  host: {
    class: 'block h-full',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BoardColumn {
  /** The status name for this column */
  readonly status = input.required<string>();

  /** Color for the status indicator */
  readonly statusColor = input<string>('#64748b');

  /** Tasks for this status */
  readonly tasks = input<Task[]>([]);

  /** Visible fields on cards */
  readonly visibleFields = input<BoardCardField[]>(['title', 'priority', 'dueDate', 'assignees']);
  readonly personalSubTasksEnabled = input(false);
  readonly projectSubTasksEnabled = input<Map<number, boolean>>(new Map());

  /** Connected drop list IDs */
  readonly connectedLists = input<string[]>([]);

  /** Whether the project is loading */
  readonly isLoading = input(false);

  /** Emitted when a task is clicked */
  readonly taskClicked = output<Task>();

  /** Emitted when a sub-task should be created */
  readonly createSubTask = output<number>();

  /** Emitted when a task is dropped in this column */
  readonly taskDropped = output<CdkDragDrop<Task[]>>();

  protected onDrop(event: CdkDragDrop<Task[]>): void {
    this.taskDropped.emit(event);
  }
}
