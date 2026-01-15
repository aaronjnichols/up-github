import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Icon, IconCode } from 'app/components/icon/icon';
import { JUSTIFY_OPTIONS } from './style-options';

@Component({
  selector: 'app-alignment-picker',
  imports: [CommonModule, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="join">
      @for (option of options; track option.value) {
        <button
          type="button"
          class="btn join-item px-3 btn-sm"
          [class.btn-active]="value() === option.value"
          [attr.title]="option.label"
          (click)="onSelected(option.value)">
          <app-icon [iconCode]="getIconForAlignment(option.value)" />
        </button>
      }
    </div>
  `,
})
export class AlignmentPickerComponent {
  /** Current alignment value (e.g., 'text-left') */
  readonly value = input<string>('text-left');

  /** Emitted when alignment changes */
  readonly valueChange = output<string>();

  protected readonly options = JUSTIFY_OPTIONS;

  protected getIconForAlignment(value: string | undefined | null): IconCode {
    if (!value) return 'format_align_left';

    switch (value) {
      case 'text-left':
        return 'format_align_left';
      case 'text-center':
        return 'format_align_center';
      case 'text-right':
        return 'format_align_right';
      default:
        return 'format_align_left';
    }
  }

  protected onSelected(value: string): void {
    this.valueChange.emit(value);
  }
}
