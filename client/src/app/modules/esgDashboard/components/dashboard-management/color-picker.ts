import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { ColorPickerOption } from './color-options';

@Component({
  selector: 'app-color-picker',
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="flex flex-wrap gap-2 rounded-box border border-base-300 p-3">
      @for (color of options(); track color.value) {
        <button
          type="button"
          class="h-8 w-8 rounded-full border border-base-content/20 transition-transform hover:scale-110"
          [class]="color.swatchClass"
          [class.ring-2]="value() === color.value"
          [class.ring-offset-2]="value() === color.value"
          [title]="color.label"
          (click)="onColorSelected(color.value)"></button>
      }
    </div>
  `,
})
export class ColorPickerComponent {
  readonly options = input.required<ColorPickerOption[]>();
  /** Currently selected color token; null indicates no explicit selection. */
  readonly value = input<string | null>(null);

  /** Emitted when the user selects or clears a color option. */
  readonly valueChange = output<string | null>();

  protected onColorSelected(colorValue: string): void {
    if (this.value() === colorValue) {
      this.valueChange.emit(null);
    } else {
      this.valueChange.emit(colorValue);
    }
  }
}
