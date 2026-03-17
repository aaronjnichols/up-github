import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Icon, type IconCode } from '../icon/icon';

@Component({
  selector: 'app-toolbar-button',
  imports: [Icon],
  template: `
    <button
      type="button"
      tabindex="-1"
      class="btn flex h-6! min-h-0! min-w-6! shrink-0 items-center justify-center rounded p-0! px-1! btn-ghost"
      [class.btn-active]="isActive()"
      [disabled]="isDisabled()"
      [attr.aria-pressed]="isActive()"
      [attr.aria-label]="ariaLabel()"
      [title]="title()"
      (pointerdown)="onPointerDown($event)"
      (mousedown)="onMouseDown($event)"
      (click)="buttonClick.emit()">
      <ng-content>
        <app-icon [iconCode]="iconCode()!" [size]="18" />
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

  protected onMouseDown(event: MouseEvent): void {
    event.preventDefault();
  }

  protected onPointerDown(event: PointerEvent): void {
    event.preventDefault();
  }
}
