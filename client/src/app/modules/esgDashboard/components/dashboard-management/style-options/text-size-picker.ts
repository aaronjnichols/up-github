import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { TEXT_SIZE_OPTIONS } from './style-options';

@Component({
  selector: 'app-text-size-picker',
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="flex flex-col gap-2">
      <div class="flex items-center justify-between text-xs text-base-content/50">
        <span>Size</span>
        <span class="font-semibold text-base-content">{{ currentLabel() }}</span>
      </div>
      <div class="grid w-full">
        <input
          type="range"
          min="0"
          [max]="options.length - 1"
          [value]="currentIndex()"
          (input)="onSliderChange($event)"
          class="range col-start-1 row-start-1 m-0 w-full range-primary range-xs" />
        <div class="pointer-events-none col-start-1 row-start-2 flex justify-between px-[5px]">
          @for (option of options; track option.value; let i = $index) {
            <span class="h-1 w-px bg-base-content/20"></span>
          }
        </div>
      </div>
      @if (showPreview()) {
        <div class="mt-1 flex min-h-16 items-center justify-center rounded bg-base-200/50 p-4">
          <span [class]="value() || 'text-base'">Preview Text</span>
        </div>
      }
    </div>
  `,
})
export class TextSizePickerComponent {
  /** Whether to show a local preview of the text size */
  readonly showPreview = input<boolean>(false);

  /** Current text size class (e.g., 'text-base') */
  readonly value = input<string>('text-base');

  /** Emitted when size changes */
  readonly valueChange = output<string>();

  protected readonly options = TEXT_SIZE_OPTIONS;

  protected readonly currentIndex = computed(() => {
    const val = this.value();
    const index = this.options.findIndex((o) => o.value === val);
    return index !== -1 ? index : 2; // Default to 'text-base' (index 2)
  });

  protected readonly currentLabel = computed(() => {
    const index = this.currentIndex();
    return this.options[index].label;
  });

  protected onSliderChange(event: Event): void {
    const target = event.target as HTMLInputElement;
    const index = parseInt(target.value, 10);
    this.valueChange.emit(this.options[index].value);
  }
}
