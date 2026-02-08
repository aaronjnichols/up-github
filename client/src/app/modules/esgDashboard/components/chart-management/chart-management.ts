import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { Icon } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { DataDashboardService } from 'app/modules/dataDashboards/services/data-dashboard.service';
import {
  ChartBindingModel,
  ChartMetricBindingModel,
  ChartMetricViewModel,
  ChartTypeViewModel,
  ChartViewModel,
  MetricViewModel,
} from '../../../dataDashboards/viewmodels';
import {
  ChartMetricsComponent,
  type ChartMetricFormValue,
} from '../dashboard-management/chart-metrics';

@Component({
  selector: 'app-esg-chart-management',
  imports: [
    Button,
    Card,
    CommonModule,
    ChartMetricsComponent,
    FormsModule,
    Icon,
    InputText,
    Modal,
    ReactiveFormsModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6">
      <app-card>
        <div class="mb-4 flex items-center justify-between">
          <h3 class="text-xl font-semibold">Charts for Dashboard: {{ dashboardName() }}</h3>
          <app-button text="Add Chart" color="Primary" (click)="openAddChartDialog()" />
        </div>

        <div class="overflow-x-auto">
          <table class="table w-full">
            <thead>
              <tr>
                <th>Title</th>
                <th>Type</th>
                <th>Active</th>
                <th class="w-24"></th>
              </tr>
            </thead>
            <tbody>
              @for (chart of charts(); track chart.id) {
                <tr>
                  <td>{{ chart.title }}</td>
                  <td>{{ getChartTypeName(chart.chartTypeId) }}</td>
                  <td>
                    <input
                      type="checkbox"
                      [checked]="chart.isActive"
                      disabled
                      class="checkbox checkbox-sm" />
                  </td>
                  <td class="flex items-center gap-1">
                    <app-button
                      text=""
                      title="Edit"
                      icon="edit"
                      classes="btn-soft"
                      color="Secondary"
                      shape="Square"
                      size="Small"
                      (click)="openEditChartDialog(chart)" />
                    <app-button
                      text=""
                      title="Metrics"
                      icon="analytics"
                      classes="btn-soft"
                      color="Info"
                      shape="Square"
                      size="Small"
                      (click)="openMetricsDialog(chart)" />
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </app-card>

      <app-modal
        [(visible)]="isChartDialogOpen"
        title="{{ isEditingChart() ? 'Edit' : 'Add' }} Chart"
        width="Medium">
        <form id="chartForm" [formGroup]="chartForm" (ngSubmit)="saveChart()" class="space-y-4">
          <app-input-text formControlName="title" label="Title" placeholder="Chart title" />

          <div>
            <label for="chartTypeId" class="mb-2 block text-sm font-medium">Chart Type</label>
            <select
              id="chartTypeId"
              formControlName="chartTypeId"
              class="select-bordered select w-full"
              required>
              <option value="" disabled>Select chart type</option>
              @for (chartType of chartTypes(); track chartType.id) {
                <option [value]="chartType.id">{{ chartType.name }}</option>
              }
            </select>
            @if (chartForm.get('chartTypeId')?.value) {
              @for (type of chartTypes(); track type.id) {
                @if (
                  type.id.toString() === chartForm.get('chartTypeId')?.value &&
                  type.code === 'mixed'
                ) {
                  <div class="mt-2 alert py-2 text-sm alert-info">
                    <app-icon iconCode="info" class="shrink-0 text-[24px]" />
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
            formControlName="description"
            label="Description"
            placeholder="Chart description" />

          <app-input-text
            formControlName="displayOrder"
            label="Display Order"
            type="number"
            placeholder="Display order" />

          <div class="form-control">
            <label class="label cursor-pointer">
              <span class="label-text">Is Active</span>
              <input type="checkbox" formControlName="isActive" class="checkbox checkbox-primary" />
            </label>
          </div>
        </form>

        <ng-template #footer>
          <div class="flex w-full items-center justify-between">
            <div>
              @if (isEditingChart()) {
                <app-button
                  text="Delete"
                  classes="btn-soft"
                  color="Error"
                  (click)="onDeleteChartClick()" />
              }
            </div>
            <div class="flex gap-2">
              <app-button text="Cancel" color="Ghost" (click)="closeChartDialog()" />
              <app-button
                text="Save"
                color="Primary"
                type="submit"
                form="chartForm"
                [disabled]="chartForm.invalid" />
            </div>
          </div>
        </ng-template>
      </app-modal>

      <app-chart-metrics
        [isOpen]="isMetricsDialogOpen()"
        [chart]="currentChart()"
        [metrics]="chartMetrics()"
        [availableMetrics]="availableMetrics()"
        [getMetricName]="getMetricName"
        (addMetric)="addChartMetric($event)"
        (updateMetric)="updateChartMetric($event)"
        (deleteMetric)="deleteChartMetric($event)"
        (closeDialog)="closeMetricsDialog()" />
    </div>
  `,
})
export class EsgChartManagementComponent {
  private readonly fb = inject(FormBuilder);
  private readonly dataDashboardService = inject(DataDashboardService);

  /** Identifier of the dashboard whose charts are being managed. */
  readonly dashboardId = input<number | null>(null);
  /** Display name of the active dashboard shown in the header. */
  readonly dashboardName = input('');
  /** Existing charts configured for the active dashboard. */
  readonly charts = input<ChartViewModel[]>([]);
  /** Metrics available to bind when configuring chart series. */
  readonly availableMetrics = input<MetricViewModel[]>([]);
  /** Emitted after chart or chart-metric changes so the parent can refresh dashboard data. */
  readonly refresh = output<void>();

  protected readonly isChartDialogOpen = signal(false);
  protected readonly isMetricsDialogOpen = signal(false);
  protected readonly isEditingChart = signal(false);
  protected readonly currentChart = signal<ChartViewModel | null>(null);
  protected readonly chartTypes = signal<ChartTypeViewModel[]>([]);
  protected readonly chartMetrics = signal<ChartMetricViewModel[]>([]);

  protected readonly chartForm = this.fb.group({
    title: ['', Validators.required],
    chartTypeId: ['', Validators.required],
    description: [''],
    displayOrder: [0, Validators.min(0)],
    isActive: [true],
    gaugeMin: [0],
    gaugeMax: [100],
  });

  constructor() {
    if (this.dashboardId()) {
      this.loadChartTypes();
    }
  }

  protected loadChartTypes(): void {
    this.dataDashboardService.getChartTypes().subscribe({
      next: (chartTypes) => this.chartTypes.set(chartTypes || []),
      error: (error) => console.error('Failed to load chart types', error),
    });
  }

  protected getChartTypeName(chartTypeId: number): string {
    const chartType = this.chartTypes().find((ct) => ct.id === chartTypeId);
    return chartType ? chartType.name : 'Unknown';
  }

  protected getMetricName = (metricId: number): string => {
    const metric = this.availableMetrics().find((m) => m.id === metricId);
    return metric ? metric.name : 'Unknown';
  };

  protected openAddChartDialog(): void {
    this.isEditingChart.set(false);
    this.currentChart.set(null);
    this.chartForm.reset({
      title: '',
      chartTypeId: '',
      description: '',
      displayOrder: 0,
      isActive: true,
    });
    this.isChartDialogOpen.set(true);
  }

  protected openEditChartDialog(chart: ChartViewModel): void {
    this.isEditingChart.set(true);
    this.currentChart.set(chart);
    this.chartForm.patchValue({
      title: chart.title,
      chartTypeId: chart.chartTypeId.toString(),
      description: chart.description || '',
      displayOrder: chart.displayOrder,
      isActive: chart.isActive,
    });
    this.isChartDialogOpen.set(true);
  }

  protected closeChartDialog(): void {
    this.isChartDialogOpen.set(false);
  }

  protected onDeleteChartClick(): void {
    const chart = this.currentChart();
    if (chart && confirm('Are you sure you want to delete this chart?')) {
      this.deleteChart(chart.id);
      this.isChartDialogOpen.set(false);
    }
  }

  protected saveChart(): void {
    if (this.chartForm.invalid || !this.dashboardId()) return;

    const formValue = this.chartForm.value;
    let configurationJson: string | null = null;
    if (Number(formValue.chartTypeId) === this.getChartTypeIdByCode('gauge')) {
      configurationJson = JSON.stringify({
        min: Number(formValue.gaugeMin) || 0,
        max: Number(formValue.gaugeMax) || 100,
      });
    }

    const chartData: ChartBindingModel = {
      dashboardId: this.dashboardId()!,
      chartTypeId: Number(formValue.chartTypeId),
      sectionId: null,
      title: formValue.title || '',
      description: formValue.description || null,
      displayOrder: Number(formValue.displayOrder) || 0,
      isActive: Boolean(formValue.isActive),
      refreshIntervalSeconds: 0,
      columnSpan: 1,
      columnOffset: 0,
      configurationJson: configurationJson,
      content: null,
    };

    if (this.isEditingChart() && this.currentChart()) {
      this.dataDashboardService.updateChart(this.currentChart()!.id, chartData).subscribe({
        next: () => {
          this.refresh.emit();
          this.closeChartDialog();
        },
        error: (error) => console.error('Failed to save chart', error),
      });
    } else {
      this.dataDashboardService.addChart(chartData).subscribe({
        next: () => {
          this.refresh.emit();
          this.closeChartDialog();
        },
        error: (error) => console.error('Failed to save chart', error),
      });
    }
  }

  protected deleteChart(id: number): void {
    if (!confirm('Are you sure you want to delete this chart?')) {
      return;
    }

    this.dataDashboardService.removeChart(id).subscribe({
      next: () => this.refresh.emit(),
      error: (error) => console.error('Failed to delete chart', error),
    });
  }

  protected openMetricsDialog(chart: ChartViewModel): void {
    this.currentChart.set(chart);
    this.dataDashboardService.getChartMetrics(chart.id).subscribe({
      next: (metrics) => {
        this.chartMetrics.set(metrics || []);
        this.isMetricsDialogOpen.set(true);
      },
      error: (error) => console.error('Failed to load chart metrics', error),
    });
  }

  protected closeMetricsDialog(): void {
    this.isMetricsDialogOpen.set(false);
    this.currentChart.set(null);
  }

  protected addChartMetric(metricData: ChartMetricFormValue): void {
    const chart = this.currentChart();
    if (!chart) return;

    const chartMetricData: ChartMetricBindingModel = {
      chartId: chart.id,
      metricId: metricData.metricId,
      displayOrder: metricData.displayOrder,
      isVisibleByDefault: metricData.isVisibleByDefault,
      color: metricData.color,
      chartType: metricData.chartType,
      yAxisId: metricData.yAxisId,
    };

    this.dataDashboardService.addChartMetric(chartMetricData).subscribe({
      next: () => {
        // Refresh metrics for current chart
        this.dataDashboardService.getChartMetrics(chart.id).subscribe({
          next: (metrics) => this.chartMetrics.set(metrics || []),
          error: (error) => console.error('Failed to load chart metrics', error),
        });
      },
      error: (error) => console.error('Failed to add chart metric', error),
    });
  }

  protected updateChartMetric(event: { id: number; value: ChartMetricFormValue }): void {
    const chart = this.currentChart();
    if (!chart) return;

    const chartMetricData: ChartMetricBindingModel = {
      chartId: chart.id,
      metricId: event.value.metricId,
      displayOrder: event.value.displayOrder,
      isVisibleByDefault: event.value.isVisibleByDefault,
      color: event.value.color,
      chartType: event.value.chartType,
      yAxisId: event.value.yAxisId,
    };

    this.dataDashboardService.updateChartMetric(event.id, chartMetricData).subscribe({
      next: () => {
        // Refresh metrics for current chart
        this.dataDashboardService.getChartMetrics(chart.id).subscribe({
          next: (metrics) => this.chartMetrics.set(metrics || []),
          error: (error) => console.error('Failed to update chart metric', error),
        });
      },
      error: (error) => console.error('Failed to update chart metric', error),
    });
  }

  protected deleteChartMetric(id: number): void {
    if (!confirm('Are you sure you want to delete this chart metric?')) {
      return;
    }

    this.dataDashboardService.removeChartMetric(id).subscribe({
      next: () => {
        const chart = this.currentChart();
        if (chart) {
          this.dataDashboardService.getChartMetrics(chart.id).subscribe({
            next: (metrics) => this.chartMetrics.set(metrics || []),
            error: (error) => console.error('Failed to load chart metrics', error),
          });
        }
      },
      error: (error) => console.error('Failed to delete chart metric', error),
    });
  }

  private getChartTypeIdByCode(code: string): number {
    const chartType = this.chartTypes().find((ct) => ct.code === code);
    return chartType?.id || 0;
  }
}
