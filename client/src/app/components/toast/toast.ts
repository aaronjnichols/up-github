import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { Icon } from 'app/components/icon/icon';
import { ToastAction, ToastType } from './toast.types';

@Component({
  selector: 'app-toast',
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'block',
    '[class]': 'hostClasses()',
    '(mouseenter)': 'mouseEnter.emit()',
    '(mouseleave)': 'mouseLeave.emit()',
  },
  template: `
    <div class="flex items-start gap-3">
      <app-icon [iconCode]="iconCode()" [class]="iconClass()" />
      <div class="min-w-0 flex-1">
        <p class="text-sm font-medium">{{ title() }}</p>
        @if (message()) {
          <p class="mt-0.5 text-sm opacity-80">{{ message() }}</p>
        }
        @if (action(); as act) {
          <div class="mt-2 flex justify-end">
            <button
              type="button"
              class="btn btn-outline btn-xs btn-primary"
              (click)="$event.stopPropagation(); act.onClick(); dismiss.emit()">
              {{ act.label }}
            </button>
          </div>
        }
      </div>
      <button
        type="button"
        class="btn -mt-1 -mr-1 btn-circle btn-ghost btn-xs"
        aria-label="Dismiss"
        (click)="$event.stopPropagation(); dismiss.emit()">
        <app-icon iconCode="close" class="text-base" />
      </button>
    </div>
  `,
})
export class ToastComponent {
  /** The type of toast notification */
  readonly type = input.required<ToastType>();
  /** The primary title of the toast */
  readonly title = input.required<string>();
  /** Optional secondary message text */
  readonly message = input<string>();
  /** Optional action to perform on the toast */
  readonly action = input<ToastAction>();

  /** Emitted when the toast's dismiss button is clicked */
  readonly dismiss = output<void>();
  /** Emitted when the mouse enters the toast component */
  readonly mouseEnter = output<void>();
  /** Emitted when the mouse leaves the toast component */
  readonly mouseLeave = output<void>();

  protected readonly iconCode = computed(() => {
    switch (this.type()) {
      case 'success':
        return 'check_circle';
      case 'error':
        return 'error';
      case 'warning':
        return 'warning';
      case 'info':
        return 'info';
    }
  });
  protected readonly iconClass = computed(() => {
    switch (this.type()) {
      case 'success':
        return 'text-success text-xl';
      case 'error':
        return 'text-error text-xl';
      case 'warning':
        return 'text-warning text-xl';
      case 'info':
        return 'text-info text-xl';
    }
  });
  protected readonly hostClasses = computed(() => {
    const baseClasses = 'rounded-lg px-4 py-3 shadow-lg border bg-base-100 border-base-300';
    switch (this.type()) {
      case 'success':
        return `${baseClasses} border-l-4 border-l-success`;
      case 'error':
        return `${baseClasses} border-l-4 border-l-error`;
      case 'warning':
        return `${baseClasses} border-l-4 border-l-warning`;
      case 'info':
        return `${baseClasses} border-l-4 border-l-info`;
    }
  });
}
