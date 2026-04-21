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
  untracked,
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
import { Checkbox } from 'app/components/checkbox/checkbox';
import { DatePicker } from 'app/components/date-picker/date-picker';
import { DropDown } from 'app/components/dropdown/dropdown';
import { Icon } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { TiptapUtils } from 'app/components/rich-text-editor/tiptap-utils';
import { Table } from 'app/components/table/table';
import {
  CardBindingModel,
  CardTypeViewModel,
  CardViewModel,
  DataPointViewModel,
  MetricViewModel,
  SectionViewModel,
} from '../../../dataDashboards/viewmodels';
import {
  formatMetricDisplayValue,
  normalizeRoundDecimalPlaces,
  normalizeRoundMode,
  type CardMetricRoundMode,
} from '../../utils/card-metric-formatting';
import { CardPreviewComponent } from '../card-preview/card-preview';
import {
  BACKGROUND_COLOR_OPTIONS,
  BORDER_COLOR_OPTIONS,
  METRIC_COLOR_OPTIONS,
} from './color-options';
import { ColorPickerComponent } from './color-picker';
import { DASHBOARD_RICH_TEXT_TOOLBAR_CONFIG } from './rich-text-toolbar-config';
import {
  AlignmentPickerComponent,
  BorderStylePickerComponent,
  ColumnOffsetPickerComponent,
  ColumnSpanPickerComponent,
  TextSizePickerComponent,
  VerticalAlignmentPickerComponent,
} from './style-options';
import { ThemeToggleComponent } from './theme-toggle';

type StyleOption = { label: string; value: string };

type CardFormModel = {
  title: FormControl<string>;
  cardTypeId: FormControl<number>;
  metricId: FormControl<number | null>;
  sectionId: FormControl<number | null>;
  content: FormControl<string | JSONContent>;
  isActive: FormControl<boolean>;
  aggregationStrategy: FormControl<string>;
  backgroundColor: FormControl<string>;
  borderStyle: FormControl<string>;
  borderColor: FormControl<string>;
  showBorder: FormControl<boolean>;
  showAggregationStrategy: FormControl<boolean>;
  roundEnabled: FormControl<boolean>;
  roundMode: FormControl<string>;
  roundDecimalPlaces: FormControl<string>;
  prefix: FormControl<string | null>;
  suffix: FormControl<string | null>;
  metricTextSize: FormControl<string>;
  metricTextColor: FormControl<string>;
  metricContentJustify: FormControl<string>;
  contentVerticalAlign: FormControl<string>;
  columnSpan: FormControl<number>;
  columnOffset: FormControl<number>;
};

export type CardFormValue = Omit<
  CardBindingModel,
  'dashboardId' | 'displayOrder' | 'content' | 'sectionId'
> & {
  aggregationStrategy: string;
  columnSpan: number;
  columnOffset: number;
  content: string;
  sectionId: number | null;
  contentVerticalAlign: string;
  roundEnabled: boolean;
  roundMode: CardMetricRoundMode | null;
  roundDecimalPlaces: number | null;
};

