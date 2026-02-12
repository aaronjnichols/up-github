import { CommonModule } from '@angular/common';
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
import { JSONContent } from '@tiptap/core';
import { ColDef } from 'ag-grid-community';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { DatePicker } from 'app/components/date-picker/date-picker';
import { DropDown } from 'app/components/dropdown/dropdown';
import { Icon } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { TiptapUtils } from 'app/components/rich-text-editor/tiptap-utils';
import { Table } from 'app/components/table/table';
import {
  ChartBindingModel,
  ChartMetricViewModel,
  ChartTypeViewModel,
  ChartViewModel,
  DataPointViewModel,
  SectionViewModel,
} from '../../../dataDashboards/viewmodels';
import { ChartPreviewComponent } from '../chart-preview/chart-preview';
import {
  BACKGROUND_COLOR_OPTIONS,
  BORDER_COLOR_OPTIONS,
  METRIC_COLOR_OPTIONS,
} from './color-options';
import { ColorPickerComponent } from './color-picker';
import { DASHBOARD_RICH_TEXT_TOOLBAR_CONFIG } from './rich-text-toolbar-config';
import {
  BORDER_STYLE_OPTIONS,
  BorderStylePickerComponent,
  ColumnOffsetPickerComponent,
  ColumnSpanPickerComponent,
  filterOptionByLabel,
  trackOptionByValue,
} from './style-options';
import { ThemeToggleComponent } from './theme-toggle';

type ChartFormModel = {
  title: FormControl<string>;
  chartTypeId: FormControl<number>;
  content: FormControl<string | JSONContent>;
  isActive: FormControl<boolean>;
  refreshIntervalSeconds: FormControl<number>;
  columnSpan: FormControl<number>;
  columnOffset: FormControl<number>;
  sectionId: FormControl<number | null>;
  gaugeMin: FormControl<number>;
  gaugeMax: FormControl<number>;
  gaugeAggregationStrategy: FormControl<string>;
  showPieAggregationStrategy: FormControl<boolean>;
  backgroundColor: FormControl<string>;
  textColor: FormControl<string>;
  lineColor: FormControl<string>;
  showBorder: FormControl<boolean>;
  borderStyle: FormControl<string>;
};

export type ChartFormValue = Omit<
  ChartBindingModel,
  'dashboardId' | 'displayOrder' | 'sectionId' | 'description'
> & {
  sectionId: number | null;
  description: null;
  columnOffset: number;
  gaugeMin: number;
  gaugeMax: number;
  gaugeAggregationStrategy: string;
  backgroundColor: string;
  textColor: string;
  lineColor: string;
};

