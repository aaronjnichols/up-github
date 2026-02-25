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
  FormArray,
  FormControl,
  FormGroup,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { JSONContent } from '@tiptap/core';
import { Button } from 'app/components/button/button';
import { Checkbox } from 'app/components/checkbox/checkbox';
import { DatePicker } from 'app/components/date-picker/date-picker';
import { DropDown } from 'app/components/dropdown/dropdown';
import { Icon } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { TiptapUtils } from 'app/components/rich-text-editor/tiptap-utils';
import {
  DataPointViewModel,
  MetricViewModel,
  SectionViewModel,
  TableBindingModel,
  TableViewModel,
} from '../../../dataDashboards/viewmodels';
import {
  TableColumnBindingModel,
  TableColumnViewModel,
} from '../../../dataDashboards/viewmodels/table';
import { TablePreviewComponent } from '../table-preview/table-preview';
import { BACKGROUND_COLOR_OPTIONS, BORDER_COLOR_OPTIONS } from './color-options';
import { ColorPickerComponent } from './color-picker';
import { DASHBOARD_RICH_TEXT_TOOLBAR_CONFIG } from './rich-text-toolbar-config';
import {
  BorderStylePickerComponent,
  ColumnOffsetPickerComponent,
  ColumnSpanPickerComponent,
} from './style-options';
import { ThemeToggleComponent } from './theme-toggle';

type TableColumnFormGroup = FormGroup<{
  propertyName: FormControl<string>;
  headerName: FormControl<string>;
  valueFormatter: FormControl<string | null>;
  displayOrder: FormControl<number>;
  width: FormControl<number | null>;
}>;

type TableFormModel = {
  title: FormControl<string>;
  metricId: FormControl<number | null>;
  sectionId: FormControl<number | null>;
  content: FormControl<string | JSONContent>;
  isActive: FormControl<boolean>;
  backgroundColor: FormControl<string>;
  borderStyle: FormControl<string>;
  borderColor: FormControl<string>;
  showBorder: FormControl<boolean>;
  columnSpan: FormControl<number>;
  columnOffset: FormControl<number>;
  columns: FormArray<TableColumnFormGroup>;
};

export type TableFormValue = Omit<
  TableBindingModel,
  'dashboardId' | 'displayOrder' | 'content' | 'sectionId' | 'columns'
> & {
  columnSpan: number;
  columnOffset: number;
  content: string;
  sectionId: number | null;
  columns: TableColumnBindingModel[];
};

