import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { FormControl, NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { Modal } from 'app/components/modal/modal';
import { TiptapUtils } from 'app/components/rich-text-editor/tiptap-utils';
import {
  ChartMetricBindingModel,
  ChartMetricViewModel,
  ChartViewModel,
  MetricViewModel,
} from '../../../dataDashboards/viewmodels';
import { ColorPickerOption } from './color-options';
import { ColorPickerComponent } from './color-picker';

export type ChartMetricFormValue = Omit<ChartMetricBindingModel, 'chartId'>;

const COLORS: ColorPickerOption[] = [
  { label: 'Primary', value: 'var(--color-primary)', swatchClass: 'bg-primary' },
  { label: 'Secondary', value: 'var(--color-secondary)', swatchClass: 'bg-secondary' },
  { label: 'Accent', value: 'var(--color-accent)', swatchClass: 'bg-accent' },
  { label: 'Neutral', value: 'var(--color-neutral)', swatchClass: 'bg-neutral' },
  { label: 'Info', value: 'var(--color-info)', swatchClass: 'bg-info' },
  { label: 'Success', value: 'var(--color-success)', swatchClass: 'bg-success' },
  { label: 'Warning', value: 'var(--color-warning)', swatchClass: 'bg-warning' },
  { label: 'Error', value: 'var(--color-error)', swatchClass: 'bg-error' },
  { label: 'Atwell Red', value: '#ae132a', swatchClass: 'bg-[#ae132a]' },
  { label: 'Atwell Blue', value: '#1c2b39', swatchClass: 'bg-[#1c2b39]' },
  { label: 'Atwell Dark Blue', value: '#475d76', swatchClass: 'bg-[#475d76]' },
  { label: 'Atwell Light Blue', value: '#6e80a9', swatchClass: 'bg-[#6e80a9]' },
  { label: 'Atwell Gray', value: '#72808a', swatchClass: 'bg-[#72808a]' },
  { label: 'Atwell Yellow', value: '#e1b74c', swatchClass: 'bg-[#e1b74c]' },
];

@Component({
  selector: 'app-chart-metrics',
  imports: [CommonModule, ReactiveFormsModule, Button, Modal, Icon, ColorPickerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-modal
      [visible]="isOpen()"
      (visibleChange)="closeDialog.emit()"
      title="Chart Metrics: {{ formatTitle(chart()?.title) }}"
      width="Large">
      <div class="space-y-4">
        <div class="mb-4 flex justify-end">
          <app-button text="New Metric" color="Primary" (click)="openNew()" />
        </div>

        @if (metrics().length === 0) {
          <div class="py-8 text-center text-base-content/50">
            <p>No metrics associated with this chart.</p>
          </div>
        } @else {
          <div class="overflow-x-auto">
            <table class="table w-full">
              <thead>
                <tr>
                  <th class="w-8"></th>
                  <th>Metric</th>
                  <th>Type</th>
                  <th>Axis</th>
                  <th>Color</th>
                  <th>Visible by Default</th>
                  <th class="w-16"></th>
                </tr>
              </thead>
              <tbody>
                @for (chartMetric of sortedMetrics(); track chartMetric.id; let idx = $index) {
                  <tr [class.opacity-50]="draggedOverIndex() === idx" class="transition-opacity">
                    <td
                      class="cursor-grab text-center active:cursor-grabbing"
                      draggable="true"
                      (dragstart)="onDragStart($event, idx)"
                      (dragover)="onDragOver($event, idx)"
                      (dragleave)="onDragLeave()"
                      (drop)="onDrop($event, idx)">
                      <app-icon iconCode="drag_indicator" />
                    </td>
                    <td>{{ getMetricName()(chartMetric.metricId) }}</td>
                    <td>
                      @if (chartMetric.chartType && chartMetric.chartType !== 'null') {
                        <span class="badge badge-ghost badge-sm capitalize">{{
                          chartMetric.chartType
                        }}</span>
                      } @else {
                        <span class="text-xs text-base-content/50">Auto</span>
                      }
                    </td>
                    <td>
                      @if (chartMetric.yAxisId === 'right') {
                        <span class="badge badge-sm badge-secondary">Right</span>
                      } @else {
                        <span class="badge badge-ghost badge-sm">Left</span>
                      }
                    </td>
                    <td>
                      @if (chartMetric.color) {
                        <div
                          class="h-6 w-6 rounded-full border border-base-content/20"
                          [style.background-color]="chartMetric.color"></div>
                      } @else {
                        <span class="text-xs text-base-content/50">Auto</span>
                      }
                    </td>
                    <td>
                      <input
                        type="checkbox"
                        [checked]="chartMetric.isVisibleByDefault"
                        disabled
                        class="checkbox checkbox-sm" />
                    </td>
                    <td class="text-center">
                      <app-button
                        text=""
                        title="Edit"
                        icon="edit"
                        classes="btn-soft"
                        color="Secondary"
                        shape="Square"
                        size="Small"
                        (click)="openEdit(chartMetric)" />
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }

        <ng-template #footer>
          <div class="mt-4 flex w-full justify-end">
            <app-button text="Close" color="Secondary" (click)="closeDialog.emit()" />
          </div>
        </ng-template>
      </div>
    </app-modal>

    <app-modal
      [visible]="isFormOpen()"
      (visibleChange)="closeForm()"
      [title]="editingId() ? 'Edit Metric' : 'Add Metric'"
      width="Medium">
      <div class="flex flex-col gap-4">
        <div class="form-control w-full">
          <div class="label"><span class="label-text">Metric</span></div>
          <select [formControl]="metricIdControl" class="select-bordered select w-full">
            <option value="">Select metric</option>
            @for (metric of filteredMetrics(); track metric.id) {
              <option [value]="metric.id">{{ metric.name }}</option>
            }
          </select>
        </div>

        <div class="grid grid-cols-2 gap-4">
          <div class="form-control w-full">
            <div class="label"><span class="label-text">Chart Type</span></div>
            <select [formControl]="chartTypeControl" class="select-bordered select w-full">
              <option [value]="null">Auto (Default)</option>
              <option value="bar">Bar</option>
              <option value="line">Line</option>
              <option value="scatter">Scatter</option>
            </select>
          </div>

          <div class="form-control w-full">
            <div class="label"><span class="label-text">Y-Axis</span></div>
            <select [formControl]="yAxisIdControl" class="select-bordered select w-full">
              <option value="left">Left (Default)</option>
              <option value="right">Right</option>
            </select>
          </div>
        </div>

        <div class="form-control">
          <label class="label cursor-pointer justify-start gap-4">
            <span class="label-text">Visible by Default</span>
            <input
              type="checkbox"
              [formControl]="visibleByDefaultControl"
              class="checkbox checkbox-primary" />
          </label>
        </div>

        <div class="form-control w-full">
          <div class="label"><span class="label-text">Color</span></div>
          <app-color-picker
            [options]="colors"
            [value]="colorControl.value"
            (valueChange)="onColorSelected($event || '')" />
        </div>

        <ng-template #footer>
          <div class="mt-4 flex w-full items-center justify-between">
            <div>
              @if (editingId()) {
                <app-button
                  text="Delete"
                  classes="btn-soft"
                  color="Error"
                  (click)="onDeleteClick()" />
              }
            </div>
            <div class="flex gap-2">
              <app-button text="Cancel" color="Ghost" (click)="closeForm()" />
              <app-button
                [text]="editingId() ? 'Save' : 'Add'"
                color="Primary"
                (click)="onSave()" />
            </div>
          </div>
        </ng-template>
      </div>
    </app-modal>
  `,
})
export class ChartMetricsComponent {
  private readonly fb = inject(NonNullableFormBuilder);

  readonly isOpen = input.required<boolean>();
  /** Chart being managed */
  readonly chart = input<ChartViewModel | null>(null);
  /** Metrics associated with this chart */
  readonly metrics = input<ChartMetricViewModel[]>([]);
  /** Available metrics to add */
  readonly availableMetrics = input<MetricViewModel[]>([]);
  /** Function to get metric name from ID */
  readonly getMetricName = input.required<(id: number) => string>();

  /** Emitted when a metric should be added */
  readonly addMetric = output<ChartMetricFormValue>();
  /** Emitted when a metric should be updated */
  readonly updateMetric = output<{ id: number; value: ChartMetricFormValue }>();
  /** Emitted when metrics should be reordered */
  readonly reorderMetrics = output<{ metrics: ChartMetricViewModel[] }>();
  /** Emitted when a metric should be deleted with metric ID */
  readonly deleteMetric = output<number>();
  /** Emitted when dialog should close */
  readonly closeDialog = output<void>();

  protected readonly isFormOpen = signal(false);
  protected readonly editingId = signal<number | null>(null);
  private readonly draggedIndex = signal<number | null>(null);
  protected readonly draggedOverIndex = signal<number | null>(null);

  protected readonly metricIdControl = new FormControl<number | string>('', {
    nonNullable: true,
  });
  protected readonly visibleByDefaultControl = new FormControl<boolean>(true, {
    nonNullable: true,
  });
  protected readonly colorControl = new FormControl<string>('', {
    nonNullable: true,
  });
  protected readonly chartTypeControl = new FormControl<string | null>(null);
  protected readonly yAxisIdControl = new FormControl<string>('left', { nonNullable: true });

  protected readonly colors = COLORS;

  protected readonly sortedMetrics = computed(() =>
    [...this.metrics()].sort((a, b) => a.displayOrder - b.displayOrder),
  );

  protected readonly filteredMetrics = computed(() => {
    const allMetrics = this.availableMetrics();
    const existingChartMetrics = this.metrics();
    const usedMetricIds = new Set(existingChartMetrics.map((m) => m.metricId));
    const editingId = this.editingId();

    // If editing, find the metricId currently associated with this chartMetric
    // so we can allow it in the list (so it shows as selected)
    let currentMetricId: number | null = null;
    if (editingId) {
      const charMetric = existingChartMetrics.find((cm) => cm.id === editingId);
      if (charMetric) {
        currentMetricId = charMetric.metricId;
      }
    }

    return allMetrics.filter(
      (m) =>
        m.dataType === 'Numeric' &&
        (!usedMetricIds.has(m.id) || (currentMetricId !== null && m.id === currentMetricId)),
    );
  });

  protected onColorSelected(color: string): void {
    if (this.colorControl.value === color) {
      this.colorControl.setValue('');
    } else {
      this.colorControl.setValue(color);
    }
  }

  protected openNew(): void {
    this.editingId.set(null);
    this.metricIdControl.reset('');
    this.metricIdControl.enable();
    this.visibleByDefaultControl.reset(true);
    this.colorControl.reset('');
    this.chartTypeControl.reset(null);
    this.yAxisIdControl.reset('left');
    this.isFormOpen.set(true);
  }

  protected openEdit(metric: ChartMetricViewModel): void {
    this.editingId.set(metric.id);
    this.metricIdControl.setValue(metric.metricId);
    this.metricIdControl.enable();
    this.visibleByDefaultControl.setValue(metric.isVisibleByDefault);
    this.colorControl.setValue(metric.color || '');
    this.chartTypeControl.setValue(
      metric.chartType === 'null' ? null : (metric.chartType as string),
    );
    this.yAxisIdControl.setValue(metric.yAxisId || 'left');
    this.isFormOpen.set(true);
  }

  protected closeForm(): void {
    this.isFormOpen.set(false);
    this.editingId.set(null);
  }

  protected onDeleteClick(): void {
    const id = this.editingId();
    if (id && confirm('Are you sure you want to delete this metric?')) {
      this.deleteMetric.emit(id);
      this.closeForm();
    }
  }

  protected onSave(): void {
    const metricId = this.metricIdControl.value;
    if (!metricId) return;

    const formValue: ChartMetricFormValue = {
      metricId: Number(metricId),
      displayOrder: 0,
      isVisibleByDefault: this.visibleByDefaultControl.value,
      color: this.colorControl.value || null,
      chartType:
        this.chartTypeControl.value === 'null' ? null : this.chartTypeControl.value || null,
      yAxisId: this.yAxisIdControl.value || null,
    };

    if (this.editingId()) {
      this.updateMetric.emit({ id: this.editingId()!, value: formValue });
    } else {
      this.addMetric.emit(formValue);
    }

    this.closeForm();
  }

  protected onDragStart(event: DragEvent, index: number): void {
    this.draggedIndex.set(index);
    if (event.dataTransfer) {
      event.dataTransfer.effectAllowed = 'move';
    }
  }

  protected onDragOver(event: DragEvent, index: number): void {
    event.preventDefault();
    if (event.dataTransfer) {
      event.dataTransfer.dropEffect = 'move';
    }
    this.draggedOverIndex.set(index);
  }

  protected onDragLeave(): void {
    this.draggedOverIndex.set(null);
  }

  protected onDrop(event: DragEvent, dropIndex: number): void {
    event.preventDefault();
    this.draggedOverIndex.set(null);

    const dragIndex = this.draggedIndex();
    if (dragIndex === null || dragIndex === dropIndex) {
      return;
    }

    const sorted = this.sortedMetrics();
    const reorderedMetrics = [...sorted];
    const [draggedMetric] = reorderedMetrics.splice(dragIndex, 1);
    reorderedMetrics.splice(dropIndex, 0, draggedMetric);

    const metricsWithUpdatedOrder = reorderedMetrics.map((metric, idx) => ({
      ...metric,
      displayOrder: idx,
    }));

    this.reorderMetrics.emit({ metrics: metricsWithUpdatedOrder });
    this.draggedIndex.set(null);
  }

  protected formatTitle(title: string | null | undefined): string {
    return TiptapUtils.getPlainText(title);
  }
}
