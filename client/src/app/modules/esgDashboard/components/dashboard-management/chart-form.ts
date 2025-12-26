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
} from '../../../dataDashboards/viewmodels';
import { ChartPreviewComponent } from '../chart-preview/chart-preview';

type ChartFormModel = {
  title: FormControl<string>;
  chartTypeId: FormControl<number>;
  description: FormControl<string>;
  isActive: FormControl<boolean>;
  refreshIntervalSeconds: FormControl<number>;
};

export type ChartFormValue = Omit<ChartBindingModel, 'dashboardId' | 'displayOrder'>;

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
        <div class="my-4" [class]="isEditing() ? 'grid grid-cols-2 gap-6' : ''">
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

            <div class="form-control">
              <label class="label cursor-pointer">
                <span class="label-text">Is Visible</span>
                <input
                  type="checkbox"
                  [formControl]="isActiveControl()"
                  class="checkbox checkbox-primary" />
              </label>
            </div>

            <div class="mt-6 flex justify-end gap-2">
              <app-button text="Cancel" color="Secondary" type="button" (click)="onCancel()" />
              <app-button
                text="Save"
                color="Primary"
                type="submit"
                [disabled]="chartForm.invalid" />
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
                [dataPoints]="dataPoints()" />
            </div>
          }
        </div>
      }
    </app-modal>
  `,
})
export class ChartFormComponent {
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

  /** Emitted when Save is clicked with the chart form value */
  readonly save = output<ChartFormValue>();
  /** Emitted when the dialog should close */
  readonly closeDialog = output<void>();

  protected readonly chartForm = this.fb.group<ChartFormModel>({
    title: this.fb.control('', Validators.required),
    chartTypeId: this.fb.control(0, Validators.required),
    description: this.fb.control(''),
    isActive: this.fb.control(true),
    refreshIntervalSeconds: this.fb.control(0, Validators.min(0)),
  });

  protected readonly selectedChartTypeComputed = computed(() => {
    const chartTypeId = this.chartTypeIdControl()?.value;
    if (!chartTypeId) return null;
    return this.chartTypes().find((ct) => ct.id === chartTypeId) || null;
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

  protected readonly filterChartTypes = (type: ChartTypeViewModel, filterText: string): boolean => {
    return type.name.toLowerCase().includes(filterText.toLowerCase());
  };

  protected readonly trackChartType = (index: number, item: ChartTypeViewModel): number => {
    return item.id;
  };

  protected onChartTypeSelected(chartType: ChartTypeViewModel): void {
    (this.chartTypeIdControl() as FormControl<number>).patchValue(chartType.id);
  }

  protected onSubmit(): void {
    if (this.chartForm.invalid) return;
    this.save.emit(this.chartForm.getRawValue());
  }

  protected onCancel(): void {
    this.closeDialog.emit();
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
    });
    return this.chartForm;
  }

  private createFormWithData(chart: ChartViewModel) {
    this.chartForm.patchValue({
      title: chart.title,
      chartTypeId: chart.chartTypeId,
      description: chart.description || '',
      isActive: chart.isActive,
      refreshIntervalSeconds: chart.refreshIntervalSeconds,
    });
    return this.chartForm;
  }

  private getFormControl(name: keyof ChartFormModel) {
    return this.chartForm.controls[name];
  }
}
