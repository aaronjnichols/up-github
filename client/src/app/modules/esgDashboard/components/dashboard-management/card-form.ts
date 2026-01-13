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
import { Button } from 'app/components/button/button';
import { Checkbox } from 'app/components/checkbox/checkbox';
import { DropDown } from 'app/components/dropdown/dropdown';
import { Icon } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import {
  CardBindingModel,
  CardTypeViewModel,
  CardViewModel,
  DataPointViewModel,
  MetricViewModel,
  SectionViewModel,
} from '../../../dataDashboards/viewmodels';
import { CardPreviewComponent } from '../card-preview/card-preview';
import { BackgroundColorDropdownComponent } from './color-dropdowns/background-color-dropdown';
import { BorderColorDropdownComponent } from './color-dropdowns/border-color-dropdown';
import { MetricColorDropdownComponent } from './color-dropdowns/metric-color-dropdown';

type StyleOption = { label: string; value: string };

type CardFormModel = {
  title: FormControl<string | null>;
  cardTypeId: FormControl<number>;
  metricId: FormControl<number | null>;
  sectionId: FormControl<number | null>;
  content: FormControl<string>;
  description: FormControl<string>;
  isActive: FormControl<boolean>;
  aggregationStrategy: FormControl<string>;
  metricColor: FormControl<string>;
  metricSize: FormControl<string>;
  backgroundColor: FormControl<string>;
  borderStyle: FormControl<string>;
  borderColor: FormControl<string>;
  showBorder: FormControl<boolean>;
  showAggregationStrategy: FormControl<boolean>;
  titleJustify: FormControl<string>;
  descriptionJustify: FormControl<string>;
  metricJustify: FormControl<string>;
  columnSpan: FormControl<number>;
};

export type CardFormValue = Omit<
  CardBindingModel,
  'dashboardId' | 'displayOrder' | 'content' | 'sectionId'
> & {
  aggregationStrategy: string;
  columnSpan: number;
  content: string;
  sectionId: number | null;
};

