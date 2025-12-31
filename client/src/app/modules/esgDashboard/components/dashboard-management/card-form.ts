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
} from '../../../dataDashboards/viewmodels';
import { CardPreviewComponent } from '../card-preview/card-preview';

type StyleOption = { label: string; value: string };

type CardFormModel = {
  title: FormControl<string>;
  cardTypeId: FormControl<number>;
  metricId: FormControl<number>;
  description: FormControl<string>;
  isActive: FormControl<boolean>;
  aggregationStrategy: FormControl<string>;
  metricColor: FormControl<string>;
  metricSize: FormControl<string>;
  backgroundColor: FormControl<string>;
  borderStyle: FormControl<string>;
  borderColor: FormControl<string>;
  showBorder: FormControl<boolean>;
  titleJustify: FormControl<string>;
  descriptionJustify: FormControl<string>;
  metricJustify: FormControl<string>;
};

export type CardFormValue = Omit<CardBindingModel, 'dashboardId' | 'displayOrder'> & {
  aggregationStrategy: string;
};

@Component({
  selector: 'app-card-form',
  imports: [
    Button,
    CardPreviewComponent,
    Checkbox,
    CommonModule,
    DropDown,
    Icon,
    InputText,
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
              #cardFormRef="ngForm"
              [formGroup]="cardForm"
              (ngSubmit)="onSubmit()"
              class="flex flex-auto flex-col">
              @if (activeTab() === 'settings') {
                <div class="space-y-4">
                  <app-input-text
                    [formControl]="titleControl()"
                    label="Title"
                    placeholder="Card title" />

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

                  <app-input-text
                    [formControl]="descriptionControl()"
                    label="Description"
                    placeholder="Card description" />

                  <app-checkbox
                    [formControl]="isActiveControl()"
                    [checked]="!!isActiveControl().value"
                    label="Is Visible" />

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
                </div>
              }

              @if (activeTab() === 'styling') {
                <div class="space-y-4">
                  <div>
                    <label class="label" for="metric-size-dropdown">Metric Size</label>
                    <app-dropdown
                      id="metric-size-dropdown"
                      [items]="metricSizeOptions()"
                      [filterFn]="filterMetricSizes"
                      [trackBy]="trackMetricSize"
                      [selectedItem]="getSelectedMetricSize()"
                      (selectionChange)="onMetricSizeSelected($event)"
                      placeholder="Select metric size">
                      <ng-template #selected let-item>
                        <div>{{ item.label }}</div>
                      </ng-template>
                      <ng-template #item let-option>
                        <div class="px-4 py-3">{{ option.label }}</div>
                      </ng-template>
                    </app-dropdown>
                  </div>

                  <div>
                    <label class="label" for="metric-color-dropdown">Metric Color</label>
                    <app-dropdown
                      id="metric-color-dropdown"
                      [items]="metricColorOptions()"
                      [filterFn]="filterColors"
                      [trackBy]="trackColor"
                      [selectedItem]="getSelectedMetricColor()"
                      (selectionChange)="onMetricColorSelected($event)"
                      placeholder="Select metric color">
                      <ng-template #selected let-item>
                        <div>{{ item.label }}</div>
                      </ng-template>
                      <ng-template #item let-option>
                        <div class="flex items-center gap-2 px-4 py-3">
                          <div
                            [class]="
                              'h-4 w-4 rounded ' + getMetricColorSwatchClass(option.value)
                            "></div>
                          <span>{{ option.label }}</span>
                        </div>
                      </ng-template>
                    </app-dropdown>
                  </div>

                  <div>
                    <label class="label" for="bg-color-dropdown">Background Color</label>
                    <app-dropdown
                      id="bg-color-dropdown"
                      [items]="backgroundColorOptions()"
                      [filterFn]="filterColors"
                      [trackBy]="trackColor"
                      [selectedItem]="getSelectedBackgroundColor()"
                      (selectionChange)="onBackgroundColorSelected($event)"
                      placeholder="Select background color">
                      <ng-template #selected let-item>
                        <div>{{ item.label }}</div>
                      </ng-template>
                      <ng-template #item let-option>
                        <div class="flex items-center gap-2 px-4 py-3">
                          <div [class]="'h-4 w-4 rounded ' + option.value"></div>
                          <span>{{ option.label }}</span>
                        </div>
                      </ng-template>
                    </app-dropdown>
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
                    <app-dropdown
                      id="border-color-dropdown"
                      [items]="borderColorOptions()"
                      [filterFn]="filterColors"
                      [trackBy]="trackColor"
                      [selectedItem]="getSelectedBorderColor()"
                      (selectionChange)="onBorderColorSelected($event)"
                      placeholder="Select border color">
                      <ng-template #selected let-item>
                        <div>{{ item.label }}</div>
                      </ng-template>
                      <ng-template #item let-option>
                        <div class="flex items-center gap-2 px-4 py-3">
                          <div
                            [class]="
                              'h-4 w-4 rounded ' + getBorderColorSwatchClass(option.value)
                            "></div>
                          <span>{{ option.label }}</span>
                        </div>
                      </ng-template>
                    </app-dropdown>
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
                    <label class="label" for="metric-justify-dropdown">Metric Alignment</label>
                    <app-dropdown
                      id="metric-justify-dropdown"
                      [items]="justifyOptions()"
                      [filterFn]="filterColors"
                      [trackBy]="trackColor"
                      [selectedItem]="getSelectedMetricJustify()"
                      (selectionChange)="onMetricJustifySelected($event)"
                      placeholder="Select metric alignment">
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
                    [attr.form]="cardFormRef.name"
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
              @if (selectedMetric()) {
                <app-card-preview
                  [title]="previewTitle()"
                  [description]="previewDescription()"
                  [dataPoints]="previewDataPoints()"
                  [aggregationStrategy]="previewAggregationStrategy()"
                  [metricColor]="previewMetricColor()"
                  [metricSize]="previewMetricSize()"
                  [backgroundColor]="previewBackgroundColor()"
                  [borderStyle]="previewBorderStyle()"
                  [borderColor]="previewBorderColor()"
                  [showBorder]="!!showBorderValue()"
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

  protected readonly metricColorOptions = computed(() => [
    { label: 'Default', value: 'text-base-content' },
    { label: 'Primary', value: 'text-primary' },
    { label: 'Secondary', value: 'text-secondary' },
    { label: 'Success', value: 'text-success' },
    { label: 'Warning', value: 'text-warning' },
    { label: 'Error', value: 'text-error' },
    { label: 'Info', value: 'text-info' },
  ]);

  protected readonly backgroundColorOptions = computed(() => [
    { label: 'Default', value: 'bg-base-100' },
    { label: 'Neutral', value: 'bg-base-200' },
    { label: 'Primary', value: 'bg-primary' },
    { label: 'Secondary', value: 'bg-secondary' },
    { label: 'Success', value: 'bg-success' },
    { label: 'Warning', value: 'bg-warning' },
    { label: 'Error', value: 'bg-error' },
    { label: 'Info', value: 'bg-info' },
  ]);

  protected readonly borderColorOptions = computed(() => [
    { label: 'Default', value: 'border-base-content' },
    { label: 'Neutral', value: 'border-base-200' },
    { label: 'Primary', value: 'border-primary' },
    { label: 'Secondary', value: 'border-secondary' },
    { label: 'Success', value: 'border-success' },
    { label: 'Warning', value: 'border-warning' },
    { label: 'Error', value: 'border-error' },
    { label: 'Info', value: 'border-info' },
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

  protected readonly cardForm = this.fb.group<CardFormModel>({
    title: this.fb.control('', Validators.required),
    cardTypeId: this.fb.control(0, Validators.required),
    metricId: this.fb.control(0, Validators.required),
    description: this.fb.control(''),
    isActive: this.fb.control(true),
    aggregationStrategy: this.fb.control('average'),
    metricColor: this.fb.control('text-base-content'),
    metricSize: this.fb.control('text-lg'),
    backgroundColor: this.fb.control('bg-base-100'),
    borderStyle: this.fb.control('solid'),
    borderColor: this.fb.control('border-base-content'),
    showBorder: this.fb.control(true),
    titleJustify: this.fb.control('text-left'),
    descriptionJustify: this.fb.control('text-left'),
    metricJustify: this.fb.control('text-left'),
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

  protected getSelectedAggregationStrategy(): StyleOption | null {
    const value = this.aggregationStrategyValue();
    return this.aggregationStrategyOptions().find((o) => o.value === value) ?? null;
  }

  protected getSelectedMetricSize(): StyleOption | null {
    const value = this.metricSizeValue();
    return this.metricSizeOptions().find((o) => o.value === value) ?? null;
  }

  protected getSelectedMetricColor(): StyleOption | null {
    const value = this.metricColorValue();
    return this.metricColorOptions().find((o) => o.value === value) ?? null;
  }

  protected getSelectedBackgroundColor(): StyleOption | null {
    const value = this.backgroundColorValue();
    return this.backgroundColorOptions().find((o) => o.value === value) ?? null;
  }

  protected getSelectedBorderStyle(): StyleOption | null {
    const value = this.borderStyleValue();
    return this.borderStyleOptions().find((o) => o.value === value) ?? null;
  }

  protected getSelectedBorderColor(): StyleOption | null {
    const value = this.borderColorValue();
    return this.borderColorOptions().find((o) => o.value === value) ?? null;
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
    return typeof title === 'string' && title ? title : 'Card Title';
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
      if (!this.isOpen()) return;

      this.activeTab.set('settings');

      const card = this.card();
      const aggregationStrategy = this.cardAggregationStrategy();
      if (this.isEditing() && card) {
        this.cardForm.patchValue({
          title: card.title,
          cardTypeId: card.cardTypeId,
          metricId: card.metricId,
          description: card.description || '',
          isActive: card.isActive,
          aggregationStrategy: aggregationStrategy || 'average',
          metricColor: card.metricColor || 'text-base-content',
          metricSize: card.metricSize || 'text-lg',
          backgroundColor: card.backgroundColor || 'bg-base-100',
          borderStyle: card.borderStyle || 'solid',
          borderColor: card.borderColor || 'border-base-content',
          showBorder: card.showBorder !== false,
          titleJustify: card.titleJustify || 'text-left',
          descriptionJustify: card.descriptionJustify || 'text-left',
          metricJustify: card.metricJustify || 'text-left',
        });
      } else {
        this.cardForm.reset({
          title: '',
          cardTypeId: 0,
          metricId: 0,
          description: '',
          isActive: true,
          metricColor: 'text-base-content',
          metricSize: 'text-lg',
          backgroundColor: 'bg-base-100',
          borderStyle: 'solid',
          borderColor: 'border-base-content',
          showBorder: true,
          titleJustify: 'text-left',
          descriptionJustify: 'text-left',
          metricJustify: 'text-left',
        });
      }
    });
  }

  protected readonly titleControl = () => this.getFormControl('title');
  protected readonly cardTypeIdControl = () => this.getFormControl('cardTypeId');
  protected readonly metricIdControl = () => this.getFormControl('metricId');
  protected readonly descriptionControl = () => this.getFormControl('description');
  protected readonly isActiveControl = () => this.getFormControl('isActive');
  protected readonly aggregationStrategyControl = () => this.getFormControl('aggregationStrategy');
  protected readonly metricColorControl = () => this.getFormControl('metricColor');
  protected readonly metricSizeControl = () => this.getFormControl('metricSize');
  protected readonly backgroundColorControl = () => this.getFormControl('backgroundColor');
  protected readonly borderStyleControl = () => this.getFormControl('borderStyle');
  protected readonly borderColorControl = () => this.getFormControl('borderColor');
  protected readonly showBorderControl = () => this.getFormControl('showBorder');
  protected readonly titleJustifyControl = () => this.getFormControl('titleJustify');
  protected readonly descriptionJustifyControl = () => this.getFormControl('descriptionJustify');
  protected readonly metricJustifyControl = () => this.getFormControl('metricJustify');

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
    (this.metricIdControl() as FormControl<number>).patchValue(metric.id);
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

  protected onMetricColorSelected(option: StyleOption): void {
    (this.metricColorControl() as FormControl<string>).patchValue(option.value);
  }

  protected onBackgroundColorSelected(option: StyleOption): void {
    (this.backgroundColorControl() as FormControl<string>).patchValue(option.value);
  }

  protected onBorderStyleSelected(option: StyleOption): void {
    (this.borderStyleControl() as FormControl<string>).patchValue(option.value);
  }

  protected onBorderColorSelected(option: StyleOption): void {
    (this.borderColorControl() as FormControl<string>).patchValue(option.value);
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

  protected getMetricColorSwatchClass(metricColorClass: string): string {
    return metricColorClass.replace('text-', 'bg-');
  }

  protected getBorderColorSwatchClass(borderColorClass: string): string {
    return borderColorClass.replace('border-', 'bg-');
  }

  protected togglePreviewTheme(): void {
    this.previewIsDark.update((isDark) => !isDark);
  }

  private getFormControl(name: keyof CardFormModel) {
    return this.cardForm.controls[name];
  }
}
