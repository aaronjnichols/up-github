import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Icon, type IconCode } from '../icon/icon';

@Component({
  selector: 'app-toolbar-button',
  imports: [Icon],
  template: `
    <button
      type="button"
      class="btn flex h-6! min-h-0! min-w-6! shrink-0 items-center justify-center rounded p-0! px-1! btn-ghost"
      [class.btn-active]="isActive()"
      [disabled]="isDisabled()"
      [attr.aria-pressed]="isActive()"
      [attr.aria-label]="ariaLabel()"
      [title]="title()"
      (click)="buttonClick.emit()">
      <ng-content>
        <app-icon
          [iconCode]="iconCode()!"
          class="size-4! max-h-4! min-h-4! max-w-4! min-w-4!"
          [class]="'text-[16px]! leading-none!'" />
      </ng-content>
    </button>
  `,
  styles: [
    `
      :host {
        display: contents;
      }
    `,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ToolbarButton {
  /** Whether the button is currently toggled on. */
  readonly isActive = input<boolean>(false);
  /** Whether the button is disabled. */
  readonly isDisabled = input<boolean>(false);
  /** Accessible label for the button. */
  readonly ariaLabel = input<string>('');
  /** Tooltip text for the button. */
  readonly title = input<string>('');
  /** The icon code to display. */
  readonly iconCode = input<IconCode | null>(null);

  /** Emitted when the button is clicked. */
  readonly buttonClick = output<void>();
}