@Component({
  selector: 'app-card-form',
  imports: [
    BackgroundColorDropdownComponent,
    Button,
    CardPreviewComponent,
    Checkbox,
    CommonModule,
    DropDown,
    BorderColorDropdownComponent,
    Icon,
    InputText,
    MetricColorDropdownComponent,
    Modal,
    ReactiveFormsModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-modal
      [visible]="isOpen()"
      (visibleChange)="closeDialog.emit()"
      [title]="isEditing() ? 'Edit Card' : 'Add Card'"
      width="Large">
      @if (isOpen()) {
        <div class="my-4 grid grid-cols-2 gap-6">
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
              id="cardForm"
              #cardFormRef="ngForm"
              [formGroup]="cardForm"
              (ngSubmit)="onSubmit()"
              class="flex flex-auto flex-col">
              @if (activeTab() === 'settings') {
                <div class="space-y-4">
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
                    placeholder="Card title"
                    class="block" />

                  <app-input-text
                    [formControl]="descriptionControl()"
                    label="Description"
                    placeholder="Card description"
                    class="block" />

                  <div>
                    @if (selectedCardType()?.isMetric) {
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
                    } @else {
                      <app-input-text
                        [formControl]="contentControl()"
                        label="Content"
                        placeholder="Card content text" />
                    }
                  </div>

                  <app-checkbox
                    [formControl]="isActiveControl()"
                    [checked]="!!isActiveControl().value"
                    label="Is Visible"
                    class="block" />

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
                    <app-checkbox
                      [formControl]="showAggregationStrategyControl()"
                      [checked]="!!showAggregationStrategyControl().value"
                      label="Show Aggregation Strategy"
                      class="mt-4 block" />
                  }

                  <div>
                    <label class="label" for="column-span-dropdown">Column Span</label>
                    <app-dropdown
                      id="column-span-dropdown"
                      [items]="columnSpanOptions()"
                      [filterFn]="filterColumnSpan"
                      [trackBy]="trackColumnSpan"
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
                </div>
              }

              @if (activeTab() === 'styling') {
                <div class="space-y-4">
                  <div>
                    <label class="label" for="metric-size-dropdown">
                      {{ (selectedCardType()?.isMetric ?? true) ? 'Metric' : 'Text' }} Size
                    </label>
                    <app-dropdown
                      id="metric-size-dropdown"
                      [items]="metricSizeOptions()"
                      [filterFn]="filterMetricSizes"
                      [trackBy]="trackMetricSize"
                      [selectedItem]="getSelectedMetricSize()"
                      (selectionChange)="onMetricSizeSelected($event)"
                      placeholder="Select size">
                      <ng-template #selected let-item>
                        <div>{{ item.label }}</div>
                      </ng-template>
                      <ng-template #item let-option>
                        <div class="px-4 py-3">{{ option.label }}</div>
                      </ng-template>
                    </app-dropdown>
                  </div>

                  <div>
                    <label class="label" for="metric-color-dropdown">
                      {{ (selectedCardType()?.isMetric ?? true) ? 'Metric' : 'Text' }} Color
                    </label>
                    <app-metric-color-dropdown
                      id="metric-color-dropdown"
                      [value]="metricColorValue()"
                      (valueChange)="onMetricColorChanged($event)"
                      placeholder="Select color" />
                  </div>

                  <div>
                    <label class="label" for="bg-color-dropdown">Background Color</label>
                    <app-background-color-dropdown
                      id="bg-color-dropdown"
                      [value]="backgroundColorValue()"
                      (valueChange)="onBackgroundColorChanged($event)"
                      placeholder="Select background color" />
                  </div>

                  <div>
                    <label class="label" for="border-style-dropdown">Border Style</label>
                    <app-dropdown
                      id="border-style-dropdown"
                      [items]="borderStyleOptions()"
                      [filterFn]="filterColors"
                      [trackBy]="trackColor"
                      [selectedItem]="getSelectedBorderStyle()"
                      (selectionChange)="onBorderStyleSelected($event)"
                      placeholder="Select border style">
                      <ng-template #selected let-item>
                        <div>{{ item.label }}</div>
                      </ng-template>
                      <ng-template #item let-option>
                        <div class="px-4 py-3">{{ option.label }}</div>
                      </ng-template>
                    </app-dropdown>
                  </div>

                  <div>
                    <label class="label" for="border-color-dropdown">Border Color</label>
                    <app-border-color-dropdown
                      id="border-color-dropdown"
                      [value]="borderColorValue()"
                      (valueChange)="onBorderColorChanged($event)"
                      placeholder="Select border color" />
                  </div>

                  <app-checkbox
                    [formControl]="showBorderControl()"
                    [checked]="!!showBorderControl().value"
                    label="Show Border" />

                  <div>
                    <label class="label" for="title-justify-dropdown">Title Alignment</label>
                    <app-dropdown
                      id="title-justify-dropdown"
                      [items]="justifyOptions()"
                      [filterFn]="filterColors"
                      [trackBy]="trackColor"
                      [selectedItem]="getSelectedTitleJustify()"
                      (selectionChange)="onTitleJustifySelected($event)"
                      placeholder="Select title alignment">
                      <ng-template #selected let-item>
                        <div>{{ item.label }}</div>
                      </ng-template>
                      <ng-template #item let-option>
                        <div class="px-4 py-3">{{ option.label }}</div>
                      </ng-template>
                    </app-dropdown>
                  </div>

                  <div>
                    <label class="label" for="description-justify-dropdown">
                      Description Alignment
                    </label>
                    <app-dropdown
                      id="description-justify-dropdown"
                      [items]="justifyOptions()"
                      [filterFn]="filterColors"
                      [trackBy]="trackColor"
                      [selectedItem]="getSelectedDescriptionJustify()"
                      (selectionChange)="onDescriptionJustifySelected($event)"
                      placeholder="Select description alignment">
                      <ng-template #selected let-item>
                        <div>{{ item.label }}</div>
                      </ng-template>
                      <ng-template #item let-option>
                        <div class="px-4 py-3">{{ option.label }}</div>
                      </ng-template>
                    </app-dropdown>
                  </div>

                  <div>
                    <label class="label" for="metric-justify-dropdown">
                      {{ (selectedCardType()?.isMetric ?? true) ? 'Metric' : 'Text' }} Alignment
                    </label>
                    <app-dropdown
                      id="metric-justify-dropdown"
                      [items]="justifyOptions()"
                      [filterFn]="filterColors"
                      [trackBy]="trackColor"
                      [selectedItem]="getSelectedMetricJustify()"
                      (selectionChange)="onMetricJustifySelected($event)"
                      placeholder="Select alignment">
                      <ng-template #selected let-item>
                        <div>{{ item.label }}</div>
                      </ng-template>
                      <ng-template #item let-option>
                        <div class="px-4 py-3">{{ option.label }}</div>
                      </ng-template>
                    </app-dropdown>
                  </div>
                </div>
              }

              <ng-template #footer>
                <div class="mt-6 flex justify-end gap-2">
                  <app-button text="Cancel" color="Secondary" type="button" (click)="onCancel()" />
                  <app-button
                    text="Save"
                    color="Primary"
                    type="submit"
                    form="cardForm"
                    [disabled]="cardForm.invalid" />
                </div>
              </ng-template>
            </form>
          </div>

          <div class="flex flex-col">
            <div class="mb-3 flex items-center justify-between">
              <h3 class="text-sm font-semibold text-base-content/60 uppercase">Preview</h3>
              <button
                type="button"
                (click)="togglePreviewTheme()"
                class="btn gap-2 btn-ghost btn-sm"
                [title]="previewIsDark() ? 'Switch to light mode' : 'Switch to dark mode'">
                @if (previewIsDark()) {
                  <app-icon iconCode="light_mode" />
                  <span class="text-xs">Light Mode</span>
                } @else {
                  <app-icon iconCode="dark_mode" />
                  <span class="text-xs">Dark Mode</span>
                }
              </button>
            </div>
            <div
              [attr.data-theme]="previewIsDark() ? 'dark' : 'light'"
              class="rounded-lg p-4 transition-colors">
              @if (selectedCardType()) {
                <app-card-preview
                  [title]="previewTitle()"
                  [description]="previewDescription()"
                  [isMetric]="selectedCardType()?.isMetric ?? true"
                  [content]="contentValue() || ''"
                  [dataPoints]="previewDataPoints()"
                  [aggregationStrategy]="previewAggregationStrategy()"
                  [metricColor]="previewMetricColor()"
                  [metricSize]="previewMetricSize()"
                  [backgroundColor]="previewBackgroundColor()"
                  [borderStyle]="previewBorderStyle()"
                  [borderColor]="previewBorderColor()"
                  [showBorder]="!!showBorderValue()"
                  [showAggregationStrategy]="!!showAggregationStrategyValue()"
                  [titleJustify]="previewTitleJustify()"
                  [descriptionJustify]="previewDescriptionJustify()"
                  [metricJustify]="previewMetricJustify()" />
              } @else {
                <div
                  class="flex items-center justify-center rounded-lg border border-dashed border-base-content/20 py-12 text-center">
                  <p class="text-sm text-base-content/50">Select a metric to see preview</p>
                </div>
              }
            </div>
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
  /** Emitted when the dialog should close */
  readonly closeDialog = output<void>();

  protected readonly activeTab = signal<'settings' | 'styling'>('settings');
  protected readonly previewIsDark = signal(false);

  protected readonly metricSizeOptions = computed(() => [
    { label: 'Extra Small', value: 'text-xs' },
    { label: 'Small', value: 'text-sm' },
    { label: 'Base', value: 'text-base' },
    { label: 'Large', value: 'text-lg' },
    { label: 'Extra Large', value: 'text-xl' },
    { label: '2X Large', value: 'text-2xl' },
    { label: '3X Large', value: 'text-3xl' },
    { label: '4X Large', value: 'text-4xl' },
    { label: '5X Large', value: 'text-5xl' },
  ]);

  protected readonly borderStyleOptions = computed(() => [
    { label: 'Solid', value: 'solid' },
    { label: 'Dashed', value: 'dashed' },
    { label: 'Dotted', value: 'dotted' },
  ]);

  protected readonly justifyOptions = computed(() => [
    { label: 'Left', value: 'text-left' },
    { label: 'Center', value: 'text-center' },
    { label: 'Right', value: 'text-right' },
  ]);

  protected readonly aggregationStrategyOptions = computed(() => [
    { label: 'Sum', value: 'sum' },
    { label: 'Average', value: 'average' },
    { label: 'Minimum', value: 'min' },
    { label: 'Maximum', value: 'max' },
    { label: 'Count', value: 'count' },
    { label: 'Latest', value: 'latest' },
    { label: 'First', value: 'first' },
  ]);

  protected readonly columnSpanOptions = computed(() => {
    const section = this.selectedSection();
    const maxCols = section ? section.columnCount : this.dashboardColumnCount() || 2;
    return Array.from({ length: maxCols }, (_, i) => ({
      label: i + 1 === 1 ? '1 Column' : `${i + 1} Columns`,
      value: i + 1,
    }));
  });

  protected readonly cardForm = this.fb.group<CardFormModel>({
    title: this.fb.control(''),
    cardTypeId: this.fb.control(0, Validators.required),
    metricId: this.fb.control(null),
    sectionId: this.fb.control(null),
    content: this.fb.control(''),
    description: this.fb.control(''),
    isActive: this.fb.control(true),
    aggregationStrategy: this.fb.control('average'),
    metricColor: this.fb.control('text-base-content'),
    metricSize: this.fb.control('text-lg'),
    backgroundColor: this.fb.control('bg-base-100'),
    borderStyle: this.fb.control('solid'),
    borderColor: this.fb.control('border-base-content'),
    showBorder: this.fb.control(true),
    showAggregationStrategy: this.fb.control(true),
    titleJustify: this.fb.control('text-left'),
    descriptionJustify: this.fb.control('text-left'),
    metricJustify: this.fb.control('text-left'),
    columnSpan: this.fb.control(1),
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
  protected readonly descriptionValue = toSignal(this.cardForm.controls.description.valueChanges, {
    initialValue: this.cardForm.controls.description.value,
  });
  protected readonly aggregationStrategyValue = toSignal(
    this.cardForm.controls.aggregationStrategy.valueChanges,
    {
      initialValue: this.cardForm.controls.aggregationStrategy.value,
    },
  );
  protected readonly metricColorValue = toSignal(this.cardForm.controls.metricColor.valueChanges, {
    initialValue: this.cardForm.controls.metricColor.value,
  });
  protected readonly metricSizeValue = toSignal(this.cardForm.controls.metricSize.valueChanges, {
    initialValue: this.cardForm.controls.metricSize.value,
  });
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
  protected readonly titleJustifyValue = toSignal(
    this.cardForm.controls.titleJustify.valueChanges,
    {
      initialValue: this.cardForm.controls.titleJustify.value,
    },
  );
  protected readonly descriptionJustifyValue = toSignal(
    this.cardForm.controls.descriptionJustify.valueChanges,
    {
      initialValue: this.cardForm.controls.descriptionJustify.value,
    },
  );
  protected readonly metricJustifyValue = toSignal(
    this.cardForm.controls.metricJustify.valueChanges,
    {
      initialValue: this.cardForm.controls.metricJustify.value,
    },
  );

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

  protected getSelectedMetricSize(): StyleOption | null {
    const value = this.metricSizeValue();
    return this.metricSizeOptions().find((o) => o.value === value) ?? null;
  }

  protected getSelectedBorderStyle(): StyleOption | null {
    const value = this.borderStyleValue();
    return this.borderStyleOptions().find((o) => o.value === value) ?? null;
  }

  protected getSelectedTitleJustify(): StyleOption | null {
    const value = this.titleJustifyValue();
    return this.justifyOptions().find((o) => o.value === value) ?? null;
  }

  protected getSelectedDescriptionJustify(): StyleOption | null {
    const value = this.descriptionJustifyValue();
    return this.justifyOptions().find((o) => o.value === value) ?? null;
  }

  protected getSelectedMetricJustify(): StyleOption | null {
    const value = this.metricJustifyValue();
    return this.justifyOptions().find((o) => o.value === value) ?? null;
  }

  protected readonly previewMetricColor = computed(() => {
    const value = this.metricColorValue();
    return typeof value === 'string' ? value : 'text-base-content';
  });

  protected readonly previewMetricSize = computed(() => {
    const value = this.metricSizeValue();
    return typeof value === 'string' ? value : 'text-lg';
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

  protected readonly previewTitleJustify = computed(() => {
    const value = this.titleJustifyValue();
    return typeof value === 'string' ? value : 'text-left';
  });

  protected readonly previewDescriptionJustify = computed(() => {
    const value = this.descriptionJustifyValue();
    return typeof value === 'string' ? value : 'text-left';
  });

  protected readonly previewMetricJustify = computed(() => {
    const value = this.metricJustifyValue();
    return typeof value === 'string' ? value : 'text-left';
  });

  protected readonly previewTitle = computed(() => {
    const title = this.titleValue();
    return typeof title === 'string' && title ? title : '';
  });

  protected readonly previewDescription = computed(() => {
    const desc = this.descriptionValue();
    return typeof desc === 'string' && desc ? desc : null;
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

  protected readonly previewDataPoints = computed(() => {
    const selectedMetricId = this.metricIdValue();
    const allDataPoints = this.dataPoints();

    if (selectedMetricId && allDataPoints.length > 0) {
      const realData = allDataPoints.filter((dp) => dp.metricId === selectedMetricId);
      if (realData.length > 0) {
        return realData;
      }
    }

    const now = Date.now();
    return [
      {
        id: 1,
        metricId: 0,
        valueTypeId: 0,
        numericValue: 85,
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
      if (!this.isOpen()) return;

      this.activeTab.set('settings');

      const card = this.card();
      const aggregationStrategy = this.cardAggregationStrategy();
      if (this.isEditing() && card) {
        this.cardForm.patchValue({
          title: card.title,
          cardTypeId: card.cardTypeId,
          metricId: card.metricId,
          sectionId: card.sectionId ?? null,
          content: card.content || '',
          description: card.description || '',
          isActive: card.isActive,
          aggregationStrategy: aggregationStrategy || 'average',
          metricColor: card.metricColor || 'text-base-content',
          metricSize: card.metricSize || 'text-lg',
          backgroundColor: card.backgroundColor || 'bg-base-100',
          borderStyle: card.borderStyle || 'solid',
          borderColor: card.borderColor || 'border-base-content',
          showBorder: card.showBorder !== false,
          showAggregationStrategy: card.showAggregationStrategy !== false,
          titleJustify: card.titleJustify || 'text-left',
          descriptionJustify: card.descriptionJustify || 'text-left',
          metricJustify: card.metricJustify || 'text-left',
          columnSpan: card.columnSpan || 1,
        });
      } else {
        this.cardForm.reset({
          title: '',
          cardTypeId: 0,
          metricId: null,
          content: '',
          description: '',
          isActive: true,
          metricColor: 'text-base-content',
          metricSize: 'text-lg',
          backgroundColor: 'bg-base-100',
          borderStyle: 'solid',
          borderColor: 'border-base-content',
          showBorder: true,
          showAggregationStrategy: true,
          titleJustify: 'text-left',
          descriptionJustify: 'text-left',
          metricJustify: 'text-left',
          columnSpan: 1,
          sectionId: this.sectionId() ?? null,
        });
      }
    });
  }

  protected readonly titleControl = () => this.getFormControl('title');
  protected readonly cardTypeIdControl = () => this.getFormControl('cardTypeId');
  protected readonly metricIdControl = () => this.getFormControl('metricId');
  protected readonly contentControl = () => this.getFormControl('content');
  protected readonly descriptionControl = () => this.getFormControl('description');
  protected readonly isActiveControl = () => this.getFormControl('isActive');
  protected readonly aggregationStrategyControl = () => this.getFormControl('aggregationStrategy');
  protected readonly metricColorControl = () => this.getFormControl('metricColor');
  protected readonly metricSizeControl = () => this.getFormControl('metricSize');
  protected readonly backgroundColorControl = () => this.getFormControl('backgroundColor');
  protected readonly borderStyleControl = () => this.getFormControl('borderStyle');
  protected readonly borderColorControl = () => this.getFormControl('borderColor');
  protected readonly showBorderControl = () => this.getFormControl('showBorder');
  protected readonly showAggregationStrategyControl = () =>
    this.getFormControl('showAggregationStrategy');
  protected readonly titleJustifyControl = () => this.getFormControl('titleJustify');
  protected readonly descriptionJustifyControl = () => this.getFormControl('descriptionJustify');
  protected readonly metricJustifyControl = () => this.getFormControl('metricJustify');
  protected readonly columnSpanControl = () => this.getFormControl('columnSpan');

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
    return section?.title?.toLowerCase().includes(filterText.toLowerCase()) ?? false;
  };

  protected readonly trackSection = (index: number, item: SectionViewModel): number => {
    return item.id;
  };

  protected onSectionSelected(section: SectionViewModel | null): void {
    (this.getFormControl('sectionId') as FormControl<number | null>).patchValue(
      section?.id ?? null,
    );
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

  protected readonly trackAggregationStrategy = (
    index: number,
    option: { label: string; value: string },
  ): string => {
    return option.value;
  };

  protected readonly filterMetricSizes = (
    option: { label: string; value: string },
    filterText: string,
  ): boolean => {
    return option.label.toLowerCase().includes(filterText.toLowerCase());
  };

  protected readonly trackMetricSize = (
    index: number,
    option: { label: string; value: string },
  ): string => {
    return option.value;
  };

  protected readonly filterColors = (
    option: { label: string; value: string },
    filterText: string,
  ): boolean => {
    return option.label.toLowerCase().includes(filterText.toLowerCase());
  };

  protected readonly trackColor = (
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

  protected getSelectedColumnSpan(): { label: string; value: number } | null {
    const value = this.columnSpanControl().value;
    return this.columnSpanOptions().find((o) => o.value === value) ?? null;
  }

  protected onColumnSpanSelected(option: { label: string; value: number }): void {
    (this.columnSpanControl() as FormControl<number>).patchValue(option.value);
  }

  protected onSubmit(): void {
    if (this.cardForm.invalid) return;
    this.save.emit(this.cardForm.getRawValue());
  }

  protected onCancel(): void {
    this.closeDialog.emit();
  }

  protected onAggregationStrategySelected(option: StyleOption): void {
    (this.aggregationStrategyControl() as FormControl<string>).patchValue(option.value);
  }

  protected onMetricSizeSelected(option: StyleOption): void {
    (this.metricSizeControl() as FormControl<string>).patchValue(option.value);
  }

  protected onMetricColorChanged(value: string): void {
    (this.metricColorControl() as FormControl<string>).patchValue(value);
  }

  protected onBorderStyleSelected(option: StyleOption): void {
    (this.borderStyleControl() as FormControl<string>).patchValue(option.value);
  }

  protected onBackgroundColorChanged(value: string): void {
    (this.backgroundColorControl() as FormControl<string>).patchValue(value);
  }

  protected onBorderColorChanged(value: string): void {
    (this.borderColorControl() as FormControl<string>).patchValue(value);
  }

  protected onTitleJustifySelected(option: StyleOption): void {
    (this.titleJustifyControl() as FormControl<string>).patchValue(option.value);
  }

  protected onDescriptionJustifySelected(option: StyleOption): void {
    (this.descriptionJustifyControl() as FormControl<string>).patchValue(option.value);
  }

  protected onMetricJustifySelected(option: StyleOption): void {
    (this.metricJustifyControl() as FormControl<string>).patchValue(option.value);
  }

  protected togglePreviewTheme(): void {
    this.previewIsDark.update((isDark) => !isDark);
  }

  private getFormControl(name: keyof CardFormModel) {
    return this.cardForm.controls[name];
  }
}
