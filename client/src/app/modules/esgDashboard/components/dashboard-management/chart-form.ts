import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  output,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  FormControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { Button } from 'app/components/button/button';
import { DropDown } from 'app/components/dropdown/dropdown';
import { Icon } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import {
  ChartBindingModel,
  ChartMetricViewModel,
  ChartTypeViewModel,
  ChartViewModel,
  DataPointViewModel,
  SectionViewModel,
} from '../../../dataDashboards/viewmodels';
import { ChartPreviewComponent } from '../chart-preview/chart-preview';
import { filterOptionByLabel, trackOptionByValue } from './style-options/style-options';

type ChartFormModel = {
  title: FormControl<string>;
  chartTypeId: FormControl<number>;
  description: FormControl<string>;
  isActive: FormControl<boolean>;
  refreshIntervalSeconds: FormControl<number>;
  columnSpan: FormControl<number>;
  sectionId: FormControl<number | null>;
  gaugeMin: FormControl<number>;
  gaugeMax: FormControl<number>;
  gaugeAggregationStrategy: FormControl<string>;
};

export type ChartFormValue = Omit<
  ChartBindingModel,
  'dashboardId' | 'displayOrder' | 'sectionId'
> & {
  sectionId: number | null;
  gaugeMin: number;
  gaugeMax: number;
  gaugeAggregationStrategy: string;
};

