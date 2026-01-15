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
import {
  BACKGROUND_COLOR_OPTIONS,
  BORDER_COLOR_OPTIONS,
  METRIC_COLOR_OPTIONS,
} from './color-options';
import { ColorPickerComponent } from './color-picker';
import {
  AlignmentPickerComponent,
  BorderStylePickerComponent,
  TextSizePickerComponent,
} from './style-options';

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
  titleColor: FormControl<string>;
  titleSize: FormControl<string>;
  descriptionJustify: FormControl<string>;
  descriptionColor: FormControl<string>;
  descriptionSize: FormControl<string>;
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
    AlignmentPickerComponent,
    BorderStylePickerComponent,
    Button,
    CardPreviewComponent,
    Checkbox,
    ColorPickerComponent,
    CommonModule,
    DropDown,
    Icon,
    InputText,
    Modal,
    ReactiveFormsModule,
    TextSizePickerComponent,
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
                <div class="space-y-6">
                  <!-- Title Styling -->
                  @if (titleValue()) {
                    <div
                      class="flex flex-col gap-4 rounded-lg border border-base-300 bg-base-300/30 p-4">
                      <div
                        class="flex items-center justify-between border-b border-base-content/10 pb-2">
                        <div class="flex items-center gap-2">
                          <app-icon iconCode="title" class="text-primary" />
                          <h4 class="text-xs font-bold opacity-60">Title Styling</h4>
                        </div>
                        <app-alignment-picker
                          [value]="titleJustifyValue() || 'text-left'"
                          (valueChange)="onTitleJustifySelected($event)" />
                      </div>
                      <app-text-size-picker
                        [value]="titleSizeValue() || 'text-lg'"
                        (valueChange)="onTitleSizeSelected($event)" />
                      <app-color-picker
                        [value]="titleColorValue()"
                        [options]="metricColorOptions"
                        (valueChange)="onTitleColorChanged($event || '')" />
                    </div>
                  }

                  <!-- Description Styling -->
                  @if (descriptionValue()) {
                    <div
                      class="flex flex-col gap-4 rounded-lg border border-base-300 bg-base-300/30 p-4">
                      <div
                        class="flex items-center justify-between border-b border-base-content/10 pb-2">
                        <div class="flex items-center gap-2">
                          <app-icon iconCode="description" class="text-primary" />
                          <h4 class="text-xs font-bold opacity-60">Description Styling</h4>
                        </div>
                        <app-alignment-picker
                          [value]="descriptionJustifyValue() || 'text-left'"
                          (valueChange)="onDescriptionJustifySelected($event)" />
                      </div>
                      <app-text-size-picker
                        [value]="descriptionSizeValue() || 'text-sm'"
                        (valueChange)="onDescriptionSizeSelected($event)" />
                      <app-color-picker
                        [value]="descriptionColorValue()"
                        [options]="metricColorOptions"
                        (valueChange)="onDescriptionColorChanged($event || '')" />
                    </div>
                  }

                  <!-- Content / Metric Styling -->
                  @if (
                    (selectedCardType()?.isMetric && metricIdValue()) ||
                    (!selectedCardType()?.isMetric && contentValue())
                  ) {
                    <div
                      class="flex flex-col gap-4 rounded-lg border border-base-300 bg-base-300/30 p-4">
                      <div
                        class="flex items-center justify-between border-b border-base-content/10 pb-2">
                        <div class="flex items-center gap-2">
                          <app-icon
                            [iconCode]="
                              (selectedCardType()?.isMetric ?? true) ? 'analytics' : 'notes'
                            "
                            class="text-primary" />
                          <h4 class="text-xs font-bold opacity-60">
                            {{ (selectedCardType()?.isMetric ?? true) ? 'Metric' : 'Content' }}
                            Styling
                          </h4>
                        </div>
                        <app-alignment-picker
                          [value]="metricJustifyValue() || 'text-left'"
                          (valueChange)="onMetricJustifySelected($event)" />
                      </div>
                      <app-text-size-picker
                        [value]="metricSizeValue() || 'text-lg'"
                        (valueChange)="onMetricSizeSelected($event)" />
                      <app-color-picker
                        [value]="metricColorValue()"
                        [options]="metricColorOptions"
                        (valueChange)="onMetricColorChanged($event || '')" />
                    </div>
                  }

                  <!-- Card Styling (Background, Border) -->
                  <div
                    class="flex flex-col gap-4 rounded-lg border border-base-300 bg-base-300/30 p-4">
                    <div class="flex items-center gap-2 border-b border-base-content/10 pb-2">
                      <app-icon iconCode="style" class="text-primary" />
                      <h4 class="text-xs font-bold opacity-60">Card Styling</h4>
                    </div>
                    <div class="grid grid-cols-2 gap-4">
                      <div>
                        <div class="label !pt-0">Background</div>
                        <app-color-picker
                          [value]="backgroundColorValue()"
                          [options]="backgroundColorOptions"
                          (valueChange)="onBackgroundColorChanged($event || '')" />
                      </div>
                      <div>
                        <div class="label !pt-0">Border</div>
                        <app-color-picker
                          [value]="borderColorValue()"
                          [options]="borderColorOptions"
                          (valueChange)="onBorderColorChanged($event || '')" />
                      </div>
                    </div>

                    <div class="flex flex-col gap-2">
                      <div class="label !pt-0 !pb-0">Border Style</div>
                      <app-border-style-picker
                        [value]="borderStyleValue() || 'solid'"
                        (valueChange)="onBorderStyleSelected($event)" />
                    </div>

                    <app-checkbox
                      [formControl]="showBorderControl()"
                      [checked]="!!showBorderControl().value"
                      label="Show Border" />
                  </div>
                </div>
              }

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

          <div class="flex flex-col">
            <div class="mb-3 flex items-center justify-between">
              <h3 class="text-sm font-semibold text-base-content/60">Preview</h3>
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
                  [titleColor]="previewTitleColor()"
                  [titleSize]="previewTitleSize()"
                  [descriptionJustify]="previewDescriptionJustify()"
                  [descriptionColor]="previewDescriptionColor()"
                  [descriptionSize]="previewDescriptionSize()"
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
  /** Emitted when the item is deleted */
  readonly delete = output<CardViewModel>();
  /** Emitted when the dialog should close */
  readonly closeDialog = output<void>();

  protected readonly metricColorOptions = METRIC_COLOR_OPTIONS;
  protected readonly backgroundColorOptions = BACKGROUND_COLOR_OPTIONS;
  protected readonly borderColorOptions = BORDER_COLOR_OPTIONS;

  protected readonly activeTab = signal<'settings' | 'styling'>('settings');
  protected readonly previewIsDark = signal(false);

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
    titleColor: this.fb.control('text-base-content'),
    titleSize: this.fb.control('text-lg'),
    descriptionJustify: this.fb.control('text-left'),
    descriptionColor: this.fb.control('text-base-content'),
    descriptionSize: this.fb.control('text-sm'),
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
  protected readonly titleColorValue = toSignal(this.cardForm.controls.titleColor.valueChanges, {
    initialValue: this.cardForm.controls.titleColor.value,
  });
  protected readonly titleSizeValue = toSignal(this.cardForm.controls.titleSize.valueChanges, {
    initialValue: this.cardForm.controls.titleSize.value,
  });
  protected readonly descriptionJustifyValue = toSignal(
    this.cardForm.controls.descriptionJustify.valueChanges,
    {
      initialValue: this.cardForm.controls.descriptionJustify.value,
    },
  );
  protected readonly descriptionColorValue = toSignal(
    this.cardForm.controls.descriptionColor.valueChanges,
    {
      initialValue: this.cardForm.controls.descriptionColor.value,
    },
  );
  protected readonly descriptionSizeValue = toSignal(
    this.cardForm.controls.descriptionSize.valueChanges,
    {
      initialValue: this.cardForm.controls.descriptionSize.value,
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
  protected readonly previewTitleColor = computed(() => {
    const value = this.titleColorValue();
    return typeof value === 'string' ? value : 'text-base-content';
  });
  protected readonly previewTitleSize = computed(() => {
    const value = this.titleSizeValue();
    return typeof value === 'string' ? value : 'text-lg';
  });
  protected readonly previewDescriptionJustify = computed(() => {
    const value = this.descriptionJustifyValue();
    return typeof value === 'string' ? value : 'text-left';
  });
  protected readonly previewDescriptionColor = computed(() => {
    const value = this.descriptionColorValue();
    return typeof value === 'string' ? value : 'text-base-content';
  });
  protected readonly previewDescriptionSize = computed(() => {
    const value = this.descriptionSizeValue();
    return typeof value === 'string' ? value : 'text-sm';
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
          titleColor: card.titleColor || 'text-base-content',
          titleSize: card.titleSize || 'text-lg',
          descriptionJustify: card.descriptionJustify || 'text-left',
          descriptionColor: card.descriptionColor || 'text-base-content',
          descriptionSize: card.descriptionSize || 'text-sm',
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
  protected readonly titleColorControl = () => this.getFormControl('titleColor');
  protected readonly titleSizeControl = () => this.getFormControl('titleSize');
  protected readonly descriptionJustifyControl = () => this.getFormControl('descriptionJustify');
  protected readonly descriptionColorControl = () => this.getFormControl('descriptionColor');
  protected readonly descriptionSizeControl = () => this.getFormControl('descriptionSize');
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

  protected onDelete(): void {
    const card = this.card();
    if (card) {
      this.delete.emit(card);
    }
  }

  protected onAggregationStrategySelected(option: StyleOption): void {
    (this.aggregationStrategyControl() as FormControl<string>).patchValue(option.value);
  }

  protected onMetricSizeSelected(value: string): void {
    (this.metricSizeControl() as FormControl<string>).patchValue(value);
  }

  protected onMetricColorChanged(value: string): void {
    (this.metricColorControl() as FormControl<string>).patchValue(value);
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

  protected onTitleJustifySelected(value: string): void {
    (this.titleJustifyControl() as FormControl<string>).patchValue(value);
  }

  protected onDescriptionJustifySelected(value: string): void {
    (this.descriptionJustifyControl() as FormControl<string>).patchValue(value);
  }

  protected onMetricJustifySelected(value: string): void {
    (this.metricJustifyControl() as FormControl<string>).patchValue(value);
  }

  protected onTitleSizeSelected(value: string): void {
    (this.titleSizeControl() as FormControl<string>).patchValue(value);
  }

  protected onTitleColorChanged(value: string): void {
    (this.titleColorControl() as FormControl<string>).patchValue(value);
  }

  protected onDescriptionSizeSelected(value: string): void {
    (this.descriptionSizeControl() as FormControl<string>).patchValue(value);
  }

  protected onDescriptionColorChanged(value: string): void {
    (this.descriptionColorControl() as FormControl<string>).patchValue(value);
  }

  protected togglePreviewTheme(): void {
    this.previewIsDark.update((isDark) => !isDark);
  }

  private getFormControl(name: keyof CardFormModel) {
    return this.cardForm.controls[name];
  }
}
