import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  FormControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Checkbox } from 'app/components/checkbox/checkbox';
import { DatePicker } from 'app/components/date-picker/date-picker';
import { DropDown } from 'app/components/dropdown/dropdown';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import {
  DateOptionViewModel,
  DateRangeType,
  RelativeCode,
} from '../../../dataDashboards/viewmodels';

type DateOptionFormModel = {
  label: FormControl<string>;
  dateRangeType: FormControl<DateRangeType>;
  relativeCode: FormControl<RelativeCode | null>;
  year: FormControl<number | null>;
  month: FormControl<number | null>;
  quarter: FormControl<number | null>;
  customStartDate: FormControl<string | null>;
  customEndDate: FormControl<string | null>;
  isDefault: FormControl<boolean>;
};

export type DateOptionFormValue = {
  label: string;
  dateRangeType: DateRangeType;
  relativeCode: RelativeCode | null;
  year: number | null;
  month: number | null;
  quarter: number | null;
  customStartDate: string | null;
  customEndDate: string | null;
  isDefault: boolean;
};

@Component({
  selector: 'app-date-option-form',
  imports: [ReactiveFormsModule, Button, Checkbox, DatePicker, DropDown, InputText, Modal],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-modal
      [visible]="isOpen()"
      (visibleChange)="closeDialog.emit()"
      [title]="isEditing() ? 'Edit Date Option' : 'Add Date Option'"
      width="Medium">
      @if (isOpen()) {
        <div class="flex flex-col space-y-4">
          @if (!batchOptions()) {
            <form
              id="dateOptionForm"
              [formGroup]="dateOptionForm"
              (ngSubmit)="onSubmit()"
              class="flex flex-col space-y-4">
              <app-input-text
                [formControl]="dateOptionForm.controls.label"
                label="Label"
                placeholder="e.g. Year to Date, 2025 - Q1" />

              <div>
                <label class="label" for="date-range-type-dropdown">Type</label>
                <app-dropdown
                  id="date-range-type-dropdown"
                  [items]="dateRangeTypes"
                  [selectedItem]="selectedDateRangeType()"
                  [filterFn]="filterOption"
                  [trackBy]="trackOption"
                  (selectionChange)="onTypeSelected($event)"
                  placeholder="Select range type">
                  <ng-template #selected let-item>
                    <div>{{ item.label }}</div>
                  </ng-template>
                  <ng-template #item let-option>
                    <div class="px-4 py-3">{{ option.label }}</div>
                  </ng-template>
                </app-dropdown>
              </div>

              @if (dateOptionForm.controls.dateRangeType.value === 'Relative') {
                <div>
                  <label class="label" for="relative-code-dropdown">Relative Option</label>
                  <app-dropdown
                    id="relative-code-dropdown"
                    [items]="relativeCodes"
                    [selectedItem]="selectedRelativeCode()"
                    [filterFn]="filterOption"
                    [trackBy]="trackOption"
                    (selectionChange)="onRelativeCodeSelected($event)"
                    placeholder="Select relative range">
                    <ng-template #selected let-item>
                      <div>{{ item.label }}</div>
                    </ng-template>
                    <ng-template #item let-option>
                      <div class="px-4 py-3">{{ option.label }}</div>
                    </ng-template>
                  </app-dropdown>
                </div>
              }

              @if (
                ['Quarterly', 'Monthly', 'Annual'].includes(
                  dateOptionForm.controls.dateRangeType.value
                )
              ) {
                <div class="flex items-end gap-3">
                  <div class="flex-auto">
                    <app-input-text
                      [formControl]="dateOptionForm.controls.year"
                      label="Year"
                      type="number"
                      placeholder="e.g. 2025" />
                  </div>
                  @if (
                    !isEditing() &&
                    (dateOptionForm.controls.dateRangeType.value === 'Quarterly' ||
                      dateOptionForm.controls.dateRangeType.value === 'Monthly')
                  ) {
                    <app-button
                      [text]="
                        'Generate ' +
                        (dateOptionForm.controls.dateRangeType.value === 'Quarterly'
                          ? '4 Quarters'
                          : '12 Months')
                      "
                      classes="btn-soft mb-1"
                      icon="magic_button"
                      type="button"
                      (click)="generateBatch()" />
                  }
                </div>
              }

              @if (dateOptionForm.controls.dateRangeType.value === 'Quarterly') {
                <div>
                  <label class="label" for="quarter-dropdown">Quarter</label>
                  <app-dropdown
                    id="quarter-dropdown"
                    [items]="quarters"
                    [selectedItem]="selectedQuarter()"
                    [filterFn]="filterOption"
                    [trackBy]="trackOption"
                    (selectionChange)="onQuarterSelected($event)"
                    placeholder="Select quarter">
                    <ng-template #selected let-item>
                      <div>{{ item.label }}</div>
                    </ng-template>
                    <ng-template #item let-option>
                      <div class="px-4 py-3">{{ option.label }}</div>
                    </ng-template>
                  </app-dropdown>
                </div>
              }

              @if (dateOptionForm.controls.dateRangeType.value === 'Monthly') {
                <div>
                  <label class="label" for="month-dropdown">Month</label>
                  <app-dropdown
                    id="month-dropdown"
                    [items]="months"
                    [selectedItem]="selectedMonth()"
                    [filterFn]="filterOption"
                    [trackBy]="trackOption"
                    (selectionChange)="onMonthSelected($event)"
                    placeholder="Select month">
                    <ng-template #selected let-item>
                      <div>{{ item.label }}</div>
                    </ng-template>
                    <ng-template #item let-option>
                      <div class="px-4 py-3">{{ option.label }}</div>
                    </ng-template>
                  </app-dropdown>
                </div>
              }

              @if (dateOptionForm.controls.dateRangeType.value === 'Custom') {
                <div class="grid grid-cols-2 gap-4">
                  <div>
                    <label class="label" for="custom-start-date">Start Date</label>
                    <app-date-picker
                      id="custom-start-date"
                      [formControl]="dateOptionForm.controls.customStartDate" />
                  </div>
                  <div>
                    <label class="label" for="custom-end-date">End Date</label>
                    <app-date-picker
                      id="custom-end-date"
                      [formControl]="dateOptionForm.controls.customEndDate" />
                  </div>
                </div>
              }

              <app-checkbox
                [formControl]="dateOptionForm.controls.isDefault"
                label="Default selection" />

              <div class="mt-6 flex w-full items-center justify-between">
                <div>
                  @if (isEditing() && option()) {
                    <app-button
                      text="Delete"
                      classes="btn-ghost"
                      color="Error"
                      type="button"
                      icon="delete"
                      (click)="onDelete()" />
                  }
                </div>
                <div class="flex gap-2">
                  <app-button
                    text="Cancel"
                    classes="btn-soft"
                    color="Secondary"
                    type="button"
                    (click)="onCancel()" />
                  <app-button
                    text="Save"
                    color="Primary"
                    type="submit"
                    form="dateOptionForm"
                    [disabled]="dateOptionForm.invalid" />
                </div>
              </div>
            </form>
          } @else {
            <div class="flex flex-col gap-4">
              <div class="flex items-center justify-between border-b border-base-content/10 pb-2">
                <h3 class="font-bold">Batch Preview ({{ batchOptions()?.length }} items)</h3>
                <app-button text="Single Mode" classes="btn-ghost btn-xs" (click)="cancelBatch()" />
              </div>

              <div class="max-h-[400px] overflow-y-auto pr-2">
                <div class="flex flex-col gap-2">
                  @for (opt of batchOptions(); track $index) {
                    <div class="flex items-center justify-between rounded-lg bg-base-200/50 p-3">
                      <div>
                        <div class="text-sm font-bold">{{ opt.label }}</div>
                        <div class="text-xs opacity-60">
                          {{ opt.dateRangeType }} {{ opt.year }}
                          @if (opt.customStartDate && opt.customEndDate) {
                            ({{ opt.customStartDate }} to {{ opt.customEndDate }})
                          }
                        </div>
                      </div>
                      <app-button
                        text=""
                        icon="delete"
                        classes="btn-ghost btn-sm text-error"
                        (click)="removeFromBatch($index)" />
                    </div>
                  }
                </div>
              </div>

              <div class="mt-4 flex justify-end gap-2">
                <app-button
                  text="Cancel"
                  classes="btn-soft"
                  color="Secondary"
                  (click)="onCancel()" />
                <app-button
                  [text]="'Create ' + batchOptions()?.length + ' Options'"
                  color="Primary"
                  [disabled]="batchOptions()!.length === 0"
                  (click)="onSubmit()" />
              </div>
            </div>
          }
        </div>
      }
    </app-modal>
  `,
})
export class DateOptionFormComponent {
  private readonly fb = inject(NonNullableFormBuilder);

  readonly isOpen = input.required<boolean>();
  readonly isEditing = input<boolean>(false);
  readonly option = input<DateOptionViewModel | null>(null);

  readonly save = output<DateOptionFormValue | DateOptionFormValue[]>();
  readonly delete = output<DateOptionViewModel>();
  readonly closeDialog = output<void>();

  protected readonly batchOptions = signal<DateOptionFormValue[] | null>(null);

  protected readonly dateRangeTypes: { label: string; value: DateRangeType }[] = [
    { label: 'Relative (dynamic)', value: 'Relative' },
    { label: 'Quarterly', value: 'Quarterly' },
    { label: 'Monthly', value: 'Monthly' },
    { label: 'Annual', value: 'Annual' },
    { label: 'Custom Range', value: 'Custom' },
  ];

  protected readonly relativeCodes: { label: string; value: RelativeCode }[] = [
    { label: 'Year to Date', value: 'YTD' },
    { label: 'Quarter to Date', value: 'QTD' },
    { label: 'Month to Date', value: 'MTD' },
    { label: 'Last 12 Months', value: 'LAST_12_MONTHS' },
    { label: 'Last 6 Months', value: 'LAST_6_MONTHS' },
    { label: 'Last 3 Months', value: 'LAST_3_MONTHS' },
    { label: 'Last Month', value: 'LAST_MONTH' },
    { label: 'Last Year', value: 'LAST_YEAR' },
  ];

  protected readonly quarters = [
    { label: 'Q1 (Jan-Mar)', value: 1 },
    { label: 'Q2 (Apr-Jun)', value: 2 },
    { label: 'Q3 (Jul-Sep)', value: 3 },
    { label: 'Q4 (Oct-Dec)', value: 4 },
  ];

  protected readonly months = [
    { label: 'January', value: 1 },
    { label: 'February', value: 2 },
    { label: 'March', value: 3 },
    { label: 'April', value: 4 },
    { label: 'May', value: 5 },
    { label: 'June', value: 6 },
    { label: 'July', value: 7 },
    { label: 'August', value: 8 },
    { label: 'September', value: 9 },
    { label: 'October', value: 10 },
    { label: 'November', value: 11 },
    { label: 'December', value: 12 },
  ];

  protected readonly dateOptionForm = this.fb.group<DateOptionFormModel>({
    label: this.fb.control('', Validators.required),
    dateRangeType: this.fb.control('Relative', Validators.required),
    relativeCode: this.fb.control(null),
    year: this.fb.control(new Date().getFullYear()),
    month: this.fb.control(null),
    quarter: this.fb.control(null),
    customStartDate: this.fb.control(null),
    customEndDate: this.fb.control(null),
    isDefault: this.fb.control(false),
  });

  constructor() {
    effect(() => {
      const option = this.option();
      if (option) {
        this.dateOptionForm.patchValue({
          label: option.label,
          dateRangeType: option.dateRangeType,
          relativeCode: option.relativeCode,
          year: option.year,
          month: option.month,
          quarter: option.quarter,
          customStartDate: option.customStartDate,
          customEndDate: option.customEndDate,
          isDefault: option.isDefault,
        });
      } else {
        this.batchOptions.set(null);
        this.dateOptionForm.reset({
          label: '',
          dateRangeType: 'Relative',
          relativeCode: 'YTD',
          year: new Date().getFullYear(),
          month: 1,
          quarter: 1,
          customStartDate: null,
          customEndDate: null,
          isDefault: false,
        });
      }
    });
  }

  private readonly typeValue = toSignal(this.dateOptionForm.controls.dateRangeType.valueChanges, {
    initialValue: this.dateOptionForm.controls.dateRangeType.value,
  });

  private readonly relativeCodeValue = toSignal(
    this.dateOptionForm.controls.relativeCode.valueChanges,
    {
      initialValue: this.dateOptionForm.controls.relativeCode.value,
    },
  );

  private readonly quarterValue = toSignal(this.dateOptionForm.controls.quarter.valueChanges, {
    initialValue: this.dateOptionForm.controls.quarter.value,
  });

  private readonly monthValue = toSignal(this.dateOptionForm.controls.month.valueChanges, {
    initialValue: this.dateOptionForm.controls.month.value,
  });

  protected readonly selectedDateRangeType = computed(
    () => this.dateRangeTypes.find((t) => t.value === this.typeValue()) || null,
  );

  protected readonly selectedRelativeCode = computed(
    () => this.relativeCodes.find((c) => c.value === this.relativeCodeValue()) || null,
  );

  protected readonly selectedQuarter = computed(
    () => this.quarters.find((q) => q.value === this.quarterValue()) || null,
  );

  protected readonly selectedMonth = computed(
    () => this.months.find((m) => m.value === this.monthValue()) || null,
  );

  protected onTypeSelected(option: { label: string; value: DateRangeType }): void {
    this.dateOptionForm.controls.dateRangeType.setValue(option.value);
  }

  protected onRelativeCodeSelected(option: { label: string; value: RelativeCode }): void {
    this.dateOptionForm.controls.relativeCode.setValue(option.value);
  }

  protected onQuarterSelected(option: { label: string; value: number }): void {
    this.dateOptionForm.controls.quarter.setValue(option.value);
  }

  protected onMonthSelected(option: { label: string; value: number }): void {
    this.dateOptionForm.controls.month.setValue(option.value);
  }

  protected onSubmit(): void {
    const batch = this.batchOptions();
    if (batch) {
      this.save.emit(batch);
      return;
    }

    if (this.dateOptionForm.invalid) return;
    this.save.emit(this.dateOptionForm.getRawValue());
  }

  protected generateBatch(): void {
    const type = this.dateOptionForm.controls.dateRangeType.value;
    const year = this.dateOptionForm.controls.year.value || new Date().getFullYear();
    const batch: DateOptionFormValue[] = [];

    if (type === 'Quarterly') {
      const ranges = [
        { start: '01-01', end: '03-31' },
        { start: '04-01', end: '06-30' },
        { start: '07-01', end: '09-30' },
        { start: '10-01', end: '12-31' },
      ];
      this.quarters.forEach((q, i) => {
        batch.push({
          label: `${year} - ${q.label.split(' ')[0]}`,
          dateRangeType: 'Quarterly',
          relativeCode: null,
          year: year,
          month: null,
          quarter: q.value,
          customStartDate: `${year}-${ranges[i].start}`,
          customEndDate: `${year}-${ranges[i].end}`,
          isDefault: false,
        });
      });
    } else if (type === 'Monthly') {
      this.months.forEach((m) => {
        const lastDay = new Date(year, m.value, 0).getDate();
        const monthStr = m.value.toString().padStart(2, '0');
        batch.push({
          label: `${m.label} ${year}`,
          dateRangeType: 'Monthly',
          relativeCode: null,
          year: year,
          month: m.value,
          quarter: null,
          customStartDate: `${year}-${monthStr}-01`,
          customEndDate: `${year}-${monthStr}-${lastDay.toString().padStart(2, '0')}`,
          isDefault: false,
        });
      });
    }

    this.batchOptions.set(batch);
  }

  protected removeFromBatch(index: number): void {
    const current = this.batchOptions();
    if (current) {
      const updated = [...current];
      updated.splice(index, 1);
      this.batchOptions.set(updated);
    }
  }

  protected cancelBatch(): void {
    this.batchOptions.set(null);
  }

  protected onCancel(): void {
    this.closeDialog.emit();
  }

  protected onDelete(): void {
    const option = this.option();
    if (option) {
      this.delete.emit(option);
    }
  }

  protected readonly filterOption = (
    option: { label: string; value: unknown },
    filterText: string,
  ): boolean => {
    return option.label.toLowerCase().includes(filterText.toLowerCase());
  };

  protected readonly trackOption = (
    _index: number,
    option: { label: string; value: unknown },
  ): unknown => {
    return option.value;
  };
}
