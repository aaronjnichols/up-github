import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Icon, IconCode } from 'app/components/icon/icon';
import { VERTICAL_ALIGN_OPTIONS } from './style-options';

@Component({
  selector: 'app-vertical-alignment-picker',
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
export class VerticalAlignmentPickerComponent {
  /** Currently selected vertical alignment class for content placement. */
  readonly value = input<string>('vertical-center');
  /** Emitted when the selected vertical alignment changes. */
  readonly valueChange = output<string>();
  protected readonly options = VERTICAL_ALIGN_OPTIONS;

  protected getIconForAlignment(value: string | undefined | null): IconCode {
    if (!value) return 'vertical_align_center';
    switch (value) {
      case 'vertical-top':
        return 'vertical_align_top';
      case 'vertical-bottom':
        return 'vertical_align_bottom';
      case 'vertical-center':
      default:
        return 'vertical_align_center';
    }
  }

  protected onSelected(value: string): void {
    this.valueChange.emit(value);
  }
}