@Component({
  selector: 'app-chart-form',
  imports: [
    BorderStylePickerComponent,
    Button,
    Card,
    ChartPreviewComponent,
    ColorPickerComponent,
    ColumnOffsetPickerComponent,
    ColumnSpanPickerComponent,
    CommonModule,
    DatePicker,
    DropDown,
    Icon,
    InputText,
    Modal,
    ReactiveFormsModule,
    RichTextEditor,
    Table,
    ThemeToggleComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-modal
      [visible]="isOpen()"
      (visibleChange)="closeDialog.emit()"
      title="{{ isEditing() ? 'Edit' : 'Add' }} Chart"
      [width]="isEditing() ? 'Full' : 'Medium'">
      @if (isOpen()) {
        <div [class]="metrics().length > 0 ? 'grid grid-cols-2 gap-6' : ''">
          <div class="flex flex-col">
            <div role="tablist" class="tabs-box mb-4 tabs tabs-sm">
              <button
                role="tab"
                type="button"
                class="tab"
                [class.tab-active]="activeTab() === 'settings'"
                (click)="activeTab.set('settings')">
                Settings
              </button>
              <button
                role="tab"
                type="button"
                class="tab"
                [class.tab-active]="activeTab() === 'styling'"
                (click)="activeTab.set('styling')">
                Styling
              </button>
            </div>

            <form
              id="chartForm"
              [formGroup]="chartForm"
              (ngSubmit)="onSubmit()"
              class="flex flex-col space-y-4">
              @if (activeTab() === 'settings') {
                <div class="flex flex-col gap-4">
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
                              >For Mixed charts, use the "Metrics" button on the chart list to
                              configure individual series types (Bar, Line, etc.).</span
                            >
                          </div>
                        }
                      }
                    }
                  </div>

                  <app-rich-text-editor
                    [formControl]="contentControl()"
                    [toolbarConfig]="toolbarConfig"
                    label="Content"
                    placeholder="Chart content"
                    [minHeight]="150" />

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
                  @if (getPreviewChartType() === 'pie') {
                    <label class="label cursor-pointer justify-start gap-3">
                      <input
                        id="show-pie-aggregation-strategy-toggle"
                        type="checkbox"
                        class="toggle toggle-primary toggle-sm"
                        [formControl]="showPieAggregationStrategyControl()" />
                      <span class="label-text">Show Aggregation Strategy</span>
                    </label>
                  }

                  <label class="label cursor-pointer justify-start gap-3">
                    <input
                      id="chart-is-visible-toggle"
                      type="checkbox"
                      class="toggle toggle-primary toggle-sm"
                      [formControl]="isActiveControl()" />
                    <span class="label-text">Is Visible</span>
                  </label>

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
                          {{ formatTitle(item?.title || item?.content) }}
                        </div>
                      </ng-template>
                      <ng-template #item let-section>
                        <div class="px-4 py-3">
                          {{ formatTitle(section.title || section.content) }}
                        </div>
                      </ng-template>
                    </app-dropdown>
                  </div>

                  <div>
                    <div class="label pt-0!">Column Span</div>
                    <app-column-span-picker
                      [value]="getSpanValue()"
                      [maxColumns]="maxColumns()"
                      (valueChange)="onColumnSpanSelected($event)" />
                  </div>

                  <div>
                    <div class="label pt-0!">Column Offset</div>
                    <app-column-offset-picker
                      [value]="getOffsetValue()"
                      [maxColumns]="maxColumns()"
                      (valueChange)="onColumnOffsetSelected($event)" />
                  </div>
                </div>
              }

              @if (activeTab() === 'styling') {
                <div class="space-y-6">
                  <div
                    class="flex flex-col gap-4 rounded-lg border border-base-300 bg-base-300/30 p-4">
                    <div class="flex items-center gap-2 border-b border-base-content/10 pb-2">
                      <app-icon iconCode="style" class="text-primary" />
                      <h4 class="text-xs font-bold opacity-60">Chart Styling</h4>
                    </div>
                    <div class="space-y-4">
                      <div>
                        <div class="label pt-0!">Background</div>
                        <app-color-picker
                          [value]="chartForm.controls.backgroundColor.value"
                          [options]="backgroundColorOptions"
                          (valueChange)="onBackgroundColorChanged($event || '')" />
                      </div>
                      <div>
                        <div class="label pt-0!">Text Color</div>
                        <app-color-picker
                          [value]="chartForm.controls.textColor.value"
                          [options]="metricColorOptions"
                          (valueChange)="onTextColorChanged($event || '')" />
                      </div>
                      <div>
                        <div class="label pt-0!">Line/Border Color</div>
                        <app-color-picker
                          [value]="chartForm.controls.lineColor.value"
                          [options]="borderColorOptions"
                          (valueChange)="onLineColorChanged($event || '')" />
                      </div>

                      <div class="pt-2">
                        <div class="form-control">
                          <label class="label cursor-pointer justify-start! gap-4">
                            <input
                              type="checkbox"
                              [formControl]="showBorderControl()"
                              class="checkbox checkbox-sm checkbox-primary" />
                            <span class="label-text font-medium">Show Card Border</span>
                          </label>
                        </div>
                      </div>

                      @if (showBorderControl().value) {
                        <div>
                          <div class="label pt-0!">Border Style</div>
                          <app-border-style-picker
                            [value]="getBorderStyleValue()"
                            (valueChange)="onBorderStyleSelected($event)" />
                        </div>
                      }
                    </div>
                  </div>
                </div>
              }

              <ng-template #footer>
                <div class="mt-6 flex w-full items-center justify-between">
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
                    <app-button
                      text="Cancel"
                      color="Secondary"
                      type="button"
                      (click)="onCancel()" />
                    <app-button
                      text="Save"
                      color="Primary"
                      type="submit"
                      form="chartForm"
                      [disabled]="chartForm.invalid" />
                  </div>
                </div>
              </ng-template>
            </form>
          </div>

          @if (metrics().length > 0) {
            <div class="flex flex-col">
              <div class="mb-3 flex items-center justify-between">
                <h3 class="text-sm font-semibold text-base-content/60">Preview</h3>
                <app-theme-toggle [(isDark)]="previewIsDark" />
              </div>
              <div class="mb-4 grid grid-cols-2 gap-4">
                <div>
                  <label for="previewStartDate" class="mb-2 block text-sm font-medium">
                    Start Date
                  </label>
                  <app-date-picker
                    id="previewStartDate"
                    [(value)]="selectedStartDate"
                    [max]="selectedEndDate()" />
                </div>
                <div>
                  <label for="previewEndDate" class="mb-2 block text-sm font-medium">
                    End Date
                  </label>
                  <app-date-picker
                    id="previewEndDate"
                    [(value)]="selectedEndDate"
                    [min]="selectedStartDate()" />
                </div>
              </div>
              <div
                class="space-y-2 rounded-lg p-4 transition-colors"
                [attr.data-theme]="previewIsDark() ? 'dark' : 'light'">
                <app-card
                  [backgroundColor]="getPreviewBackgroundColor()"
                  [textColor]="getPreviewTextColor()"
                  [borderColor]="getPreviewLineColor()"
                  [bordered]="getPreviewShowBorder()"
                  [borderStyle]="getPreviewBorderStyle()">
                  <app-chart-preview
                    [chartType]="getPreviewChartType()"
                    [content]="getPreviewContent()"
                    [metrics]="metrics()"
                    [metricNames]="metricNames()"
                    [unitOfMeasures]="unitOfMeasures()"
                    [dataPoints]="filteredPreviewDataPoints()"
                    [gaugeMin]="getGaugeMinValue()"
                    [gaugeMax]="getGaugeMaxValue()"
                    [gaugeAggregationStrategy]="getGaugeAggregationStrategy()"
                    [showPieAggregationStrategy]="getShowPieAggregationStrategy()"
                    [backgroundColor]="getPreviewBackgroundColor()"
                    [textColor]="getPreviewTextColor()"
                    [lineColor]="getPreviewLineColor()"
                    [showNoDataOverlay]="false" />
                </app-card>
              </div>
              <div class="mt-4">
                <h4 class="mb-2 text-sm font-semibold text-base-content/60">Data Points</h4>
                <app-table
                  [rowData]="filteredPreviewDataPoints()"
                  [columnDefs]="previewTableColumnDefs()"
                  classes="w-full" />
              </div>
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

  protected readonly metricColorOptions = METRIC_COLOR_OPTIONS;
  protected readonly backgroundColorOptions = BACKGROUND_COLOR_OPTIONS;
  protected readonly borderColorOptions = BORDER_COLOR_OPTIONS;
  protected readonly borderStyleOptions = BORDER_STYLE_OPTIONS;

  private readonly fb = inject(NonNullableFormBuilder);

  readonly isOpen = input.required<boolean>();
  /** Indicates whether the form is editing an existing chart or creating a new one. */
  readonly isEditing = input<boolean>(false);
  /** Chart being edited; null when creating a new chart. */
  readonly chart = input<ChartViewModel | null>(null);
  /** Available chart types the user can choose from. */
  readonly chartTypes = input<ChartTypeViewModel[]>([]);
  readonly metrics = input.required<ChartMetricViewModel[]>();
  readonly metricNames = input.required<Map<number, string>>();
  readonly unitOfMeasures = input.required<Map<number, string>>();
  readonly dataPoints = input.required<DataPointViewModel[]>();
  readonly getChartTypeCode = input.required<(id: number) => string>();
  /** Maximum number of columns available in the dashboard layout grid. */
  readonly dashboardColumnCount = input<number>(2);
  /** Section ID for new items added to a section */
  readonly sectionId = input<number | null>(null);
  /** Available sections for associating charts */
  readonly sections = input<SectionViewModel[]>([]);

  readonly activeTab = signal<'settings' | 'styling'>('settings');
  protected readonly previewIsDark = signal(false);
  protected readonly selectedStartDate = signal<string>(
    this.formatDateToISO(this.getDefaultStartDate()),
  );
  protected readonly selectedEndDate = signal<string>(
    this.formatDateToISO(this.getDefaultEndDate()),
  );

  /** Emitted when Save is clicked with the chart form value */
  readonly save = output<ChartFormValue>();
  /** Emitted when the item is deleted */
  readonly delete = output<ChartViewModel>();
  /** Emitted when the dialog should close */
  readonly closeDialog = output<void>();

  protected readonly maxColumns = computed(() => {
    const section = this.selectedSection();
    return section ? section.columnCount : this.dashboardColumnCount() || 2;
  });

  protected readonly aggregationOptions = [
    { label: 'Latest', value: 'latest' },
    { label: 'Average', value: 'average' },
    { label: 'First', value: 'first' },
    { label: 'Sum', value: 'sum' },
  ];
  protected readonly toolbarConfig = DASHBOARD_RICH_TEXT_TOOLBAR_CONFIG;

  protected readonly chartForm = this.fb.group<ChartFormModel>({
    title: this.fb.control('', Validators.required),
    chartTypeId: this.fb.control(0, Validators.required),
    content: this.fb.control({ type: 'doc', content: [] } as JSONContent),
    isActive: this.fb.control(true),
    refreshIntervalSeconds: this.fb.control(0, Validators.min(0)),
    columnSpan: this.fb.control(1),
    columnOffset: this.fb.control(0),
    sectionId: this.fb.control(null),
    gaugeMin: this.fb.control(0),
    gaugeMax: this.fb.control(100),
    gaugeAggregationStrategy: this.fb.control('latest'),
    showPieAggregationStrategy: this.fb.control(true),
    backgroundColor: this.fb.control(''),
    textColor: this.fb.control(''),
    lineColor: this.fb.control(''),
    showBorder: this.fb.control(false),
    borderStyle: this.fb.control('solid'),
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
  protected readonly filteredPreviewDataPoints = computed(() => {
    const dataPoints = this.dataPoints();
    const metricIds = new Set(this.metrics().map((metric) => metric.metricId));
    if (metricIds.size === 0) {
      return [];
    }
    const [startDateMs, endDateMs] = this.resolveDateRangeInUtcMilliseconds();
    return dataPoints.filter(
      (dp) =>
        metricIds.has(dp.metricId) &&
        dp.entryDateUtc >= startDateMs &&
        dp.entryDateUtc <= endDateMs,
    );
  });
  protected readonly previewTableColumnDefs = computed<ColDef<DataPointViewModel>[]>(() => [
    {
      field: 'entryDateUtc',
      headerName: 'Entry Date',
      valueFormatter: (params: { value: number }) => this.formatUtcDateOnly(params.value),
      width: 130,
    },
    {
      field: 'metricId',
      headerName: 'Metric',
      valueFormatter: (params: { value: number }) =>
        this.metricNames().get(params.value) || 'Unknown',
      flex: 1,
    },
    {
      headerName: 'Value',
      valueGetter: (params: { data: DataPointViewModel | undefined }) => {
        if (!params.data) return '';
        if (typeof params.data.textValue === 'string' && params.data.textValue.trim().length > 0) {
          return TiptapUtils.getPlainText(params.data.textValue);
        }
        return params.data.numericValue ?? '';
      },
      flex: 1,
    },
  ]);

  constructor() {
    effect(() => {
      const chart = this.chart();
      if (chart) {
        this.createFormWithData(chart);
      } else {
        this.createEmptyForm();
      }
    });

    effect(() => {
      if (this.isOpen()) {
        this.activeTab.set('settings');
        this.selectedStartDate.set(this.formatDateToISO(this.getDefaultStartDate()));
        this.selectedEndDate.set(this.formatDateToISO(this.getDefaultEndDate()));
      }
    });
  }

  protected readonly titleControl = () => this.getFormControl('title') as FormControl<string>;
  protected readonly chartTypeIdControl = () => this.getFormControl('chartTypeId');
  protected readonly contentControl = () => this.getFormControl('content');
  protected readonly isActiveControl = () => this.getFormControl('isActive');
  protected readonly refreshIntervalControl = () => this.getFormControl('refreshIntervalSeconds');
  protected readonly columnSpanControl = () => this.getFormControl('columnSpan');
  protected readonly columnOffsetControl = () => this.getFormControl('columnOffset');
  protected readonly sectionIdControl = () => this.getFormControl('sectionId');
  protected readonly gaugeMinControl = () => this.getFormControl('gaugeMin');
  protected readonly gaugeMaxControl = () => this.getFormControl('gaugeMax');
  protected readonly gaugeAggregationStrategyControl = () =>
    this.getFormControl('gaugeAggregationStrategy');
  protected readonly showPieAggregationStrategyControl = () =>
    this.getFormControl('showPieAggregationStrategy');
  protected readonly backgroundColorControl = () => this.getFormControl('backgroundColor');
  protected readonly textColorControl = () => this.getFormControl('textColor');
  protected readonly lineColorControl = () => this.getFormControl('lineColor');
  protected readonly showBorderControl = () => this.getFormControl('showBorder');
  protected readonly borderStyleControl = () => this.getFormControl('borderStyle');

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
    return this.formatTitle(section?.title || section?.content)
      .toLowerCase()
      .includes(filterText.toLowerCase());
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

  protected getSpanValue(): number {
    const val = this.columnSpanControl().value;
    return typeof val === 'number' ? val : 1;
  }

  protected getOffsetValue(): number {
    const val = this.columnOffsetControl().value;
    return typeof val === 'number' ? val : 0;
  }

  protected getBorderStyleValue(): string {
    const val = this.borderStyleControl().value;
    return typeof val === 'string' ? val : 'solid';
  }

  protected onColumnSpanSelected(value: number): void {
    (this.columnSpanControl() as FormControl<number>).patchValue(value);
  }

  protected onColumnOffsetSelected(value: number): void {
    (this.columnOffsetControl() as FormControl<number>).patchValue(value);
  }

  protected getSelectedAggregationStrategy(): { label: string; value: string } | null {
    const value = this.gaugeAggregationStrategyControl().value;
    return this.aggregationOptions.find((o: { value: string }) => o.value === value) ?? null;
  }

  protected onAggregationStrategySelected(option: { label: string; value: string }): void {
    (this.gaugeAggregationStrategyControl() as FormControl<string>).patchValue(option.value);
  }

  protected onBorderStyleSelected(value: string): void {
    (this.borderStyleControl() as FormControl<string>).patchValue(value);
  }

  protected onBackgroundColorChanged(color: string): void {
    this.chartForm.controls.backgroundColor.patchValue(color);
  }

  protected onTextColorChanged(color: string): void {
    this.chartForm.controls.textColor.patchValue(color);
  }

  protected onLineColorChanged(color: string): void {
    this.chartForm.controls.lineColor.patchValue(color);
  }

  protected onSubmit(): void {
    if (this.chartForm.invalid) return;
    const rawValue = this.chartForm.getRawValue();
    const title = rawValue.title;
    const content =
      typeof rawValue.content === 'string' ? rawValue.content : JSON.stringify(rawValue.content);
    const config: Record<string, unknown> = {
      backgroundColor: rawValue.backgroundColor,
      textColor: rawValue.textColor,
      lineColor: rawValue.lineColor,
      showBorder: rawValue.showBorder,
      borderStyle: rawValue.borderStyle,
    };
    if (rawValue.chartTypeId && this.getChartTypeCode()(rawValue.chartTypeId) === 'gauge') {
      config['min'] = rawValue.gaugeMin ?? 0;
      config['max'] = rawValue.gaugeMax ?? 100;
      config['aggregationStrategy'] = rawValue.gaugeAggregationStrategy ?? 'latest';
    }
    if (rawValue.chartTypeId && this.getChartTypeCode()(rawValue.chartTypeId) === 'pie') {
      config['showPieAggregationStrategy'] = rawValue.showPieAggregationStrategy ?? true;
    }
    this.save.emit({
      ...rawValue,
      title,
      description: null,
      content,
      configurationJson: JSON.stringify(config),
    } as ChartFormValue);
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

  protected formatTitle(title: string | null | undefined): string {
    return TiptapUtils.getPlainText(title);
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
    return value || 'Chart Preview';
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

  protected getShowPieAggregationStrategy(): boolean {
    return this.showPieAggregationStrategyControl().value !== false;
  }

  protected getPreviewContent(): string | JSONContent {
    const value = this.contentControl().value;
    if (!value || typeof value === 'number' || typeof value === 'boolean') {
      return '';
    }
    return value;
  }

  protected getPreviewBackgroundColor(): string | undefined {
    return this.chartForm.controls.backgroundColor.value || undefined;
  }

  protected getPreviewTextColor(): string | undefined {
    return this.chartForm.controls.textColor.value || undefined;
  }

  protected getPreviewLineColor(): string | undefined {
    return this.chartForm.controls.lineColor.value || undefined;
  }

  protected getPreviewShowBorder(): boolean {
    return this.chartForm.controls.showBorder.value;
  }

  protected getPreviewBorderStyle(): string {
    return this.chartForm.controls.borderStyle.value;
  }

  private createEmptyForm() {
    this.chartForm.reset({
      title: '',
      chartTypeId: 0,
      content: { type: 'doc', content: [] },
      isActive: true,
      refreshIntervalSeconds: 0,
      columnSpan: 1,
      columnOffset: 0,
      sectionId: this.sectionId() ?? null,
      gaugeMin: 0,
      gaugeMax: 100,
      gaugeAggregationStrategy: 'latest',
      showPieAggregationStrategy: true,
      backgroundColor: '',
      textColor: '',
      lineColor: '',
      showBorder: false,
      borderStyle: 'solid',
    });
    return this.chartForm;
  }

  private createFormWithData(chart: ChartViewModel) {
    let gaugeMin = 0;
    let gaugeMax = 100;
    let gaugeAggregationStrategy = 'latest';
    let showPieAggregationStrategy = true;
    let backgroundColor = '';
    let textColor = '';
    let lineColor = '';
    let showBorder = false;
    let borderStyle = 'solid';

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
        showPieAggregationStrategy = config.showPieAggregationStrategy !== false;
        backgroundColor = config.backgroundColor || '';
        textColor = config.textColor || '';
        lineColor = config.lineColor || '';
        showBorder = config.showBorder || false;
        borderStyle = config.borderStyle || 'solid';
      } catch {
        // Use defaults if JSON parsing fails
      }
    }

    this.chartForm.patchValue({
      title: chart.title || '',
      chartTypeId: chart.chartTypeId,
      content: this.parseContent(chart.content || ''),
      isActive: chart.isActive,
      refreshIntervalSeconds: chart.refreshIntervalSeconds,
      columnOffset: chart.columnOffset || 0,
      columnSpan: chart.columnSpan || 1,
      sectionId: chart.sectionId ?? null,
      gaugeMin: gaugeMin,
      gaugeMax: gaugeMax,
      gaugeAggregationStrategy: gaugeAggregationStrategy,
      showPieAggregationStrategy: showPieAggregationStrategy,
      backgroundColor: backgroundColor,
      textColor: textColor,
      lineColor: lineColor,
      showBorder: showBorder,
      borderStyle: borderStyle,
    });
    return this.chartForm;
  }

  private parseContent(content: string): JSONContent {
    if (!content) return { type: 'doc', content: [] };

    let processedContent = content;
    let suffix = '';

    // Check if there's a suffix like " (Copy)" after the JSON
    if (content.trim().startsWith('{')) {
      const copyMatch = content.match(/^(\{.+\})\s*(\(.+\))$/);
      if (copyMatch) {
        processedContent = copyMatch[1];
        suffix = ' ' + copyMatch[2];
      }
    }

    try {
      const parsed = JSON.parse(processedContent);
      if (typeof parsed === 'object' && parsed !== null) {
        const jsonContent = parsed as JSONContent;

        // If there's a suffix, append it to the last text node or create a new one
        if (suffix && jsonContent.content && jsonContent.content.length > 0) {
          const lastNode = jsonContent.content[jsonContent.content.length - 1];
          if (lastNode.type === 'paragraph' && lastNode.content) {
            const lastTextNode = lastNode.content[lastNode.content.length - 1];
            if (lastTextNode && lastTextNode.type === 'text') {
              lastTextNode.text += suffix;
            } else {
              lastNode.content.push({ type: 'text', text: suffix });
            }
          } else {
            jsonContent.content.push({
              type: 'paragraph',
              content: [{ type: 'text', text: suffix }],
            });
          }
        }

        return jsonContent;
      }
    } catch {
      // Not JSON, treat as plain text
    }

    return {
      type: 'doc',
      content: [
        {
          type: 'paragraph',
          content: [{ type: 'text', text: content }],
        },
      ],
    };
  }

  private resolveDateRangeInUtcMilliseconds(): [number, number] {
    const startDate = this.selectedStartDate();
    const endDate = this.selectedEndDate();
    const startDateMs = Date.parse(`${startDate}T00:00:00.000Z`);
    const endDateMs = Date.parse(`${endDate}T23:59:59.999Z`);
    if (Number.isNaN(startDateMs) || Number.isNaN(endDateMs)) {
      return [Number.MIN_SAFE_INTEGER, Number.MAX_SAFE_INTEGER];
    }
    if (startDateMs <= endDateMs) {
      return [startDateMs, endDateMs];
    }
    return [endDateMs, startDateMs];
  }

  private getDefaultStartDate(): Date {
    const now = new Date();
    return new Date(now.getFullYear(), now.getMonth() - 12, 1);
  }

  private getDefaultEndDate(): Date {
    const now = new Date();
    return new Date(now.getFullYear(), now.getMonth() + 1, 0);
  }

  private formatDateToISO(date: Date): string {
    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }

  private formatUtcDateOnly(utcMs: number): string {
    if (!Number.isFinite(utcMs)) {
      return '';
    }
    const date = new Date(utcMs);
    const year = date.getUTCFullYear();
    const month = String(date.getUTCMonth() + 1).padStart(2, '0');
    const day = String(date.getUTCDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }

  private getFormControl(name: keyof ChartFormModel) {
    return this.chartForm.controls[name];
  }
}
