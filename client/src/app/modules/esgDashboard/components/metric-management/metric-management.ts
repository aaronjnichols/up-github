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
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ColDef } from 'ag-grid-community';
import { Button } from 'app/components/button/button';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { Table } from 'app/components/table/table';
import { DataDashboardService } from 'app/modules/dataDashboards/services/data-dashboard.service';
import {
  CategoryViewModel,
  MetricBindingModel,
  MetricViewModel,
  UnitOfMeasureBindingModel,
  UnitOfMeasureViewModel,
} from '../../../dataDashboards/viewmodels';
import { EsgActionsCellRenderer } from '../actions-cell-renderer';

@Component({
  selector: 'app-esg-metric-management',
  host: {
    class: 'block flex flex-col flex-auto',
  },
  imports: [CommonModule, ReactiveFormsModule, Button, InputText, Modal, Table],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-button text="Add Metric" icon="add" color="Primary" [fab]="true" (click)="openModal()" />
    <div class="flex h-full flex-auto flex-col space-y-4">
      @if (metrics().length > 0) {
        <app-table
          [rowData]="metrics()"
          [columnDefs]="columnDefs()"
          [fullScreen]="true"
          class="flex h-full flex-auto" />
      } @else {
        <div class="alert alert-info">
          <span>No metrics found. Create one to get started.</span>
        </div>
      }
    </div>

    <app-modal [(visible)]="isModalOpen" title="Metric Details" width="Medium">
      <form
        id="metricForm"
        #metricFormRef="ngForm"
        [formGroup]="metricForm"
        class="my-4 flex flex-col space-y-4"
        (ngSubmit)="saveMetric()">
        <div>
          <label for="categoryId" class="label">Category</label>
          <select
            id="categoryId"
            formControlName="categoryId"
            class="select-bordered select w-full"
            required>
            <option value="" disabled>Select a category</option>
            @for (category of categories(); track category.id) {
              <option [value]="category.id">{{ category.name }}</option>
            }
          </select>
        </div>
        <app-input-text
          formControlName="name"
          label="Metric Name"
          placeholder="Enter metric name" />
        <div>
          <label for="dataType" class="label">Data Type</label>
          <select
            id="dataType"
            formControlName="dataType"
            class="select-bordered select w-full"
            (change)="onDataTypeChange()">
            <option value="Numeric">Numeric</option>
            <option value="Text">Text</option>
          </select>
        </div>
        @if (metricForm.get('dataType')?.value === 'Numeric') {
          <div>
            <label for="unitOfMeasureId" class="label"> Unit of Measure </label>
            <div class="flex gap-2">
              <select
                id="unitOfMeasureId"
                formControlName="unitOfMeasureId"
                class="select-bordered select w-full flex-1"
                required>
                <option value="" disabled>Select a unit of measure</option>
                @for (unitOfMeasure of sortedUnitOfMeasures(); track unitOfMeasure.id) {
                  <option [value]="unitOfMeasure.id">{{ unitOfMeasure.name }}</option>
                }
              </select>
              <app-button
                text="New"
                color="Info"
                (click)="openAddUnitOfMeasureModal()"
                title="Add a new unit of measure" />
            </div>
          </div>
        }
      </form>
      <ng-template #footer>
        <div class="flex w-full items-center justify-between">
          <div>
            @if (editingMetric()) {
              <app-button
                text="Delete"
                classes="btn-soft"
                color="Error"
                (click)="deleteMetric(editingMetric()!.id)" />
            }
          </div>
          <div class="flex gap-2">
            <app-button text="Cancel" color="Ghost" (click)="isModalOpen.set(false)" />
            <app-button
              text="Save"
              color="Primary"
              type="submit"
              form="metricForm"
              [disabled]="!metricForm.valid || isSubmitting()"
              [loading]="isSubmitting()" />
          </div>
        </div>
      </ng-template>
    </app-modal>

    <app-modal [(visible)]="isAddUnitOfMeasureModalOpen" title="Add Unit of Measure" width="Medium">
      <form
        id="unitOfMeasureForm"
        #unitOfMeasureFormRef="ngForm"
        [formGroup]="unitOfMeasureForm"
        class="space-y-4"
        (ngSubmit)="saveUnitOfMeasure()">
        <app-input-text
          formControlName="name"
          label="Unit of Measure Name"
          placeholder="e.g., kg, L, kWh" />
      </form>
      <ng-template #footer>
        <div class="flex justify-end gap-2">
          <app-button
            text="Cancel"
            color="Ghost"
            (click)="isAddUnitOfMeasureModalOpen.set(false)" />
          <app-button
            text="Save"
            color="Primary"
            type="submit"
            form="unitOfMeasureForm"
            [disabled]="!unitOfMeasureForm.valid || isAddingUnitOfMeasure()"
            [loading]="isAddingUnitOfMeasure()" />
        </div>
      </ng-template>
    </app-modal>
  `,
})
export class EsgMetricManagementComponent {
  private readonly dataDashboardService = inject(DataDashboardService);
  private readonly fb = inject(FormBuilder);

  readonly metrics = input.required<MetricViewModel[]>();
  readonly categories = input.required<CategoryViewModel[]>();
  /** Unit-of-measure options used when creating or editing metric definitions. */
  readonly unitOfMeasures = input<UnitOfMeasureViewModel[]>([]);
  /** Emitted after metric changes so the parent can reload metrics and related views. */
  readonly refresh = output<void>();

  protected readonly isModalOpen = signal(false);
  protected readonly isSubmitting = signal(false);
  protected readonly editingMetric = signal<MetricViewModel | null>(null);
  protected readonly isAddUnitOfMeasureModalOpen = signal(false);
  protected readonly isAddingUnitOfMeasure = signal(false);

  protected readonly metricForm: FormGroup = this.fb.group({
    categoryId: ['', [Validators.required]],
    name: ['', [Validators.required, Validators.minLength(1)]],
    dataType: ['Numeric', [Validators.required]],
    unitOfMeasureId: ['', [Validators.required]],
  });

  protected readonly unitOfMeasureForm: FormGroup = this.fb.group({
    name: ['', [Validators.required, Validators.minLength(1)]],
  });

  protected readonly categoryOptions = computed(() =>
    this.categories().map((c) => ({ label: c.name, value: c.id })),
  );

  protected readonly sortedUnitOfMeasures = computed(() =>
    [...this.unitOfMeasures()].sort((a, b) => a.name.localeCompare(b.name)),
  );

  protected readonly columnDefs = computed<ColDef<MetricViewModel>[]>(() => {
    const categoryMap = new Map(this.categories().map((c) => [c.id, c.name]));
    const unitOfMeasureMap = new Map(this.unitOfMeasures().map((u) => [u.id, u.name]));
    const getCategoryLabel = (value: number | string | null | undefined) =>
      this.formatLookupLabel(value, categoryMap);
    const getUnitOfMeasureLabel = (value: number | string | null | undefined) =>
      this.formatUnitOfMeasureLabel(value, unitOfMeasureMap);

    return [
      { field: 'name', headerName: 'Name' },
      { field: 'dataType', headerName: 'Data Type', width: 110 },
      {
        field: 'categoryId',
        headerName: 'Category',
        valueFormatter: (params: { value: number | string | null | undefined }) =>
          getCategoryLabel(params.value),
        filterValueGetter: (params: { data: MetricViewModel | undefined }) =>
          (params.data ? categoryMap.get(params.data.categoryId) : undefined) || 'Unknown',
        filterParams: {
          valueFormatter: (params: { value: number | string | null | undefined }) =>
            getCategoryLabel(params.value),
        },
      },
      {
        field: 'unitOfMeasureId',
        headerName: 'Unit of Measure',
        width: 140,
        valueFormatter: (params: { value: number | string | null | undefined }) =>
          getUnitOfMeasureLabel(params.value),
        filterValueGetter: (params: { data: MetricViewModel | undefined }) => {
          if (!params.data || params.data.unitOfMeasureId == null) return '';
          return unitOfMeasureMap.get(params.data.unitOfMeasureId) || 'Unknown';
        },
        filterParams: {
          valueFormatter: (params: { value: number | string | null | undefined }) =>
            getUnitOfMeasureLabel(params.value),
        },
      },
      { field: 'createdBy', headerName: 'Created By', width: 120 },
      {
        field: 'modifiedUtc',
        headerName: 'Modified Date',
        valueFormatter: (params: { value: number }) => new Date(params.value).toLocaleDateString(),
        filterValueGetter: (params: { data: MetricViewModel | undefined }) =>
          params.data ? new Date(params.data.modifiedUtc).toLocaleDateString() : 'Unknown',
        width: 120,
      },
      { field: 'modifiedBy', headerName: 'Modified By', width: 120 },
      {
        headerName: '',
        width: 80,
        cellRenderer: EsgActionsCellRenderer,
        cellRendererParams: {
          onEdit: (data: MetricViewModel) => this.openModal(data),
        },
        cellStyle: {
          display: 'flex',
          justifyContent: 'center',
          alignItems: 'center',
        },
      },
    ];
  });

  protected openModal(metric?: MetricViewModel): void {
    if (metric) {
      this.editingMetric.set(metric);
      this.metricForm.patchValue({
        categoryId: metric.categoryId,
        name: metric.name,
        dataType: metric.dataType,
        unitOfMeasureId: metric.unitOfMeasureId ?? '',
      });
      if (metric.dataType === 'Text') {
        this.metricForm.get('unitOfMeasureId')?.clearValidators();
        this.metricForm.get('unitOfMeasureId')?.updateValueAndValidity();
      } else {
        this.metricForm.get('unitOfMeasureId')?.setValidators([Validators.required]);
        this.metricForm.get('unitOfMeasureId')?.updateValueAndValidity();
      }
    } else {
      this.editingMetric.set(null);
      this.metricForm.reset({ dataType: 'Numeric' });
      this.metricForm.get('unitOfMeasureId')?.setValidators([Validators.required]);
      this.metricForm.get('unitOfMeasureId')?.updateValueAndValidity();
    }
    this.isModalOpen.set(true);
  }

  protected onDataTypeChange(): void {
    const dataType = this.metricForm.get('dataType')?.value;
    const uomControl = this.metricForm.get('unitOfMeasureId');
    if (dataType === 'Text') {
      uomControl?.setValue('');
      uomControl?.clearValidators();
    } else {
      uomControl?.setValidators([Validators.required]);
    }
    uomControl?.updateValueAndValidity();
  }

  protected saveMetric(): void {
    if (!this.metricForm.valid) {
      return;
    }

    this.isSubmitting.set(true);
    const formValue = this.metricForm.value;
    const isText = formValue.dataType === 'Text';
    const bindingModel: MetricBindingModel = {
      ...formValue,
      categoryId: Number(formValue.categoryId),
      unitOfMeasureId: isText ? null : Number(formValue.unitOfMeasureId),
    };
    const request = this.editingMetric()
      ? this.dataDashboardService.updateMetric(this.editingMetric()!.id, bindingModel)
      : this.dataDashboardService.addMetric(bindingModel);

    request.subscribe({
      next: () => {
        this.isSubmitting.set(false);
        this.isModalOpen.set(false);
        this.refresh.emit();
      },
      error: (error) => {
        this.isSubmitting.set(false);
        console.error('Failed to save metric', error);
      },
    });
  }

  protected deleteMetric(id: number): void {
    if (!confirm('Are you sure you want to delete this metric?')) {
      return;
    }

    this.dataDashboardService.removeMetric(id).subscribe({
      next: () => {
        this.isModalOpen.set(false);
        this.refresh.emit();
      },
      error: (error) => console.error('Failed to delete metric', error),
    });
  }

  protected openAddUnitOfMeasureModal(): void {
    this.unitOfMeasureForm.reset();
    this.isAddUnitOfMeasureModalOpen.set(true);
  }

  protected saveUnitOfMeasure(): void {
    if (!this.unitOfMeasureForm.valid) {
      return;
    }

    this.isAddingUnitOfMeasure.set(true);
    const bindingModel: UnitOfMeasureBindingModel = this.unitOfMeasureForm.value;
    this.dataDashboardService.addUnitOfMeasure(bindingModel).subscribe({
      next: () => {
        this.isAddingUnitOfMeasure.set(false);
        this.isAddUnitOfMeasureModalOpen.set(false);
        this.unitOfMeasureForm.reset();
        this.refresh.emit();
      },
      error: (error) => {
        this.isAddingUnitOfMeasure.set(false);
        console.error('Failed to save unit of measure', error);
      },
    });
  }

  private formatLookupLabel(
    value: number | string | null | undefined,
    lookupMap: ReadonlyMap<number, string>,
  ): string {
    if (typeof value === 'string') {
      return value.trim() ? value : 'Unknown';
    }
    if (typeof value !== 'number') {
      return 'Unknown';
    }
    return lookupMap.get(value) || 'Unknown';
  }

  private formatUnitOfMeasureLabel(
    value: number | string | null | undefined,
    unitOfMeasureMap: ReadonlyMap<number, string>,
  ): string {
    if (value == null || value === '') {
      return '';
    }
    if (typeof value === 'string') {
      return value;
    }
    return unitOfMeasureMap.get(value) || 'Unknown';
  }
}