@Component({
  selector: 'app-table-form',
  imports: [
    BorderStylePickerComponent,
    Button,
    TablePreviewComponent,
    Checkbox,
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
    ThemeToggleComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-modal
      [visible]="isOpen()"
      (visibleChange)="closeDialog.emit()"
      [title]="isEditing() ? 'Edit Table' : 'Add Table'"
      width="Full">
      @if (isOpen()) {
        <div class="my-4 grid h-[75vh] min-h-[700px] grid-cols-2 gap-6">
          <div class="flex min-h-0 flex-col">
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
                [class.tab-active]="activeTab() === 'columns'"
                (click)="activeTab.set('columns')">
                Columns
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
              id="tableForm"
              #tableFormRef="ngForm"
              [formGroup]="tableForm"
              (ngSubmit)="onSubmit()"
              class="flex flex-auto flex-col">
              <div class="min-h-0 flex-auto overflow-y-auto pr-1">
                @if (activeTab() === 'settings') {
                  <div class="flex flex-col gap-4">
                    <app-input-text
                      [formControl]="tableForm.controls.title"
                      label="Title"
                      placeholder="Table title" />

                    <app-rich-text-editor
                      [formControl]="tableForm.controls.content"
                      [toolbarConfig]="toolbarConfig"
                      label="Content"
                      placeholder="Table content"
                      [minHeight]="150" />

                    <div>
                      <div class="label">Metrics</div>
                      <app-dropdown
                        id="metric-dropdown"
                        [items]="availableMetricsForSelection()"
                        [filterFn]="filterMetrics"
                        [trackBy]="trackMetric"
                        [selectedItem]="null"
                        (selectionChange)="onMetricSelected($event)"
                        placeholder="Add metric to table">
                        <ng-template #item let-metric>
                          <div class="px-4 py-3">
                            {{ metric.name }}
                          </div>
                        </ng-template>
                      </app-dropdown>
                      <div
                        class="mt-2 max-h-48 overflow-y-auto rounded-lg border border-base-300 p-3">
                        @if (selectedMetrics().length === 0) {
                          <div class="text-sm text-base-content/60">No metrics selected.</div>
                        } @else {
                          <div class="space-y-2">
                            @for (metric of selectedMetrics(); track metric.id) {
                              <div class="flex items-center justify-between gap-2">
                                <span class="text-sm">{{ metric.name }}</span>
                                <app-button
                                  icon="close"
                                  classes="btn-soft"
                                  text=""
                                  color="Secondary"
                                  variant="Ghost"
                                  shape="Circle"
                                  title="Remove Metric"
                                  size="ExtraSmall"
                                  (click)="removeMetric(metric)" />
                              </div>
                            }
                          </div>
                        }
                      </div>
                    </div>

                    <label class="label cursor-pointer justify-start gap-3">
                      <input
                        id="table-is-visible-toggle"
                        type="checkbox"
                        class="toggle toggle-primary toggle-sm"
                        [formControl]="tableForm.controls.isActive" />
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
                          <div>{{ formatTitle(item?.content || item?.title) }}</div>
                        </ng-template>
                        <ng-template #item let-section>
                          <div class="px-4 py-3">
                            {{ formatTitle(section.content || section.title) }}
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

                @if (activeTab() === 'columns') {
                  <div class="flex flex-col gap-4">
                    <div class="flex items-center justify-between">
                      <h4 class="text-sm font-semibold">Table Columns</h4>
                      <app-button text="Add Column" icon="add" size="Small" (click)="addColumn()" />
                    </div>

                    <div formArrayName="columns" class="flex flex-col gap-3">
                      @for (col of columnForms.controls; track col; let i = $index) {
                        <div
                          class="grid grid-cols-12 items-end gap-3 rounded-xl border border-base-300 bg-base-100 p-3 shadow-xs"
                          [formGroupName]="i">
                          <div class="col-span-3 space-y-1">
                            <label
                              [for]="'col-prop-' + i"
                              class="block text-xs font-semibold tracking-wide text-base-content/70">
                              Property
                            </label>
                            <select
                              [id]="'col-prop-' + i"
                              class="select-bordered select h-9 min-h-9 w-full select-sm"
                              formControlName="propertyName"
                              (change)="onPropertyChanged(i)">
                              @for (opt of propertyOptions(); track opt.value) {
                                <option [value]="opt.value">{{ opt.label }}</option>
                              }
                            </select>
                          </div>
                          <div class="col-span-3 space-y-1">
                            <label
                              [for]="'col-header-' + i"
                              class="block text-xs font-semibold tracking-wide text-base-content/70">
                              Header Name
                            </label>
                            <input
                              [id]="'col-header-' + i"
                              type="text"
                              class="input-bordered input input-sm h-9 w-full"
                              formControlName="headerName" />
                          </div>
                          <div class="col-span-3 space-y-1">
                            <label
                              [for]="'col-fmt-' + i"
                              class="block text-xs font-semibold tracking-wide text-base-content/70">
                              Formatter
                            </label>
                            <select
                              [id]="'col-fmt-' + i"
                              class="select-bordered select h-9 min-h-9 w-full select-sm"
                              formControlName="valueFormatter">
                              <option [ngValue]="null">None</option>
                              <option value="date">Date</option>
                              <option value="number">Number</option>
                            </select>
                          </div>
                          <div class="col-span-2 space-y-1">
                            <label
                              [for]="'col-width-' + i"
                              class="block text-xs font-semibold tracking-wide text-base-content/70">
                              Width (px)
                            </label>
                            <input
                              [id]="'col-width-' + i"
                              type="number"
                              class="input-bordered input input-sm h-9 w-full"
                              formControlName="width" />
                          </div>
                          <div class="col-span-1 flex items-end justify-end">
                            <app-button
                              icon="delete"
                              text=""
                              color="Error"
                              size="Small"
                              classes="btn-square h-9 min-h-9 w-9 btn-soft"
                              (click)="removeColumn(i)" />
                          </div>
                        </div>
                      }

                      @if (columnForms.controls.length === 0) {
                        <div
                          class="rounded-lg border border-dashed border-base-content/20 py-8 text-center text-sm text-base-content/60">
                          No columns defined. Click "Add Column".
                        </div>
                      }
                    </div>
                  </div>
                }

                @if (activeTab() === 'styling') {
                  <div class="space-y-6">
                    <div
                      class="flex flex-col gap-4 rounded-lg border border-base-300 bg-base-300/30 p-4">
                      <div class="flex items-center gap-2 border-b border-base-content/10 pb-2">
                        <app-icon iconCode="style" class="text-primary" />
                        <h4 class="text-xs font-bold opacity-60">Table Styling</h4>
                      </div>
                      <div class="grid grid-cols-2 gap-4">
                        <div>
                          <div class="label pt-0!">Background</div>
                          <app-color-picker
                            [value]="backgroundColorValue()"
                            [options]="backgroundColorOptions"
                            (valueChange)="onBackgroundColorChanged($event || '')" />
                        </div>
                        <div>
                          <div class="label pt-0!">Border</div>
                          <app-color-picker
                            [value]="borderColorValue()"
                            [options]="borderColorOptions"
                            (valueChange)="onBorderColorChanged($event || '')" />
                        </div>
                      </div>

                      <div class="flex flex-col gap-2">
                        <div class="label pt-0!">Border Style</div>
                        <app-border-style-picker
                          [value]="borderStyleValue() || 'solid'"
                          (valueChange)="onBorderStyleSelected($event)" />
                      </div>

                      <app-checkbox
                        [formControl]="tableForm.controls.showBorder"
                        [checked]="!!showBorderValue()"
                        label="Show Border" />
                    </div>
                  </div>
                }
              </div>

              <ng-template #footer>
                <div class="mt-6 flex items-center justify-between">
                  <div>
                    @if (isEditing() && tableObj()) {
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
                      form="tableForm"
                      [disabled]="tableForm.invalid" />
                  </div>
                </div>
              </ng-template>
            </form>
          </div>

          <div class="flex min-h-0 flex-col">
            <div class="mb-3 flex items-center justify-between">
              <h3 class="text-sm font-semibold text-base-content/60">Preview</h3>
              <app-theme-toggle [(isDark)]="previewIsDark" />
            </div>

            <div class="mb-4 grid grid-cols-2 gap-4">
              <div>
                <label for="previewStartDate" class="mb-2 block text-sm font-medium"
                  >Start Date</label
                >
                <app-date-picker
                  id="previewStartDate"
                  [(value)]="selectedStartDate"
                  [max]="selectedEndDate()" />
              </div>
              <div>
                <label for="previewEndDate" class="mb-2 block text-sm font-medium">End Date</label>
                <app-date-picker
                  id="previewEndDate"
                  [(value)]="selectedEndDate"
                  [min]="selectedStartDate()" />
              </div>
            </div>

            <div
              [attr.data-theme]="previewIsDark() ? 'dark' : 'light'"
              class="w-full flex-auto overflow-auto rounded-lg transition-colors">
              <app-table-preview
                [content]="getPreviewContent()"
                [dataPoints]="previewDataPoints()"
                [metricId]="previewPrimaryMetricId()"
                [columns]="previewColumns()"
                [backgroundColor]="previewBackgroundColor()"
                [borderStyle]="previewBorderStyle()"
                [borderColor]="previewBorderColor()"
                [showBorder]="!!showBorderValue()" />
            </div>
          </div>
        </div>
      }
    </app-modal>
  `,
})
export class TableFormComponent {
  private readonly fb = inject(NonNullableFormBuilder);

  readonly isOpen = input.required<boolean>();
  readonly isEditing = input<boolean>(false);
  readonly tableObj = input<TableViewModel | null>(null);
  readonly metrics = input<MetricViewModel[]>([]);
  readonly dataPoints = input<DataPointViewModel[]>([]);
  readonly dashboardColumnCount = input<number>(2);
  readonly sectionId = input<number | null>(null);
  readonly sections = input<SectionViewModel[]>([]);

  readonly save = output<TableFormValue>();
  readonly delete = output<TableViewModel>();
  readonly closeDialog = output<void>();

  protected readonly backgroundColorOptions = BACKGROUND_COLOR_OPTIONS;
  protected readonly borderColorOptions = BORDER_COLOR_OPTIONS;
  protected readonly activeTab = signal<'settings' | 'columns' | 'styling'>('settings');
  protected readonly previewIsDark = signal(false);
  private readonly metricColumnPrefix = 'metric:';

  protected readonly basePropertyOptions = [
    { label: 'Entry Date', value: 'entryDateUtc' },
    { label: 'Numeric Value', value: 'numericValue' },
    { label: 'Text Value', value: 'textValue' },
    { label: 'Created By', value: 'createdBy' },
  ];

  protected readonly selectedStartDate = signal<string>(
    this.formatDateToISO(this.getDefaultStartDate()),
  );
  protected readonly selectedEndDate = signal<string>(
    this.formatDateToISO(this.getDefaultEndDate()),
  );

  protected readonly tableForm = this.fb.group<TableFormModel>({
    title: this.fb.control('', Validators.required),
    metricId: this.fb.control(null),
    sectionId: this.fb.control(null),
    content: this.fb.control<string | JSONContent>({ type: 'doc', content: [] }),
    isActive: this.fb.control(true),
    backgroundColor: this.fb.control('bg-base-100'),
    borderStyle: this.fb.control('solid'),
    borderColor: this.fb.control('border-base-content'),
    showBorder: this.fb.control(true),
    columnSpan: this.fb.control(1),
    columnOffset: this.fb.control(0),
    columns: this.fb.array<TableColumnFormGroup>([]),
  });

  protected get columnForms() {
    return this.tableForm.controls.columns as FormArray<TableColumnFormGroup>;
  }

  protected readonly titleValue = toSignal(this.tableForm.controls.title.valueChanges, {
    initialValue: this.tableForm.controls.title.value,
  });
  protected readonly metricIdValue = toSignal(this.tableForm.controls.metricId.valueChanges, {
    initialValue: this.tableForm.controls.metricId.value,
  });
  protected readonly sectionIdValue = toSignal(this.tableForm.controls.sectionId.valueChanges, {
    initialValue: this.tableForm.controls.sectionId.value,
  });
  protected readonly contentValue = toSignal(this.tableForm.controls.content.valueChanges, {
    initialValue: this.tableForm.controls.content.value,
  });
  protected readonly backgroundColorValue = toSignal(
    this.tableForm.controls.backgroundColor.valueChanges,
    {
      initialValue: this.tableForm.controls.backgroundColor.value,
    },
  );
  protected readonly borderStyleValue = toSignal(this.tableForm.controls.borderStyle.valueChanges, {
    initialValue: this.tableForm.controls.borderStyle.value,
  });
  protected readonly borderColorValue = toSignal(this.tableForm.controls.borderColor.valueChanges, {
    initialValue: this.tableForm.controls.borderColor.value,
  });
  protected readonly showBorderValue = toSignal(this.tableForm.controls.showBorder.valueChanges, {
    initialValue: this.tableForm.controls.showBorder.value,
  });
  protected readonly columnsValue = toSignal(this.tableForm.controls.columns.valueChanges, {
    initialValue: this.tableForm.controls.columns.value,
  });

  protected readonly toolbarConfig = DASHBOARD_RICH_TEXT_TOOLBAR_CONFIG;

  protected readonly maxColumns = computed(() => {
    const section = this.selectedSection();
    return section ? section.columnCount : this.dashboardColumnCount() || 2;
  });

  protected readonly propertyOptions = computed(() => [
    ...this.basePropertyOptions,
    ...this.selectedMetrics().map((metric) => ({
      label: `Metric: ${metric.name}`,
      value: `${this.metricColumnPrefix}${metric.id}`,
    })),
  ]);

  protected readonly selectedMetricIds = computed(() => {
    const ids = new Set<number>();
    (this.columnsValue() || []).forEach((column) => {
      const metricId = this.getMetricIdFromPropertyName(column.propertyName);
      if (metricId !== null) {
        ids.add(metricId);
      }
    });
    return Array.from(ids);
  });

  protected readonly selectedMetrics = computed(() => {
    const selectedIds = new Set(this.selectedMetricIds());
    return this.metrics().filter((metric) => selectedIds.has(metric.id));
  });

  protected readonly availableMetricsForSelection = computed(() => {
    const selectedIds = new Set(this.selectedMetricIds());
    return this.metrics()
      .filter((metric) => !selectedIds.has(metric.id))
      .sort((a, b) => a.name.localeCompare(b.name));
  });

  protected readonly selectedSection = computed(() => {
    const id = this.sectionIdValue();
    if (!id) return null;
    return this.sections().find((s) => s.id === id) ?? null;
  });

  protected readonly previewPrimaryMetricId = computed(() => {
    const metricIds = this.selectedMetricIds();
    if (metricIds.length > 0) {
      return metricIds[0];
    }
    return this.metricIdValue();
  });

  protected readonly previewBackgroundColor = computed(() => {
    const value = this.backgroundColorValue();
    return typeof value === 'string' ? value : 'bg-base-100';
  });

  protected readonly previewBorderStyle = computed(() => {
    const value = this.borderStyleValue();
    return typeof value === 'string' ? value : 'solid';
  });

  protected readonly previewBorderColor = computed(() => {
    const value = this.borderColorValue();
    return typeof value === 'string' ? value : 'border-base-content';
  });

  protected readonly previewColumns = computed<TableColumnViewModel[]>(() => {
    const cols = this.columnsValue() || [];
    return cols.map((c, idx) => ({
      id: 0,
      tableId: 0,
      propertyName: c.propertyName || '',
      headerName: c.headerName || '',
      valueFormatter: c.valueFormatter || null,
      displayOrder: idx,
      width: c.width ?? null,
      createdUtc: Date.now(),
      createdBy: 'System',
      modifiedUtc: Date.now(),
      modifiedBy: 'System',
    }));
  });

  protected formatTitle(title: string | null | undefined): string {
    return TiptapUtils.getPlainText(title);
  }

  protected getPreviewContent(): string {
    const val = this.contentValue();
    if (typeof val === 'string') return val;
    return val ? JSON.stringify(val) : '';
  }

  protected readonly previewDataPoints = computed(() => {
    const selectedMetricIds = this.selectedMetricIds();
    const selectedMetricId = this.metricIdValue();
    const allDataPoints = this.dataPoints();
    const [startDateMs, endDateMs] = this.resolveDateRangeInUtcMilliseconds();

    if (selectedMetricIds.length > 0) {
      const selectedMetricIdSet = new Set(selectedMetricIds);
      return allDataPoints.filter(
        (dp) =>
          selectedMetricIdSet.has(dp.metricId) &&
          dp.entryDateUtc >= startDateMs &&
          dp.entryDateUtc <= endDateMs,
      );
    }
    if (selectedMetricId !== null) {
      return allDataPoints.filter(
        (dp) =>
          dp.metricId === selectedMetricId &&
          dp.entryDateUtc >= startDateMs &&
          dp.entryDateUtc <= endDateMs,
      );
    }
    return allDataPoints.filter(
      (dp) => dp.entryDateUtc >= startDateMs && dp.entryDateUtc <= endDateMs,
    );
  });

  constructor() {
    effect(() => {
      const open = this.isOpen();
      if (open) {
        this.activeTab.set('settings');
        this.resetForm();
      }
    });

    effect(() => {
      const isEditing = this.isEditing();
      const open = this.isOpen();

      if (!isEditing && open && this.sectionId() !== null) {
        this.tableForm.controls.sectionId.setValue(this.sectionId(), { emitEvent: false });
      }
    });

    effect(() => {
      const selectedMetricIds = this.selectedMetricIds();
      const currentMetricId = this.tableForm.controls.metricId.value;
      const nextMetricId = selectedMetricIds.length > 0 ? selectedMetricIds[0] : currentMetricId;
      if (currentMetricId !== nextMetricId) {
        this.tableForm.controls.metricId.setValue(nextMetricId, { emitEvent: false });
      }
    });
  }

  protected getSpanValue(): number {
    return this.tableForm.controls.columnSpan.value;
  }

  protected getOffsetValue(): number {
    return this.tableForm.controls.columnOffset.value;
  }

  protected addColumn() {
    this.columnForms.push(
      this.fb.group({
        propertyName: this.fb.control('entryDateUtc', Validators.required),
        headerName: this.fb.control('Entry Date', Validators.required),
        valueFormatter: this.fb.control<string | null>('date'),
        displayOrder: this.fb.control(this.columnForms.length),
        width: this.fb.control<number | null>(null),
      }),
    );
    this.normalizeColumnDisplayOrder();
  }

  protected removeColumn(index: number) {
    this.columnForms.removeAt(index);
    this.normalizeColumnDisplayOrder();
  }

  protected onPropertyChanged(index: number) {
    const column = this.columnForms.at(index);
    if (!column) return;
    const propertyName = column.controls.propertyName.value;
    const metricId = this.getMetricIdFromPropertyName(propertyName);
    if (metricId === null) {
      return;
    }
    const metric = this.metrics().find((item) => item.id === metricId);
    if (!metric) return;
    column.controls.headerName.setValue(metric.name);
    if (column.controls.valueFormatter.value !== 'number') {
      column.controls.valueFormatter.setValue('number');
    }
  }

  protected onMetricSelected(metric: MetricViewModel) {
    const hasExisting = this.columnForms.controls.some(
      (column) =>
        this.getMetricIdFromPropertyName(column.controls.propertyName.value) === metric.id,
    );
    if (hasExisting) {
      return;
    }
    this.columnForms.push(
      this.fb.group({
        propertyName: this.fb.control(
          `${this.metricColumnPrefix}${metric.id}`,
          Validators.required,
        ),
        headerName: this.fb.control(metric.name, Validators.required),
        valueFormatter: this.fb.control<string | null>('number'),
        displayOrder: this.fb.control(this.columnForms.length),
        width: this.fb.control<number | null>(null),
      }),
    );
    this.normalizeColumnDisplayOrder();
  }

  protected removeMetric(metric: MetricViewModel) {
    for (let index = this.columnForms.length - 1; index >= 0; index--) {
      const column = this.columnForms.at(index);
      const columnMetricId = this.getMetricIdFromPropertyName(column.controls.propertyName.value);
      if (columnMetricId === metric.id) {
        this.columnForms.removeAt(index);
      }
    }
    this.normalizeColumnDisplayOrder();
  }

  protected filterMetrics(metric: MetricViewModel, query: string): boolean {
    return metric.name.toLowerCase().includes(query.toLowerCase());
  }

  protected trackMetric(index: number, item: MetricViewModel): number {
    return item.id;
  }

  protected onSubmit() {
    if (this.tableForm.invalid) {
      this.tableForm.markAllAsTouched();
      return;
    }

    const value = this.tableForm.getRawValue();
    const metricIds = this.getMetricIdsFromColumns(value.columns);
    const result: TableFormValue = {
      title: value.title,
      metricId: metricIds[0] || value.metricId || undefined,
      sectionId: value.sectionId,
      isActive: value.isActive,
      content:
        typeof value.content === 'string'
          ? value.content
          : value.content
            ? JSON.stringify(value.content)
            : '',
      columnSpan: value.columnSpan,
      columnOffset: value.columnOffset,
      backgroundColor: value.backgroundColor,
      borderStyle: value.borderStyle,
      borderColor: value.borderColor,
      showBorder: value.showBorder,
      columns: value.columns.map((col, idx) => ({
        propertyName: col.propertyName,
        headerName: col.headerName,
        valueFormatter: col.valueFormatter || undefined,
        displayOrder: idx,
        width: col.width || undefined,
      })),
    };

    if (this.tableObj()) {
      result.id = this.tableObj()?.id;
    }

    this.save.emit(result);
  }

  protected onCancel() {
    this.closeDialog.emit();
  }

  protected onDelete() {
    const table = this.tableObj();
    if (table) {
      this.delete.emit(table);
      this.closeDialog.emit();
    }
  }

  protected filterSections(item: SectionViewModel, query: string): boolean {
    return (item.title || item.content || '').toLowerCase().includes(query.toLowerCase());
  }

  protected trackSection(index: number, item: SectionViewModel): number {
    return item.id;
  }

  protected onSectionSelected(section: SectionViewModel) {
    this.tableForm.controls.sectionId.setValue(section.id);
  }

  protected onClearSection() {
    this.tableForm.controls.sectionId.setValue(null);
  }

  protected onColumnSpanSelected(span: number) {
    this.tableForm.controls.columnSpan.setValue(span);
  }

  protected onColumnOffsetSelected(offset: number) {
    this.tableForm.controls.columnOffset.setValue(offset);
  }

  protected onBackgroundColorChanged(color: string) {
    this.tableForm.controls.backgroundColor.setValue(color);
  }

  protected onBorderColorChanged(color: string) {
    this.tableForm.controls.borderColor.setValue(color);
  }

  protected onBorderStyleSelected(style: string) {
    this.tableForm.controls.borderStyle.setValue(style);
  }

  private resetForm() {
    const table = this.tableObj();
    this.columnForms.clear();

    if (this.isEditing() && table) {
      this.tableForm.patchValue({
        title: table.title || '',
        metricId: table.metricId,
        sectionId: table.sectionId,
        content: this.parseContent(table.content || ''),
        isActive: table.isActive,
        backgroundColor: table.backgroundColor || 'bg-base-100',
        borderStyle: table.borderStyle || 'solid',
        borderColor: table.borderColor || 'border-base-content',
        showBorder: table.showBorder,
        columnSpan: table.columnSpan,
        columnOffset: table.columnOffset,
      });

      if (table.columns && table.columns.length > 0) {
        table.columns.forEach((col) => {
          this.columnForms.push(
            this.fb.group({
              propertyName: this.fb.control(col.propertyName, Validators.required),
              headerName: this.fb.control(col.headerName, Validators.required),
              valueFormatter: this.fb.control(col.valueFormatter || null),
              displayOrder: this.fb.control(col.displayOrder),
              width: this.fb.control(col.width || null),
            }),
          );
        });
      } else {
        this.addDefaultColumns();
        if (table.metricId) {
          const metric = this.metrics().find((item) => item.id === table.metricId);
          if (metric) {
            this.columnForms.push(
              this.fb.group({
                propertyName: this.fb.control(
                  `${this.metricColumnPrefix}${metric.id}`,
                  Validators.required,
                ),
                headerName: this.fb.control(metric.name, Validators.required),
                valueFormatter: this.fb.control<string | null>('number'),
                displayOrder: this.fb.control(this.columnForms.length),
                width: this.fb.control<number | null>(null),
              }),
            );
          }
        }
      }
    } else {
      this.tableForm.reset({
        title: '',
        metricId: null,
        sectionId: this.sectionId(),
        content: { type: 'doc', content: [] },
        isActive: true,
        backgroundColor: 'bg-base-100',
        borderStyle: 'solid',
        borderColor: 'border-base-content',
        showBorder: true,
        columnSpan: 1,
        columnOffset: 0,
      });
      this.addDefaultColumns();
    }
    this.normalizeColumnDisplayOrder();
  }

  private getDefaultStartDate(): Date {
    const date = new Date();
    date.setFullYear(date.getFullYear() - 1);
    date.setDate(1);
    return date;
  }

  private getDefaultEndDate(): Date {
    const date = new Date();
    date.setMonth(date.getMonth() + 1);
    date.setDate(0);
    return date;
  }

  private formatDateToISO(date: Date): string {
    const y = date.getFullYear();
    const m = String(date.getMonth() + 1).padStart(2, '0');
    const d = String(date.getDate()).padStart(2, '0');
    return `${y}-${m}-${d}`;
  }

  private resolveDateRangeInUtcMilliseconds(): [number, number] {
    const startStr = this.selectedStartDate();
    const endStr = this.selectedEndDate();
    const startDateMs = Date.parse(`${startStr}T00:00:00.000Z`);
    const endDateMs = Date.parse(`${endStr}T23:59:59.999Z`);
    if (Number.isNaN(startDateMs) || Number.isNaN(endDateMs)) {
      return [Number.MIN_SAFE_INTEGER, Number.MAX_SAFE_INTEGER];
    }
    if (startDateMs <= endDateMs) {
      return [startDateMs, endDateMs];
    }
    return [endDateMs, startDateMs];
  }

  private normalizeColumnDisplayOrder() {
    this.columnForms.controls.forEach((column, index) => {
      column.controls.displayOrder.setValue(index, { emitEvent: false });
    });
  }

  private getMetricIdFromPropertyName(propertyName: string | null | undefined): number | null {
    if (!propertyName || !propertyName.startsWith(this.metricColumnPrefix)) {
      return null;
    }
    const rawMetricId = Number(propertyName.slice(this.metricColumnPrefix.length));
    if (!Number.isInteger(rawMetricId) || rawMetricId <= 0) {
      return null;
    }
    return rawMetricId;
  }

  private getMetricIdsFromColumns(
    columns: { propertyName: string | null | undefined }[],
  ): number[] {
    const ids = new Set<number>();
    columns.forEach((column) => {
      const metricId = this.getMetricIdFromPropertyName(column.propertyName);
      if (metricId !== null) {
        ids.add(metricId);
      }
    });
    return Array.from(ids);
  }

  private addDefaultColumns() {
    this.addColumn();
    this.columnForms.push(
      this.fb.group({
        propertyName: this.fb.control('numericValue', Validators.required),
        headerName: this.fb.control('Value', Validators.required),
        valueFormatter: this.fb.control<string | null>('number'),
        displayOrder: this.fb.control(1),
        width: this.fb.control<number | null>(null),
      }),
    );
  }

  private parseContent(content: string): JSONContent {
    if (!content) return { type: 'doc', content: [] };
    let processedContent = content;
    let suffix = '';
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
}
