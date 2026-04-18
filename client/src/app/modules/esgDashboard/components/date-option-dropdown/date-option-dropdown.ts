import { ChangeDetectionStrategy, Component, effect, input, output, signal } from '@angular/core';
import { DropDown } from 'app/components/dropdown/dropdown';
import { DateOptionViewModel } from '../../../dataDashboards/viewmodels';
import { resolveDateOption, ResolvedDateRange } from '../../utils/date-option-resolver';

@Component({
  selector: 'app-date-option-dropdown',
  imports: [DropDown],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-dropdown
      [items]="options()"
      [selectedItem]="selectedOption()"
      [disabled]="disabled()"
      [trackBy]="trackById"
      [controlSize]="controlSize()"
      (selectionChange)="onSelectionChange($event)"
      [placeholder]="placeholder()"
      [maxItems]="10"
      [itemSize]="60"
      class="w-full">
      <ng-template #selected let-item>
        <div class="flex items-center gap-2">
          <span class="font-medium">{{ item.label }}</span>
        </div>
      </ng-template>
      <ng-template #item let-option>
        <div class="flex flex-col px-4 py-3">
          <div class="font-medium">{{ option.label }}</div>
          @if (option.dateRangeType !== 'Relative') {
            <div class="text-xs opacity-50">{{ option.dateRangeType }}</div>
          }
        </div>
      </ng-template>
    </app-dropdown>
  `,
})
export class DateOptionDropdownComponent {
  readonly options = input<DateOptionViewModel[]>([]);
  readonly disabled = input<boolean>(false);
  readonly placeholder = input<string>('Select date range...');
  readonly controlSize = input<number>(48);

  readonly selectionChange = output<ResolvedDateRange>();

  protected readonly selectedOption = signal<DateOptionViewModel | null>(null);

  constructor() {
    effect(() => {
      const opts = this.options();
      const selectedOption = this.selectedOption();

      if (opts.length === 0) {
        if (selectedOption) {
          this.selectedOption.set(null);
        }
        return;
      }

      const selectedStillExists =
        selectedOption !== null && opts.some((option) => option.id === selectedOption.id);
      if (selectedStillExists) {
        return;
      }

      const defaultOpt = opts.find((o) => o.isDefault) || opts[0];
      this.selectedOption.set(defaultOpt);
      this.emitResolvedRange(defaultOpt);
    });
  }

  protected onSelectionChange(option: DateOptionViewModel): void {
    this.selectedOption.set(option);
    this.emitResolvedRange(option);
  }

  private emitResolvedRange(option: DateOptionViewModel): void {
    const resolved = resolveDateOption(option);
    this.selectionChange.emit(resolved);
  }

  protected trackById(index: number, item: DateOptionViewModel): number {
    return item.id;
  }
}
