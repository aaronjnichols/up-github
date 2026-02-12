import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { Icon } from 'app/components/icon/icon';

@Component({
  selector: 'app-column-offset-picker',
  imports: [CommonModule, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="flex flex-wrap gap-2">
      @for (option of options(); track option) {
        <button
          type="button"
          class="group relative flex h-14 w-20 flex-col items-center justify-center rounded-lg border-2 transition-all"
          [class.border-primary]="value() === option"
          [class.bg-primary/10]="value() === option"
          [class.border-base-300]="value() !== option"
          [class.hover:border-primary/50]="value() !== option"
          (click)="onSelected(option)">
          <!-- Visual Representation -->
          <div class="mb-2 flex h-2 w-12 gap-0.5 rounded-sm bg-base-300/50 p-0.5">
            @for (i of Array.from({ length: maxColumns() }); track $index) {
              <div
                class="h-full flex-1 rounded-sm transition-colors"
                [class.bg-warning/40]="$index < option"
                [class.bg-base-content/10]="$index >= option"></div>
            }
          </div>
          <span class="text-[10px] font-medium tracking-wider uppercase opacity-60">
            {{ option === 0 ? 'None' : option + ' Col' + (option > 1 ? 's' : '') }}
          </span>

          @if (value() === option) {
            <div
              class="absolute -top-1.5 -right-1.5 flex size-4 items-center justify-center rounded-full bg-primary text-primary-content">
              <app-icon iconCode="check" class="text-[10px]! font-bold" />
            </div>
          }
        </button>
      }
    </div>
  `,
})
export class ColumnOffsetPickerComponent {
  /** Current offset value */
  readonly value = input.required<number>();
  /** Maximum number of columns available */
  readonly maxColumns = input<number>(2);

  /** Emitted when offset changes */
  readonly valueChange = output<number>();

  protected readonly options = computed(() => {
    return Array.from({ length: this.maxColumns() }, (_, i) => i);
  });

  protected readonly Array = Array;

  protected onSelected(value: number): void {
    this.valueChange.emit(value);
  }
}
