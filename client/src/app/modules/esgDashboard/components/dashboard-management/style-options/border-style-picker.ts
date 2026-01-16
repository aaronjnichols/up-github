import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { BORDER_STYLE_OPTIONS } from './style-options';

@Component({
  selector: 'app-border-style-picker',
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="join">
      @for (option of options; track option.value) {
        <button
          type="button"
          class="btn join-item h-auto flex-col px-4 py-2 btn-sm"
          [class.btn-active]="value() === option.value"
          [attr.title]="option.label"
          (click)="onSelected(option.value)">
          <div
            class="mb-1 w-8 border-t-2 border-base-content"
            [style.border-top-style]="option.value"></div>
          <span class="text-[10px] whitespace-nowrap opacity-60">{{ option.label }}</span>
        </button>
      }
    </div>
  `,
})
export class BorderStylePickerComponent {
  /** Current border style value (e.g., 'solid') */
  readonly value = input<string>('solid');

  /** Emitted when style changes */
  readonly valueChange = output<string>();

  protected readonly options = BORDER_STYLE_OPTIONS;

  protected onSelected(value: string): void {
    this.valueChange.emit(value);
  }
}