@Component({
  selector: 'app-chart-form',
  imports: [
    Button,
    ChartPreviewComponent,
    CommonModule,
    DropDown,
    InputText,
    Modal,
    ReactiveFormsModule,
    Icon,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-modal
      [visible]="isOpen()"
      (visibleChange)="closeDialog.emit()"
      title="{{ isEditing() ? 'Edit' : 'Add' }} Chart"
      [width]="isEditing() ? 'Large' : 'Medium'">
      @if (isOpen()) {
        <div [class]="isEditing() ? 'grid grid-cols-2 gap-6' : ''">
          <form [formGroup]="chartForm" (ngSubmit)="onSubmit()" class="flex flex-col space-y-4">
            <app-input-text
              [formControl]="titleControl()"
              label="Title"
              placeholder="Chart title" />

            <div>
              <label class="label" for="chart-type-dropdown">Chart Type</label>
              <app-dropdown
                id="chart-type-dropdown"
                [items]="chartTypes()"
                [filterFn]="filterChartTypes"
                [trackBy]="trackChartType"
                [selectedItem]="selectedChartTypeComputed()"
                (selectionChange)="onChartTypeSelected($event)"
                placeholder="Select chart type">
                <ng-template #selected let-item>
                  <div>
                    {{ item.name }}
                  </div>
                </ng-template>
                <ng-template #item let-type>
                  <div class="px-4 py-3">
                    {{ type.name }}
                  </div>
                </ng-template>
              </app-dropdown>
              @if (chartTypeIdControl().value) {
                @for (type of chartTypes(); track type.id) {
                  @if (type.id === chartTypeIdControl().value && type.code === 'mixed') {
                    <div class="mt-2 alert py-2 text-sm alert-info">
                      <app-icon iconCode="info" />
                      <span
                        >For Mixed charts, use the "Metrics" button on the chart list to configure
                        individual series types (Bar, Line, etc.).</span
                      >
                    </div>
                  }
                }
              }
            </div>

            <app-input-text
              [formControl]="descriptionControl()"
              label="Description"
              placeholder="Chart description" />

            @if (getPreviewChartType() === 'gauge') {
              <div class="grid grid-cols-2 gap-4">
                <app-input-text
                  [formControl]="gaugeMinControl()"
                  label="Gauge Min"
                  type="number"
                  placeholder="0" />
                <app-input-text
                  [formControl]="gaugeMaxControl()"
                  label="Gauge Max"
                  type="number"
                  placeholder="100" />
              </div>
              <div>
                <label class="label" for="aggregation-dropdown">Aggregation Strategy</label>
                <app-dropdown
                  id="aggregation-dropdown"
                  [items]="aggregationOptions"
                  [filterFn]="filterOptionByLabel"
                  [trackBy]="trackOptionByValue"
                  [selectedItem]="getSelectedAggregationStrategy()"
                  (selectionChange)="onAggregationStrategySelected($event)"
                  placeholder="Select strategy">
                  <ng-template #selected let-item>
                    <div>{{ item.label }}</div>
                  </ng-template>
                  <ng-template #item let-option>
                    <div class="px-4 py-3">{{ option.label }}</div>
                  </ng-template>
                </app-dropdown>
              </div>
            }

            <div class="form-control">
              <label class="label cursor-pointer">
                <span class="label-text">Is Visible</span>
                <input
                  type="checkbox"
                  [formControl]="isActiveControl()"
                  class="checkbox checkbox-primary" />
              </label>
            </div>

            <div>
              <label class="label" for="section-dropdown">Section (Optional)</label>
              <app-dropdown
                id="section-dropdown"
                [items]="sections()"
                [filterFn]="filterSections"
                [trackBy]="trackSection"
                [selectedItem]="selectedSection()"
                [clearable]="true"
                (selectionChange)="onSectionSelected($event)"
                (cleared)="onClearSection()"
                placeholder="Select section or leave empty for root level">
                <ng-template #selected let-item>
                  <div>
                    {{ item?.title }}
                  </div>
                </ng-template>
                <ng-template #item let-section>
                  <div class="px-4 py-3">
                    {{ section.title }}
                  </div>
                </ng-template>
              </app-dropdown>
            </div>

            <div>
              <label class="label" for="column-span-dropdown">Column Span</label>
              <app-dropdown
                id="column-span-dropdown"
                [items]="columnSpanOptions()"
                [filterFn]="filterOptionByLabel"
                [trackBy]="trackOptionByValue"
                [selectedItem]="getSelectedColumnSpan()"
                (selectionChange)="onColumnSpanSelected($event)"
                placeholder="Select column span">
                <ng-template #selected let-item>
                  <div>{{ item.label }}</div>
                </ng-template>
                <ng-template #item let-option>
                  <div class="px-4 py-3">{{ option.label }}</div>
                </ng-template>
              </app-dropdown>
            </div>

            <div class="mt-6 flex items-center justify-between">
              <div>
                @if (isEditing() && chart()) {
                  <app-button
                    text="Delete"
                    color="Error"
                    type="button"
                    icon="delete"
                    (click)="onDelete()" />
                }
              </div>
              <div class="flex gap-2">
                <app-button text="Cancel" color="Secondary" type="button" (click)="onCancel()" />
                <app-button
                  text="Save"
                  color="Primary"
                  type="submit"
                  [disabled]="chartForm.invalid" />
              </div>
            </div>
          </form>

          @if (isEditing()) {
            <div class="space-y-2">
              <app-chart-preview
                [chartType]="getPreviewChartType()"
                [title]="getPreviewTitle()"
                [description]="getPreviewDescription()"
                [metrics]="metrics()"
                [metricNames]="metricNames()"
                [unitOfMeasures]="unitOfMeasures()"
                [dataPoints]="dataPoints()"
                [gaugeMin]="getGaugeMinValue()"
                [gaugeMax]="getGaugeMaxValue()"
                [gaugeAggregationStrategy]="getGaugeAggregationStrategy()" />
            </div>
          }
        </div>
      }
    </app-modal>
  `,
})
export class ChartFormComponent {
  protected readonly filterOptionByLabel = filterOptionByLabel;
  protected readonly trackOptionByValue = trackOptionByValue;

  private readonly fb = inject(NonNullableFormBuilder);

  readonly isOpen = input.required<boolean>();
  readonly isEditing = input<boolean>(false);
  readonly chart = input<ChartViewModel | null>(null);
  readonly chartTypes = input<ChartTypeViewModel[]>([]);
  readonly metrics = input.required<ChartMetricViewModel[]>();
  readonly metricNames = input.required<Map<number, string>>();
  readonly unitOfMeasures = input.required<Map<number, string>>();
  readonly dataPoints = input.required<DataPointViewModel[]>();
  readonly getChartTypeCode = input.required<(id: number) => string>();
  readonly dashboardColumnCount = input<number>(2);
  /** Section ID for new items added to a section */
  readonly sectionId = input<number | null>(null);
  /** Available sections for associating charts */
  readonly sections = input<SectionViewModel[]>([]);

  /** Emitted when Save is clicked with the chart form value */
  readonly save = output<ChartFormValue>();
  /** Emitted when the item is deleted */
  readonly delete = output<ChartViewModel>();
  /** Emitted when the dialog should close */
  readonly closeDialog = output<void>();

  protected readonly columnSpanOptions = computed(() => {
    const section = this.selectedSection();
    const maxCols = section ? section.columnCount : this.dashboardColumnCount() || 2;
    return Array.from({ length: maxCols }, (_, i) => ({
      label: i + 1 === 1 ? '1 Column' : `${i + 1} Columns`,
      value: i + 1,
    }));
  });

  protected readonly aggregationOptions = [
    { label: 'Latest', value: 'latest' },
    { label: 'Average', value: 'average' },
    { label: 'First', value: 'first' },
    { label: 'Sum', value: 'sum' },
  ];

  protected readonly chartForm = this.fb.group<ChartFormModel>({
    title: this.fb.control('', Validators.required),
    chartTypeId: this.fb.control(0, Validators.required),
    description: this.fb.control(''),
    isActive: this.fb.control(true),
    refreshIntervalSeconds: this.fb.control(0, Validators.min(0)),
    columnSpan: this.fb.control(1),
    sectionId: this.fb.control(null),
    gaugeMin: this.fb.control(0),
    gaugeMax: this.fb.control(100),
    gaugeAggregationStrategy: this.fb.control('latest'),
  });

  protected readonly chartTypeIdValue = toSignal(this.chartForm.controls.chartTypeId.valueChanges, {
    initialValue: this.chartForm.controls.chartTypeId.value,
  });

  protected readonly sectionIdValue = toSignal(this.chartForm.controls.sectionId.valueChanges, {
    initialValue: this.chartForm.controls.sectionId.value,
  });

  protected readonly selectedChartTypeComputed = computed(() => {
    const chartTypeId = this.chartTypeIdValue();
    if (!chartTypeId) return null;
    return this.chartTypes().find((ct) => ct.id === chartTypeId) || null;
  });

  protected readonly selectedSection = computed(() => {
    const sectionId = this.sectionIdValue();
    if (!sectionId) return null;
    return this.sections().find((s) => s.id === sectionId) ?? null;
  });

  constructor() {
    effect(() => {
      const chart = this.chart();
      if (chart) {
        this.createFormWithData(chart);
      } else {
        this.createEmptyForm();
      }
    });
  }

  protected readonly titleControl = () => this.getFormControl('title');
  protected readonly chartTypeIdControl = () => this.getFormControl('chartTypeId');
  protected readonly descriptionControl = () => this.getFormControl('description');
  protected readonly isActiveControl = () => this.getFormControl('isActive');
  protected readonly refreshIntervalControl = () => this.getFormControl('refreshIntervalSeconds');
  protected readonly columnSpanControl = () => this.getFormControl('columnSpan');
  protected readonly sectionIdControl = () => this.getFormControl('sectionId');
  protected readonly gaugeMinControl = () => this.getFormControl('gaugeMin');
  protected readonly gaugeMaxControl = () => this.getFormControl('gaugeMax');
  protected readonly gaugeAggregationStrategyControl = () =>
    this.getFormControl('gaugeAggregationStrategy');

  protected readonly filterChartTypes = (type: ChartTypeViewModel, filterText: string): boolean => {
    return type.name.toLowerCase().includes(filterText.toLowerCase());
  };

  protected readonly trackChartType = (index: number, item: ChartTypeViewModel): number => {
    return item.id;
  };

  protected onChartTypeSelected(chartType: ChartTypeViewModel): void {
    (this.chartTypeIdControl() as FormControl<number>).patchValue(chartType.id);
  }

  protected readonly filterSections = (section: SectionViewModel, filterText: string): boolean => {
    return section?.title?.toLowerCase().includes(filterText.toLowerCase()) ?? false;
  };

  protected readonly trackSection = (index: number, item: SectionViewModel): number => {
    return item.id;
  };

  protected onSectionSelected(section: SectionViewModel | null): void {
    (this.sectionIdControl() as FormControl<number | null>).patchValue(section?.id ?? null);
  }

  protected onClearSection(): void {
    (this.sectionIdControl() as FormControl<number | null>).patchValue(null);
  }

  protected getSelectedColumnSpan(): { label: string; value: number } | null {
    const value = this.columnSpanControl().value;
    return this.columnSpanOptions().find((o) => o.value === value) ?? null;
  }

  protected onColumnSpanSelected(option: { label: string; value: number }): void {
    (this.columnSpanControl() as FormControl<number>).patchValue(option.value);
  }

  protected getSelectedAggregationStrategy(): { label: string; value: string } | null {
    const value = this.gaugeAggregationStrategyControl().value;
    return this.aggregationOptions.find((o) => o.value === value) ?? null;
  }

  protected onAggregationStrategySelected(option: { label: string; value: string }): void {
    (this.gaugeAggregationStrategyControl() as FormControl<string>).patchValue(option.value);
  }

  protected onSubmit(): void {
    if (this.chartForm.invalid) return;
    const rawValue = this.chartForm.getRawValue();
    let configurationJson: string | null = null;
    if (rawValue.chartTypeId && this.getChartTypeCode()(rawValue.chartTypeId) === 'gauge') {
      configurationJson = JSON.stringify({
        min: rawValue.gaugeMin ?? 0,
        max: rawValue.gaugeMax ?? 100,
        aggregationStrategy: rawValue.gaugeAggregationStrategy ?? 'latest',
      });
    }
    this.save.emit({
      ...rawValue,
      configurationJson: configurationJson,
    });
  }

  protected onCancel(): void {
    this.closeDialog.emit();
  }

  protected onDelete(): void {
    const chart = this.chart();
    if (chart) {
      this.delete.emit(chart);
    }
  }

  protected getPreviewChartType(): string {
    try {
      const chartTypeId = this.chartTypeIdControl()?.value;
      return this.getChartTypeCode()(Number(chartTypeId) || 0);
    } catch {
      return 'bar';
    }
  }

  protected getPreviewTitle(): string {
    const value = this.titleControl().value;
    return (value && String(value)) || 'Chart Preview';
  }

  protected getGaugeMinValue(): number {
    const val = this.gaugeMinControl().value;
    return typeof val === 'number' ? val : parseInt(val as string, 10) || 0;
  }

  protected getGaugeMaxValue(): number {
    const val = this.gaugeMaxControl().value;
    return typeof val === 'number' ? val : parseInt(val as string, 10) || 100;
  }

  protected getGaugeAggregationStrategy(): 'sum' | 'average' | 'latest' | 'first' {
    const val = this.gaugeAggregationStrategyControl().value;
    if (typeof val === 'string' && ['sum', 'average', 'latest', 'first'].includes(val)) {
      return val as 'sum' | 'average' | 'latest' | 'first';
    }
    return 'latest';
  }

  protected getPreviewDescription(): string {
    const value = this.descriptionControl().value;
    return (value && String(value)) || '';
  }

  private createEmptyForm() {
    this.chartForm.reset({
      title: '',
      chartTypeId: 0,
      description: '',
      isActive: true,
      refreshIntervalSeconds: 0,
      columnSpan: 1,
      sectionId: this.sectionId() ?? null,
      gaugeMin: 0,
      gaugeMax: 100,
      gaugeAggregationStrategy: 'latest',
    });
    return this.chartForm;
  }

  private createFormWithData(chart: ChartViewModel) {
    let gaugeMin = 0;
    let gaugeMax = 100;
    let gaugeAggregationStrategy = 'latest';

    if (chart.configurationJson) {
      try {
        const config = JSON.parse(chart.configurationJson);
        gaugeMin =
          typeof config.min === 'number'
            ? config.min
            : typeof config.min === 'string'
              ? Number(config.min)
              : 0;
        gaugeMax =
          typeof config.max === 'number'
            ? config.max
            : typeof config.max === 'string'
              ? Number(config.max)
              : 100;
        if (config.aggregationStrategy) {
          gaugeAggregationStrategy = config.aggregationStrategy;
        }
      } catch {
        // Use defaults if JSON parsing fails
      }
    }

    this.chartForm.patchValue({
      title: chart.title,
      chartTypeId: chart.chartTypeId,
      description: chart.description || '',
      isActive: chart.isActive,
      refreshIntervalSeconds: chart.refreshIntervalSeconds,
      columnSpan: chart.columnSpan || 1,
      sectionId: chart.sectionId ?? null,
      gaugeMin: gaugeMin,
      gaugeMax: gaugeMax,
      gaugeAggregationStrategy: gaugeAggregationStrategy,
    });
    return this.chartForm;
  }

  private getFormControl(name: keyof ChartFormModel) {
    return this.chartForm.controls[name];
  }
}
