import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

import { Icon } from 'app/components/icon/icon';

@Component({
  selector: 'app-refresh-button',
  imports: [Icon],
  template: `
    <button
      [class]="buttonClass()"
      [disabled]="loading()"
      (click)="refresh.emit()"
      [title]="
        tooltip() ||
        (label() ? (label() === 'Refresh' ? 'Refresh' : 'Refresh ' + label()) : 'Refresh')
      ">
      <app-icon
        iconCode="refresh"
        [class.animate-spin]="loading()"
        [size]="iconSize()"
        [class]="iconClass()" />
      @if (label()) {
        <span>{{ label() }}</span>
      }
    </button>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RefreshButton {
  /** Whether the refresh action is in progress */
  readonly loading = input(false);

  /** Optional label to display next to the icon. If provided, uses task-list styling. */
  readonly label = input<string>();

  /** Whether the sidebar is collapsed (only used if sidebar is true) */
  readonly collapsed = input(false);

  /** Whether the button is in the sidebar */
  readonly sidebar = input(false);

  /** Optional tooltip text */
  readonly tooltip = input<string>();

  /** Emitted when the refresh button is clicked */
  readonly refresh = output<void>();

  protected readonly buttonClass = computed(() => {
    if (this.label()) {
      return 'btn mr-2 gap-2 rounded-xl border border-base-300 bg-base-100 px-4 text-[10px] font-black tracking-widest uppercase shadow-sm btn-ghost transition-all btn-sm hover:scale-105 active:scale-95 disabled:opacity-50';
    }

    if (this.sidebar() && this.collapsed()) {
      return 'flex w-full justify-center rounded-lg py-3 text-base-content/50 transition-colors hover:bg-base-200';
    }

    return 'btn btn-circle text-base-content/40 btn-ghost btn-sm hover:text-primary';
  });

  protected readonly iconSize = computed(() => {
    if (this.label()) return 14;
    return 20;
  });

  protected readonly iconClass = computed(() => {
    if (this.label()) return 'text-sm';
    if (this.sidebar() && this.collapsed()) return 'text-xl';
    return 'text-lg';
  });
}
