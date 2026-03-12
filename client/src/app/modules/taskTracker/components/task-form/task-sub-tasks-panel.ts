import { ChangeDetectionStrategy, Component, input, output, signal } from '@angular/core';
import { Icon } from 'app/components/icon/icon';
import { SubTaskSummary } from '../../viewmodels/task';

@Component({
  selector: 'app-task-sub-tasks-panel',
  imports: [Icon],
  template: `
    <div class="mb-4 text-left">
      <div
        class="mb-2 flex items-center gap-2 rounded-lg border border-base-300/70 bg-base-200/40 px-2 py-2 transition-colors hover:bg-base-200/60"
        [class.rounded-b-none]="subTasksExpanded()">
        <button
          type="button"
          class="flex flex-1 items-center justify-between rounded-md px-2 py-1.5 text-left"
          (click)="subTasksExpanded.set(!subTasksExpanded())">
          <div class="flex items-center gap-2">
            <app-icon iconCode="account_tree" class="text-base text-base-content/50" />
            <span class="text-sm font-semibold text-base-content/70">Sub-tasks</span>
            <span
              class="badge border-none badge-ghost bg-base-300/50 badge-sm text-[10px] font-bold">
              {{ subTasks().length }}
            </span>
          </div>
          <app-icon
            [iconCode]="subTasksExpanded() ? 'expand_less' : 'expand_more'"
            class="text-base-content/50" />
        </button>
      </div>

      @if (subTasksExpanded()) {
        <div
          class="animate-in fade-in slide-in-from-top-2 -mt-2 rounded-b-lg border border-t-0 border-base-300/70 bg-base-100/35 px-2 pt-2 pb-2 duration-200">
          <div class="space-y-1">
            @for (subTask of subTasks(); track subTask.id) {
              <div
                class="group flex cursor-pointer items-center justify-between rounded-lg border border-transparent px-3 py-2.5 shadow-none transition-all hover:border-base-300/70 hover:bg-base-200/35 hover:shadow-sm"
                role="button"
                tabindex="0"
                (click)="subTaskClicked.emit(subTask.id)"
                (keydown.enter)="subTaskClicked.emit(subTask.id)">
                <div class="flex min-w-0 items-center gap-3">
                  <app-icon
                    [iconCode]="subTask.completedAt ? 'check_circle' : 'radio_button_unchecked'"
                    [class.text-success]="!!subTask.completedAt"
                    [class.text-base-content/20]="!subTask.completedAt"
                    class="text-[18px] transition-colors group-hover:text-primary" />
                  <span
                    class="truncate text-[14px] font-medium transition-colors group-hover:text-primary"
                    [class.text-base-content/40]="!!subTask.completedAt"
                    [class.line-through]="!!subTask.completedAt"
                    >{{ subTask.title }}</span
                  >
                </div>
                <app-icon
                  iconCode="arrow_forward"
                  class="text-[16px] text-base-content/20 opacity-0 transition-all group-hover:translate-x-1 group-hover:opacity-100" />
              </div>
            } @empty {
              <div
                class="flex flex-col items-center justify-center rounded-lg border border-dashed border-base-300/70 py-9 opacity-50">
                <app-icon iconCode="playlist_add_check" class="mb-2 text-3xl" />
                <p class="text-[13px] font-medium">Break this task into smaller steps</p>
              </div>
            }
          </div>

          @if (canAddSubTasks()) {
            <div class="mt-2 border-t border-base-300/50 pt-2">
              <button
                type="button"
                class="btn w-full justify-center gap-1.5 border-base-300/70 bg-base-100/40 font-bold text-primary btn-outline btn-sm hover:bg-primary/10"
                [disabled]="readOnly()"
                (click)="addSubTaskClicked.emit()">
                <app-icon iconCode="add" class="text-[14px]" />
                New Sub-task
              </button>
            </div>
          }
        </div>
      }
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskSubTasksPanel {
  /** Sub-tasks for the current task */
  readonly subTasks = input<SubTaskSummary[]>([]);

  /** Whether creating additional sub-tasks is allowed */
  readonly canAddSubTasks = input(true);

  /** Whether add actions are disabled */
  readonly readOnly = input<boolean>(false);

  /** Emitted when the user clicks add sub-task */
  readonly addSubTaskClicked = output<void>();

  /** Emitted when the user opens a sub-task */
  readonly subTaskClicked = output<number>();

  protected readonly subTasksExpanded = signal(true);
}
