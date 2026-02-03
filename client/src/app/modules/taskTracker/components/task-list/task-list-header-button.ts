import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

import { Icon } from 'app/components/icon/icon';

@Component({
  selector: 'app-task-list-header-button',
  imports: [Icon],
  template: `
    <button
      (click)="sort.emit()"
      [title]="'Sort by ' + label()"
      class="flex h-full w-full cursor-pointer items-center gap-1 transition-colors hover:text-base-content">
      {{ label() }}
      @if (active()) {
        <app-icon
          [iconCode]="direction() === 'asc' ? 'arrow_upward' : 'arrow_downward'"
          class="text-[10px]!" />
      }
    </button>
  `,
  host: {
    class: 'flex items-center',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskListHeaderButton {
  /** The text label to display */
  readonly label = input.required<string>();

  /** Whether this column is the active sort column */
  readonly active = input<boolean>(false);

  /** The current sort direction */
  readonly direction = input<'asc' | 'desc'>('asc');

  /** Emitted when the header is clicked */
  readonly sort = output<void>();
}
