import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Icon } from 'app/components/icon/icon';

@Component({
  selector: 'app-task-toolbar',
  imports: [CommonModule, FormsModule, Icon],
  template: `
    <div class="mb-4 flex flex-wrap items-center justify-between gap-4">
      <div class="flex flex-wrap gap-2">
        <ng-content select="[slot=actions]" />

        <div
          class="flex items-center gap-2 rounded-full border border-base-300 bg-base-100 px-3 py-1.5 shadow-sm">
          <span class="text-xs font-bold tracking-widest text-base-content/50 uppercase"
            >Hide Completed</span
          >
          <input
            type="checkbox"
            class="toggle toggle-primary toggle-sm"
            [ngModel]="hideCompleted()"
            (ngModelChange)="hideCompletedChange.emit($event)" />
        </div>
      </div>

      <div
        class="flex items-center gap-2 rounded-full border border-base-300 bg-base-100 px-4 py-1.5 shadow-sm transition-all focus-within:border-primary focus-within:ring-2 focus-within:ring-primary/20">
        <app-icon iconCode="search" class="text-xs text-base-content/40" />
        <input
          type="text"
          placeholder="Filter tasks..."
          class="w-48 border-none bg-transparent text-xs font-bold outline-none placeholder:text-base-content/30"
          [ngModel]="taskFilter()"
          (ngModelChange)="taskFilterChange.emit($event)" />
        @if (taskFilter()) {
          <button
            class="btn btn-circle text-base-content/30 btn-ghost btn-xs hover:text-error"
            (click)="taskFilterChange.emit('')">
            <app-icon iconCode="close" class="text-[10px]" />
          </button>
        }
      </div>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskToolbar {
  readonly hideCompleted = input.required<boolean>();
  readonly taskFilter = input.required<string>();

  readonly hideCompletedChange = output<boolean>();
  readonly taskFilterChange = output<string>();
}
