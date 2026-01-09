import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { DropDown } from 'app/components/dropdown/dropdown';
import {
  METRIC_COLOR_OPTIONS,
  filterOptionByLabel,
  metricTextClassToSwatchBgClass,
  trackOptionByValue,
  type LabeledValueOption,
} from './color-options';

@Component({
  selector: 'app-metric-color-dropdown',
  imports: [CommonModule, DropDown],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-dropdown
      [id]="id()"
      [items]="options"
      [filterFn]="filterFn"
      [trackBy]="trackBy"
      [selectedItem]="selectedOption()"
      (selectionChange)="onSelected($event)"
      [placeholder]="placeholder()">
      <ng-template #selected let-item>
        <div>{{ item.label }}</div>
      </ng-template>
      <ng-template #item let-option>
        <div class="flex items-center gap-2 px-4 py-3">
          <div [class]="'h-4 w-4 rounded ' + metricTextClassToSwatchBgClass(option.value)"></div>
          <span>{{ option.label }}</span>
        </div>
      </ng-template>
    </app-dropdown>
  `,
})
export class MetricColorDropdownComponent {
  readonly id = input<string>();
  readonly placeholder = input<string>('Select color');
  readonly value = input<string | null>(null);

  readonly valueChange = output<string>();

  protected readonly options = METRIC_COLOR_OPTIONS;
  protected readonly filterFn = filterOptionByLabel;
  protected readonly trackBy = trackOptionByValue;
  protected readonly metricTextClassToSwatchBgClass = metricTextClassToSwatchBgClass;

  protected readonly selectedOption = computed<LabeledValueOption | null>(() => {
    const value = this.value();
    if (!value) return null;
    return this.options.find((o) => o.value === value) ?? null;
  });

  protected onSelected(option: LabeledValueOption): void {
    this.valueChange.emit(option.value);
  }
}