@Component({
  selector: 'app-card-form',
  imports: [
    AlignmentPickerComponent,
    BorderStylePickerComponent,
    Button,
    CardPreviewComponent,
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
    Table,
    TextSizePickerComponent,
    ThemeToggleComponent,
    VerticalAlignmentPickerComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-modal
      [visible]="isOpen()"
      (visibleChange)="closeDialog.emit()"
      [title]="isEditing() ? 'Edit Card' : 'Add Card'"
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
                [class.tab-active]="activeTab() === 'styling'"
                (click)="activeTab.set('styling')">
                Styling
              </button>
            </div>

            <form
              id="cardForm"
              #cardFormRef="ngForm"
              [formGroup]="cardForm"
              (ngSubmit)="onSubmit()"
              class="flex flex-auto flex-col">
              <div class="min-h-0 flex-auto overflow-y-auto pr-1">
                @if (activeTab() === 'settings') {
                  <div class="flex flex-col gap-4">
                    <div>
                      <label class="label" for="card-type-dropdown">Card Type</label>
                      <app-dropdown
                        id="card-type-dropdown"
                        [items]="cardTypes()"
                        [filterFn]="filterCardTypes"
                        [trackBy]="trackCardType"
                        [selectedItem]="selectedCardType()"
                        (selectionChange)="onCardTypeSelected($event)"
                        placeholder="Select card type">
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
                    </div>

                    <app-input-text
                      [formControl]="titleControl()"
                      label="Title"
                      placeholder="Card title" />

                    <app-rich-text-editor
                      [formControl]="contentControl()"
                      [toolbarConfig]="toolbarConfig"
                      label="Content"
                      placeholder="Card content"
                      [minHeight]="150" />

                    @if (selectedCardType()?.isMetric) {
                      <div>
                        <label class="label" for="metric-dropdown">Metric</label>
                        <app-dropdown
                          id="metric-dropdown"
                          [items]="metrics()"
                          [filterFn]="filterMetrics"
                          [trackBy]="trackMetric"
                          [selectedItem]="selectedMetric()"
                          (selectionChange)="onMetricSelected($event)"
                          placeholder="Select metric">
                          <ng-template #selected let-item>
                            <div>
                              {{ item.name }}
                            </div>
                          </ng-template>
                          <ng-template #item let-metric>
                            <div class="px-4 py-3">
                              {{ metric.name }}
                            </div>
                          </ng-template>
                        </app-dropdown>
                      </div>
                    }

                    @if (selectedCardType()?.isMetric) {
                      <div class="grid grid-cols-2 gap-4">
                        <app-input-text
                          [formControl]="prefixControl()"
                          label="Prefix"
                          placeholder="e.g. $" />
                        <app-input-text
                          [formControl]="suffixControl()"
                          label="Suffix"
                          placeholder="e.g. kg" />
                      </div>
                    }

                    <label class="label cursor-pointer justify-start gap-3">
                      <input
                        id="card-is-visible-toggle"
                        type="checkbox"
                        class="toggle toggle-primary toggle-sm"
                        [formControl]="cardForm.controls.isActive" />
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
                            {{ formatTitle(item?.content || item?.title) }}
                          </div>
                        </ng-template>
                        <ng-template #item let-section>
                          <div class="px-4 py-3">
                            {{ formatTitle(section.content || section.title) }}
                          </div>
                        </ng-template>
                      </app-dropdown>
                    </div>

                    @if (selectedCardType()?.isMetric) {
                      <div>
                        <label class="label" for="aggregation-strategy-dropdown">
                          Aggregation Strategy
                        </label>
                        <app-dropdown
                          id="aggregation-strategy-dropdown"
                          [items]="aggregationStrategyOptions()"
                          [filterFn]="filterAggregationStrategies"
                          [trackBy]="trackAggregationStrategy"
                          [selectedItem]="getSelectedAggregationStrategy()"
                          (selectionChange)="onAggregationStrategySelected($event)"
                          placeholder="Select aggregation strategy">
                          <ng-template #selected let-item>
                            <div>{{ item.label }}</div>
                          </ng-template>
                          <ng-template #item let-option>
                            <div class="px-4 py-3">{{ option.label }}</div>
                          </ng-template>
                        </app-dropdown>
                      </div>
                      <label class="label mt-4 cursor-pointer justify-start gap-3">
                        <input
                          id="show-aggregation-strategy-toggle"
                          type="checkbox"
                          class="toggle toggle-primary toggle-sm"
                          [formControl]="cardForm.controls.showAggregationStrategy" />
                        <span class="label-text">Show Aggregation Strategy</span>
                      </label>

                      <label class="label cursor-pointer justify-start gap-3">
                        <input
                          id="round-toggle"
                          type="checkbox"
                          class="toggle toggle-primary toggle-sm"
                          [formControl]="cardForm.controls.roundEnabled" />
                        <span class="label-text">Round</span>
                      </label>

                      @if (roundEnabledValue()) {
                        <div class="grid grid-cols-2 gap-4">
                          <div>
                            <label class="label" for="round-mode-dropdown">Round Mode</label>
                            <app-dropdown
                              id="round-mode-dropdown"
                              [controlSize]="40"
                              [items]="roundModeOptions()"
                              [filterFn]="filterRoundModes"
                              [trackBy]="trackRoundMode"
                              [selectedItem]="getSelectedRoundMode()"
                              (selectionChange)="onRoundModeSelected($event)"
                              placeholder="Select rounding mode">
                              <ng-template #selected let-item>
                                <div>{{ item.label }}</div>
                              </ng-template>
                              <ng-template #item let-option>
                                <div class="px-4 py-3">{{ option.label }}</div>
                              </ng-template>
                            </app-dropdown>
                          </div>
                          <app-input-text
                            [formControl]="roundDecimalPlacesControl()"
                            label="Decimal Places"
                            type="number"
                            placeholder="0" />
                        </div>

                        <div class="rounded-lg border border-base-300 bg-base-200/30 p-4">
                          <div class="mb-3 text-sm font-semibold text-base-content/70">
                            Test the Rounding
                          </div>
                          <div class="grid grid-cols-2 gap-4">
                            <app-input-text
                              [formControl]="testValueControl"
                              label="Sample Value"
                              type="number"
                              placeholder="e.g. 123.456" />
                            <div>
                              <div class="label">Rendered Output</div>
                              <div
                                class="input-bordered input flex h-10 items-center bg-base-100 font-medium">
                                {{ testRenderedValue() || 'Enter a sample value' }}
                              </div>
                            </div>
                          </div>
                        </div>
                      }
                    }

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
                    <!-- Card Styling (Background, Border) -->
                    <div
                      class="flex flex-col gap-4 rounded-lg border border-base-300 bg-base-300/30 p-4">
                      <div class="flex items-center gap-2 border-b border-base-content/10 pb-2">
                        <app-icon iconCode="style" class="text-primary" />
                        <h4 class="text-xs font-bold opacity-60">Card Styling</h4>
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
                        [formControl]="showBorderControl()"
                        [checked]="!!showBorderControl().value"
                        label="Show Border" />
                    </div>

                    @if (selectedCardType()?.isMetric) {
                      <!-- Metric Styling -->
                      <div
                        class="flex flex-col gap-4 rounded-lg border border-base-300 bg-base-300/30 p-4">
                        <div class="flex items-center gap-2 border-b border-base-content/10 pb-2">
                          <app-icon iconCode="auto_graph" class="text-primary" />
                          <h4 class="text-xs font-bold opacity-60">Metric Styling</h4>
                        </div>

                        <div>
                          <div class="label pt-0!">Value Text Color</div>
                          <app-color-picker
                            [value]="metricTextColorValue()"
                            [options]="metricColorOptions"
                            (valueChange)="onMetricTextColorChanged($event || '')" />
                        </div>

                        <app-text-size-picker
                          [value]="metricTextSizeValue()"
                          (valueChange)="onMetricTextSizeChanged($event)" />

                        <div class="flex flex-col">
                          <div class="label pt-0!">Metric Alignment</div>
                          <app-alignment-picker
                            [value]="metricAlignmentValue()"
                            (valueChange)="onMetricContentJustifyChanged($event)" />
                        </div>

                        <div class="flex flex-col">
                          <div class="label pt-0!">Content Vertical Alignment</div>
                          <app-vertical-alignment-picker
                            [value]="textVerticalAlignmentValue()"
                            (valueChange)="onTextVerticalAlignmentChanged($event)" />
                        </div>
                      </div>
                    }

                    @if (selectedCardType() && !selectedCardType()?.isMetric) {
                      <div
                        class="flex flex-col gap-4 rounded-lg border border-base-300 bg-base-300/30 p-4">
                        <div class="flex items-center gap-2 border-b border-base-content/10 pb-2">
                          <app-icon iconCode="text_fields" class="text-primary" />
                          <h4 class="text-xs font-bold opacity-60">Text Styling</h4>
                        </div>

                        <div class="flex flex-col">
                          <div class="label pt-0!">Content Vertical Alignment</div>
                          <app-vertical-alignment-picker
                            [value]="textVerticalAlignmentValue()"
                            (valueChange)="onTextVerticalAlignmentChanged($event)" />
                        </div>
                      </div>
                    }
                  </div>
                }
              </div>

              <ng-template #footer>
                <div class="mt-6 flex items-center justify-between">
                  <div>
                    @if (isEditing() && card()) {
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
                      form="cardForm"
                      [disabled]="cardForm.invalid" />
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
            @if (selectedCardType()?.isMetric) {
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
            }
            <div
              [attr.data-theme]="previewIsDark() ? 'dark' : 'light'"
              class="w-full max-w-130 overflow-auto rounded-lg p-4 transition-colors">
              @if (selectedCardType()) {
                <app-card-preview
                  [isMetric]="selectedCardType()?.isMetric ?? true"
                  [content]="contentValue() || ''"
                  [dataPoints]="previewDataPoints()"
                  [aggregationStrategy]="previewAggregationStrategy()"
                  [backgroundColor]="previewBackgroundColor()"
                  [borderStyle]="previewBorderStyle()"
                  [borderColor]="previewBorderColor()"
                  [showBorder]="!!showBorderValue()"
                  [showAggregationStrategy]="!!showAggregationStrategyValue()"
                  [roundEnabled]="!!roundEnabledValue()"
                  [roundMode]="normalizedRoundMode()"
                  [roundDecimalPlaces]="normalizedRoundDecimalPlaces()"
                  [prefix]="prefixValue()"
                  [suffix]="suffixValue()"
                  [metricTextSize]="metricTextSizeValue()"
                  [metricTextColor]="metricTextColorValue()"
                  [metricContentJustify]="metricAlignmentValue()"
                  [contentVerticalAlign]="textVerticalAlignmentValue()" />
              } @else {
                <div
                  class="flex items-center justify-center rounded-lg border border-dashed border-base-content/20 py-12 text-center">
                  <p class="text-sm text-base-content/50">Select a metric to see preview</p>
                </div>
              }
            </div>
            @if (selectedCardType()?.isMetric) {
              <div class="mt-4">
                <h4 class="mb-2 text-sm font-semibold text-base-content/60">Data Points</h4>
                <app-table
                  [rowData]="previewDataPoints()"
                  [columnDefs]="previewTableColumnDefs()"
                  classes="w-full" />
              </div>
            }
          </div>
        </div>
      }
    </app-modal>
  `,
})
export class CardFormComponent {
  private readonly fb = inject(NonNullableFormBuilder);

  /** Whether the modal is open */
  readonly isOpen = input.required<boolean>();
  /** Whether we are editing an existing card */
  readonly isEditing = input<boolean>(false);
  /** The card being edited, if any */
  readonly card = input<CardViewModel | null>(null);
  /** Card types available for selection */
  readonly cardTypes = input<CardTypeViewModel[]>([]);
  /** Metrics available for selection */
  readonly metrics = input<MetricViewModel[]>([]);
  /** Card aggregation strategy for the current card */
  readonly cardAggregationStrategy = input<string | null>(null);
  /** Data points for preview */
  readonly dataPoints = input<DataPointViewModel[]>([]);
  /** Current dashboard's column count (for validating columnSpan) */
  readonly dashboardColumnCount = input<number>(2);
  /** Section ID for new items added to a section */
  readonly sectionId = input<number | null>(null);
  /** Available sections for associating cards */
  readonly sections = input<SectionViewModel[]>([]);

  /** Emitted when Save is clicked with the card form value */
  readonly save = output<CardFormValue>();
  /** Emitted when the item is deleted */
  readonly delete = output<CardViewModel>();
  /** Emitted when the dialog should close */
  readonly closeDialog = output<void>();

  protected readonly backgroundColorOptions = BACKGROUND_COLOR_OPTIONS;
  protected readonly borderColorOptions = BORDER_COLOR_OPTIONS;
  protected readonly metricColorOptions = METRIC_COLOR_OPTIONS;

  protected readonly activeTab = signal<'settings' | 'styling'>('settings');
  protected readonly previewIsDark = signal(false);
  protected readonly selectedStartDate = signal<string>(
    this.formatDateToISO(this.getDefaultStartDate()),
  );
  protected readonly selectedEndDate = signal<string>(
    this.formatDateToISO(this.getDefaultEndDate()),
  );

  protected readonly aggregationStrategyOptions = computed(() => [
    { label: 'Sum', value: 'sum' },
    { label: 'Average', value: 'average' },
    { label: 'Minimum', value: 'min' },
    { label: 'Maximum', value: 'max' },
    { label: 'Count', value: 'count' },
    { label: 'Latest', value: 'latest' },
    { label: 'First', value: 'first' },
  ]);
  protected readonly roundModeOptions = computed(() => [
    { label: 'Away From Zero', value: 'awayFromZero' },
    { label: 'Round Up', value: 'up' },
    { label: 'Round Down', value: 'down' },
  ]);

  protected readonly maxColumns = computed(() => {
    const section = this.selectedSection();
    return section ? section.columnCount : this.dashboardColumnCount() || 2;
  });

  protected readonly cardForm = this.fb.group<CardFormModel>({
    title: this.fb.control(''),
    cardTypeId: this.fb.control(0, Validators.required),
    metricId: this.fb.control(null),
    sectionId: this.fb.control(null),
    content: this.fb.control(''),
    isActive: this.fb.control(true),
    aggregationStrategy: this.fb.control('average'),
    backgroundColor: this.fb.control('bg-base-100'),
    borderStyle: this.fb.control('solid'),
    borderColor: this.fb.control('border-base-content'),
    showBorder: this.fb.control(true),
    showAggregationStrategy: this.fb.control(true),
    roundEnabled: this.fb.control(false),
    roundMode: this.fb.control('awayFromZero'),
    roundDecimalPlaces: this.fb.control('0'),
    prefix: this.fb.control(''),
    suffix: this.fb.control(''),
    metricTextSize: this.fb.control('text-4xl'),
    metricTextColor: this.fb.control('text-base-content'),
    metricContentJustify: this.fb.control('text-center'),
    contentVerticalAlign: this.fb.control('vertical-center'),
    columnSpan: this.fb.control(1),
    columnOffset: this.fb.control(0),
  });
  protected readonly titleValue = toSignal(this.cardForm.controls.title.valueChanges, {
    initialValue: this.cardForm.controls.title.value,
  });
  protected readonly cardTypeIdValue = toSignal(this.cardForm.controls.cardTypeId.valueChanges, {
    initialValue: this.cardForm.controls.cardTypeId.value,
  });
  protected readonly metricIdValue = toSignal(this.cardForm.controls.metricId.valueChanges, {
    initialValue: this.cardForm.controls.metricId.value,
  });
  protected readonly sectionIdValue = toSignal(this.cardForm.controls.sectionId.valueChanges, {
    initialValue: this.cardForm.controls.sectionId.value,
  });
  protected readonly contentValue = toSignal(this.cardForm.controls.content.valueChanges, {
    initialValue: this.cardForm.controls.content.value,
  });
  protected readonly aggregationStrategyValue = toSignal(
    this.cardForm.controls.aggregationStrategy.valueChanges,
    {
      initialValue: this.cardForm.controls.aggregationStrategy.value,
    },
  );
  protected readonly backgroundColorValue = toSignal(
    this.cardForm.controls.backgroundColor.valueChanges,
    {
      initialValue: this.cardForm.controls.backgroundColor.value,
    },
  );
  protected readonly borderStyleValue = toSignal(this.cardForm.controls.borderStyle.valueChanges, {
    initialValue: this.cardForm.controls.borderStyle.value,
  });
  protected readonly borderColorValue = toSignal(this.cardForm.controls.borderColor.valueChanges, {
    initialValue: this.cardForm.controls.borderColor.value,
  });
  protected readonly showBorderValue = toSignal(this.cardForm.controls.showBorder.valueChanges, {
    initialValue: this.cardForm.controls.showBorder.value,
  });
  protected readonly showAggregationStrategyValue = toSignal(
    this.cardForm.controls.showAggregationStrategy.valueChanges,
    {
      initialValue: this.cardForm.controls.showAggregationStrategy.value,
    },
  );
  protected readonly roundEnabledValue = toSignal(
    this.cardForm.controls.roundEnabled.valueChanges,
    {
      initialValue: this.cardForm.controls.roundEnabled.value,
    },
  );
  protected readonly roundModeValue = toSignal(this.cardForm.controls.roundMode.valueChanges, {
    initialValue: this.cardForm.controls.roundMode.value,
  });
  protected readonly roundDecimalPlacesValue = toSignal(
    this.cardForm.controls.roundDecimalPlaces.valueChanges,
    {
      initialValue: this.cardForm.controls.roundDecimalPlaces.value,
    },
  );
  protected readonly prefixValue = toSignal(this.cardForm.controls.prefix.valueChanges, {
    initialValue: this.cardForm.controls.prefix.value,
  });
  protected readonly suffixValue = toSignal(this.cardForm.controls.suffix.valueChanges, {
    initialValue: this.cardForm.controls.suffix.value,
  });
  protected readonly metricTextSizeValue = toSignal(
    this.cardForm.controls.metricTextSize.valueChanges,
    {
      initialValue: this.cardForm.controls.metricTextSize.value,
    },
  );
  protected readonly metricTextColorValue = toSignal(
    this.cardForm.controls.metricTextColor.valueChanges,
    {
      initialValue: this.cardForm.controls.metricTextColor.value,
    },
  );
  protected readonly metricContentJustifyValue = toSignal(
    this.cardForm.controls.metricContentJustify.valueChanges,
    {
      initialValue: this.cardForm.controls.metricContentJustify.value,
    },
  );
  protected readonly contentVerticalAlignValue = toSignal(
    this.cardForm.controls.contentVerticalAlign.valueChanges,
    {
      initialValue: this.cardForm.controls.contentVerticalAlign.value,
    },
  );
  protected readonly metricAlignmentValue = computed(() =>
    this.normalizeAlignment(this.metricContentJustifyValue()),
  );
  protected readonly textVerticalAlignmentValue = computed(() =>
    this.normalizeVerticalAlignment(this.contentVerticalAlignValue()),
  );
  protected readonly normalizedRoundMode = computed<CardMetricRoundMode | null>(() => {
    if (!this.roundEnabledValue()) {
      return null;
    }

    return normalizeRoundMode(this.roundModeValue());
  });
  protected readonly normalizedRoundDecimalPlaces = computed<number | null>(() => {
    if (!this.roundEnabledValue()) {
      return null;
    }

    return normalizeRoundDecimalPlaces(Number(this.roundDecimalPlacesValue()));
  });
  protected readonly testValueControl = this.fb.control('');
  protected readonly testValue = toSignal(this.testValueControl.valueChanges, {
    initialValue: this.testValueControl.value,
  });
  protected readonly testRenderedValue = computed(() => {
    const rawValue = this.testValue();
    if (rawValue === null || rawValue.trim() === '') {
      return null;
    }

    const numericValue = Number(rawValue);
    if (!Number.isFinite(numericValue)) {
      return null;
    }

    return formatMetricDisplayValue(
      numericValue,
      {
        roundEnabled: this.roundEnabledValue(),
        roundMode: this.normalizedRoundMode(),
        roundDecimalPlaces: this.normalizedRoundDecimalPlaces(),
      },
      this.prefixValue(),
      this.suffixValue(),
    );
  });
  protected readonly toolbarConfig = DASHBOARD_RICH_TEXT_TOOLBAR_CONFIG;

  protected readonly selectedCardType = computed(() => {
    const id = this.cardTypeIdValue();
    if (!id) return null;
    return this.cardTypes().find((t) => t.id === id) ?? null;
  });

  protected readonly selectedMetric = computed(() => {
    const id = this.metricIdValue();
    if (!id) return null;
    return this.metrics().find((m) => m.id === id) ?? null;
  });

  protected readonly selectedSection = computed(() => {
    const id = this.sectionIdValue();
    if (!id) return null;
    return this.sections().find((s) => s.id === id) ?? null;
  });

  protected getSelectedAggregationStrategy(): StyleOption | null {
    const value = this.aggregationStrategyValue();
    return this.aggregationStrategyOptions().find((o) => o.value === value) ?? null;
  }

  protected getSelectedRoundMode(): StyleOption | null {
    const value = normalizeRoundMode(this.roundModeValue());
    return this.roundModeOptions().find((o) => o.value === value) ?? null;
  }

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

  protected readonly previewAggregationStrategy = computed<
    'sum' | 'average' | 'min' | 'max' | 'count' | 'latest' | 'first'
  >(() => {
    const value = this.aggregationStrategyValue();
    const validStrategies = ['sum', 'average', 'min', 'max', 'count', 'latest', 'first'];
    return typeof value === 'string' && validStrategies.includes(value)
      ? (value as 'sum' | 'average' | 'min' | 'max' | 'count' | 'latest' | 'first')
      : 'average';
  });

  protected readonly previewTableColumnDefs = computed<ColDef<DataPointViewModel>[]>(() => [
    {
      field: 'entryDateUtc',
      headerName: 'Entry Date',
      valueFormatter: (params: { value: number }) => this.formatUtcDateOnly(params.value),
      width: 130,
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

  protected formatTitle(title: string | null | undefined): string {
    return TiptapUtils.getPlainText(title);
  }

  protected readonly previewDataPoints = computed(() => {
    const selectedMetricId = this.metricIdValue();
    const allDataPoints = this.dataPoints();
    const [startDateMs, endDateMs] = this.resolveDateRangeInUtcMilliseconds();
    const dataPointsInRange = allDataPoints.filter(
      (dp) => dp.entryDateUtc >= startDateMs && dp.entryDateUtc <= endDateMs,
    );

    if (selectedMetricId !== null) {
      return dataPointsInRange.filter((dp) => dp.metricId === selectedMetricId);
    }

    const now = Date.now();
    return [
      {
        id: 1,
        metricId: 0,
        valueTypeId: 0,
        numericValue: 85,
        textValue: null,
        entryDateUtc: now,
        createdUtc: now,
        createdBy: 'System',
        modifiedUtc: now,
        modifiedBy: 'System',
      },
      {
        id: 2,
        metricId: 0,
        valueTypeId: 0,
        numericValue: 92,
        textValue: null,
        entryDateUtc: now,
        createdUtc: now,
        createdBy: 'System',
        modifiedUtc: now,
        modifiedBy: 'System',
      },
      {
        id: 3,
        metricId: 0,
        valueTypeId: 0,
        numericValue: 78,
        textValue: null,
        entryDateUtc: now,
        createdUtc: now,
        createdBy: 'System',
        modifiedUtc: now,
        modifiedBy: 'System',
      },
    ];
  });

  constructor() {
    effect(() => {
      const type = this.selectedCardType();
      if (type) {
        if (type.isMetric) {
          this.cardForm.controls.metricId.setValidators([Validators.required]);
        } else {
          this.cardForm.controls.metricId.clearValidators();
          this.cardForm.controls.metricId.patchValue(null);
        }
        this.cardForm.controls.metricId.updateValueAndValidity();
      }
    });

    effect(() => {
      // Reset tab to settings when modal opens or card changes
      if (this.isOpen()) {
        this.card(); // Track card changes
        this.activeTab.set('settings');
        this.selectedStartDate.set(this.formatDateToISO(this.getDefaultStartDate()));
        this.selectedEndDate.set(this.formatDateToISO(this.getDefaultEndDate()));
      }
    });

    effect(() => {
      if (!this.isOpen()) return;

      const card = this.card();
      const aggregationStrategy = untracked(() => this.cardAggregationStrategy());
      if (this.isEditing() && card) {
        this.cardForm.patchValue({
          title: TiptapUtils.getPlainText(card.title || ''),
          cardTypeId: card.cardTypeId,
          metricId: card.metricId,
          sectionId: card.sectionId ?? null,
          content: this.parseContent(card.content || ''),
          isActive: card.isActive,
          aggregationStrategy: aggregationStrategy || 'average',
          backgroundColor: card.backgroundColor || 'bg-base-100',
          borderStyle: card.borderStyle || 'solid',
          borderColor: card.borderColor || 'border-base-content',
          showBorder: card.showBorder !== false,
          showAggregationStrategy: card.showAggregationStrategy !== false,
          roundEnabled: card.roundEnabled ?? false,
          roundMode: normalizeRoundMode(card.roundMode),
          roundDecimalPlaces: String(normalizeRoundDecimalPlaces(card.roundDecimalPlaces)),
          prefix: card.prefix || '',
          suffix: card.suffix || '',
          metricTextSize: card.metricTextSize || 'text-4xl',
          metricTextColor: card.metricTextColor || 'text-base-content',
          metricContentJustify: this.resolveHorizontalAlignment(card),
          contentVerticalAlign: this.resolveVerticalAlignment(card),
          columnSpan: card.columnSpan || 1,
          columnOffset: card.columnOffset || 0,
        });
      } else {
        this.cardForm.reset({
          title: '',
          cardTypeId: 0,
          metricId: null,
          content: { type: 'doc', content: [] },
          isActive: true,
          backgroundColor: 'bg-base-100',
          borderStyle: 'solid',
          borderColor: 'border-base-content',
          showBorder: true,
          showAggregationStrategy: true,
          roundEnabled: false,
          roundMode: 'awayFromZero',
          roundDecimalPlaces: '0',
          prefix: '',
          suffix: '',
          metricTextSize: 'text-4xl',
          metricTextColor: 'text-base-content',
          metricContentJustify: 'text-center',
          contentVerticalAlign: 'vertical-center',
          columnSpan: 1,
          columnOffset: 0,
          sectionId: this.sectionId() ?? null,
        });
      }
    });

    effect(() => {
      if (!this.isOpen() || !this.isEditing() || !this.card()) return;
      const aggregationStrategy = this.cardAggregationStrategy();
      if (!aggregationStrategy) return;
      const control = this.aggregationStrategyControl() as FormControl<string>;
      if (!control.dirty) {
        control.patchValue(aggregationStrategy);
      }
    });
  }

  protected readonly titleControl = () => this.getFormControl('title');
  protected readonly cardTypeIdControl = () => this.getFormControl('cardTypeId');
  protected readonly metricIdControl = () => this.getFormControl('metricId');
  protected readonly contentControl = () => this.getFormControl('content');
  protected readonly aggregationStrategyControl = () => this.getFormControl('aggregationStrategy');
  protected readonly backgroundColorControl = () => this.getFormControl('backgroundColor');
  protected readonly borderStyleControl = () => this.getFormControl('borderStyle');
  protected readonly borderColorControl = () => this.getFormControl('borderColor');
  protected readonly showBorderControl = () => this.getFormControl('showBorder');
  protected readonly showAggregationStrategyControl = () =>
    this.getFormControl('showAggregationStrategy');
  protected readonly roundDecimalPlacesControl = () => this.getFormControl('roundDecimalPlaces');
  protected readonly prefixControl = () => this.getFormControl('prefix');
  protected readonly suffixControl = () => this.getFormControl('suffix');
  protected readonly metricTextSizeControl = () => this.getFormControl('metricTextSize');
  protected readonly metricTextColorControl = () => this.getFormControl('metricTextColor');
  protected readonly metricContentJustifyControl = () =>
    this.getFormControl('metricContentJustify');
  protected readonly contentVerticalAlignControl = () =>
    this.getFormControl('contentVerticalAlign');
  protected readonly columnSpanControl = () => this.getFormControl('columnSpan');
  protected readonly columnOffsetControl = () => this.getFormControl('columnOffset');

  protected readonly filterCardTypes = (type: CardTypeViewModel, filterText: string): boolean => {
    return type.name.toLowerCase().includes(filterText.toLowerCase());
  };

  protected readonly trackCardType = (index: number, item: CardTypeViewModel): number => {
    return item.id;
  };

  protected onCardTypeSelected(cardType: CardTypeViewModel): void {
    (this.cardTypeIdControl() as FormControl<number>).patchValue(cardType.id);
  }

  protected readonly filterMetrics = (metric: MetricViewModel, filterText: string): boolean => {
    return metric.name.toLowerCase().includes(filterText.toLowerCase());
  };

  protected readonly trackMetric = (index: number, item: MetricViewModel): number => {
    return item.id;
  };

  protected onMetricSelected(metric: MetricViewModel): void {
    (this.metricIdControl() as FormControl<number | null>).patchValue(metric.id);
  }

  protected readonly filterSections = (section: SectionViewModel, filterText: string): boolean => {
    return this.formatTitle(section?.content || section?.title)
      .toLowerCase()
      .includes(filterText.toLowerCase());
  };

  protected readonly trackSection = (index: number, item: SectionViewModel): number => {
    return item.id;
  };

  protected onSectionSelected(section: SectionViewModel | null): void {
    (this.getFormControl('sectionId') as FormControl<number | null>).patchValue(
      section?.id ?? null,
    );
  }

  protected getSpanValue(): number {
    const val = this.columnSpanControl().value;
    return typeof val === 'number' ? val : 1;
  }

  protected getOffsetValue(): number {
    const val = this.columnOffsetControl().value;
    return typeof val === 'number' ? val : 0;
  }

  protected onClearSection(): void {
    (this.getFormControl('sectionId') as FormControl<number | null>).patchValue(null);
  }

  protected readonly filterAggregationStrategies = (
    option: { label: string; value: string },
    filterText: string,
  ): boolean => {
    return option.label.toLowerCase().includes(filterText.toLowerCase());
  };

  protected readonly filterRoundModes = (
    option: { label: string; value: string },
    filterText: string,
  ): boolean => {
    return option.label.toLowerCase().includes(filterText.toLowerCase());
  };

  protected readonly trackAggregationStrategy = (
    index: number,
    option: { label: string; value: string },
  ): string => {
    return option.value;
  };

  protected readonly trackRoundMode = (
    index: number,
    option: { label: string; value: string },
  ): string => {
    return option.value;
  };

  protected readonly filterColumnSpan = (
    option: { label: string; value: number },
    filterText: string,
  ): boolean => {
    return option.label.toLowerCase().includes(filterText.toLowerCase());
  };

  protected readonly trackColumnSpan = (
    index: number,
    option: { label: string; value: number },
  ): number => {
    return option.value;
  };

  protected onColumnSpanSelected(value: number): void {
    (this.columnSpanControl() as FormControl<number>).patchValue(value);
  }

  protected onColumnOffsetSelected(value: number): void {
    (this.columnOffsetControl() as FormControl<number>).patchValue(value);
  }

  protected onSubmit(): void {
    if (this.cardForm.invalid) return;

    const rawValue = this.cardForm.getRawValue();
    const isMetricCard = this.selectedCardType()?.isMetric ?? true;
    const content = isMetricCard
      ? typeof rawValue.content === 'string'
        ? rawValue.content
        : JSON.stringify(rawValue.content)
      : this.serializeTextCardContent(rawValue.content, rawValue.contentVerticalAlign);
    const title = rawValue.title;
    const metricContentJustify = isMetricCard
      ? this.normalizeAlignment(rawValue.metricContentJustify)
      : this.normalizeVerticalAlignment(rawValue.contentVerticalAlign);
    const contentVerticalAlign = this.normalizeVerticalAlignment(rawValue.contentVerticalAlign);
    const roundEnabled = isMetricCard ? rawValue.roundEnabled : false;
    const roundMode = roundEnabled ? normalizeRoundMode(rawValue.roundMode) : null;
    const roundDecimalPlaces = roundEnabled
      ? normalizeRoundDecimalPlaces(Number(rawValue.roundDecimalPlaces))
      : null;

    this.save.emit({
      ...rawValue,
      title,
      description: null,
      metricContentJustify,
      contentVerticalAlign,
      content,
      roundEnabled,
      roundMode,
      roundDecimalPlaces,
    } as CardFormValue);
  }

  protected onCancel(): void {
    this.closeDialog.emit();
  }

  protected onDelete(): void {
    const card = this.card();
    if (card) {
      this.delete.emit(card);
    }
  }

  protected onAggregationStrategySelected(option: StyleOption): void {
    (this.aggregationStrategyControl() as FormControl<string>).patchValue(option.value);
  }

  protected onRoundModeSelected(option: StyleOption): void {
    (this.getFormControl('roundMode') as FormControl<string>).patchValue(option.value);
  }

  protected onBorderStyleSelected(value: string): void {
    (this.borderStyleControl() as FormControl<string>).patchValue(value);
  }

  protected onBackgroundColorChanged(value: string): void {
    (this.backgroundColorControl() as FormControl<string>).patchValue(value);
  }

  protected onBorderColorChanged(value: string): void {
    (this.borderColorControl() as FormControl<string>).patchValue(value);
  }

  protected onMetricTextSizeChanged(value: string): void {
    (this.metricTextSizeControl() as FormControl<string>).patchValue(value);
  }

  protected onMetricTextColorChanged(value: string): void {
    (this.metricTextColorControl() as FormControl<string>).patchValue(value);
  }

  protected onMetricContentJustifyChanged(value: string): void {
    (this.metricContentJustifyControl() as FormControl<string>).patchValue(
      this.normalizeAlignment(value),
    );
  }

  protected onTextVerticalAlignmentChanged(value: string): void {
    (this.contentVerticalAlignControl() as FormControl<string>).patchValue(
      this.normalizeVerticalAlignment(value),
    );
  }

  private getFormControl(name: keyof CardFormModel) {
    return this.cardForm.controls[name];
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

  private normalizeAlignment(value: string | null | undefined): string {
    if (!value) return 'text-left';
    const normalized = value.trim().toLowerCase();
    if (normalized === 'left' || normalized === 'text-left') return 'text-left';
    if (normalized === 'center' || normalized === 'centered' || normalized === 'text-center') {
      return 'text-center';
    }
    if (normalized === 'right' || normalized === 'text-right') return 'text-right';
    return 'text-left';
  }

  private normalizeVerticalAlignment(value: string | null | undefined): string {
    if (!value) return 'vertical-center';
    const normalized = value.trim().toLowerCase();
    if (normalized === 'top' || normalized === 'vertical-top') return 'vertical-top';
    if (normalized === 'bottom' || normalized === 'vertical-bottom') return 'vertical-bottom';
    if (normalized === 'center' || normalized === 'middle' || normalized === 'vertical-center') {
      return 'vertical-center';
    }
    return 'vertical-center';
  }

  private resolveHorizontalAlignment(card: CardViewModel): string {
    const cardType = this.cardTypes().find((item) => item.id === card.cardTypeId);
    if (!cardType?.isMetric) {
      return 'text-center';
    }
    const explicitAlignment = this.normalizeAlignment(card.metricContentJustify);
    if (card.metricContentJustify?.trim()) {
      return explicitAlignment;
    }
    const parsedContent = this.parseContent(card.content || '');
    const paragraph = parsedContent.content?.find((node) => node.type === 'paragraph');
    const contentAlignment = this.normalizeAlignment(paragraph?.attrs?.['textAlign'] as string);
    return contentAlignment || explicitAlignment;
  }

  private resolveVerticalAlignment(card: CardViewModel): string {
    const cardType = this.cardTypes().find((item) => item.id === card.cardTypeId);
    if (!cardType?.isMetric) {
      if (card.metricContentJustify?.trim()) {
        return this.normalizeVerticalAlignment(card.metricContentJustify);
      }
      const contentVerticalAlignment = this.getTextCardVerticalAlignmentFromContent(card.content);
      if (contentVerticalAlignment) {
        return contentVerticalAlignment;
      }
      return this.normalizeVerticalAlignment(card.metricContentJustify);
    }
    if (card.contentVerticalAlign?.trim()) {
      return this.normalizeVerticalAlignment(card.contentVerticalAlign);
    }
    return 'vertical-center';
  }

  private getTextCardVerticalAlignmentFromContent(
    content: string | null | undefined,
  ): string | null {
    if (!content) return null;
    const parsedContent = this.parseContent(content);
    const paragraph = parsedContent.content?.find((node) => node.type === 'paragraph');
    const rawValue = paragraph?.attrs?.['verticalAlign'];
    if (typeof rawValue !== 'string') {
      return null;
    }
    return this.normalizeVerticalAlignment(rawValue);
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

  private serializeTextCardContent(content: string | JSONContent, alignment: string): string {
    const parsedContent =
      typeof content === 'string' ? this.parseContent(content) : (content as JSONContent);
    const normalizedAlignment = this.normalizeVerticalAlignment(alignment);
    const nodes = parsedContent.content ?? [];
    const paragraph = nodes.find((node) => node.type === 'paragraph');
    if (paragraph) {
      paragraph.attrs = { ...(paragraph.attrs ?? {}), verticalAlign: normalizedAlignment };
    } else {
      nodes.push({
        type: 'paragraph',
        attrs: { verticalAlign: normalizedAlignment },
        content: [],
      });
      parsedContent.content = nodes;
    }
    return JSON.stringify(parsedContent);
  }
}
