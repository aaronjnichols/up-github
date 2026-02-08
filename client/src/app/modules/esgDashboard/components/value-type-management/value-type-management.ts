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
import { ValueTypeBindingModel, ValueTypeViewModel } from '../../../dataDashboards/viewmodels';
import { EsgActionsCellRenderer } from '../actions-cell-renderer';

@Component({
  selector: 'app-esg-value-type-management',
  host: {
    class: 'block flex flex-col flex-auto',
  },
  imports: [CommonModule, ReactiveFormsModule, Button, InputText, Modal, Table],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="flex h-full flex-auto flex-col space-y-4">
      <div class="flex items-center justify-between">
        <h2 class="text-2xl font-semibold">Value Types</h2>
        <app-button text="Add Value Type" icon="add" color="Primary" (click)="openModal()" />
      </div>

      <div class="alert alert-info">
        <span>Value Types define the different types of values that can be recorded</span>
      </div>

      @if (valueTypes().length > 0) {
        <app-table
          [rowData]="valueTypes()"
          [columnDefs]="columnDefs()"
          [fullScreen]="true"
          class="flex h-full flex-auto" />
      } @else {
        <div class="alert alert-info">
          <span>No value types found. Create one to get started.</span>
        </div>
      }
    </div>

    <app-modal [(visible)]="isModalOpen" title="Value Type Details" width="Medium">
      <form [formGroup]="valueTypeForm" class="space-y-4">
        <app-input-text
          formControlName="typeCode"
          label="Type Code"
          placeholder="e.g., ACT, TGT, FCST" />
        <app-input-text
          formControlName="typeName"
          label="Type Name"
          placeholder="e.g., Actual, Target, Forecast" />
      </form>
      <ng-template #footer>
        <div class="flex w-full items-center justify-between">
          <div>
            @if (editingValueType()) {
              <app-button
                text="Delete"
                classes="btn-soft"
                color="Error"
                (click)="deleteValueType(editingValueType()!.id)" />
            }
          </div>
          <div class="flex gap-2">
            <app-button text="Cancel" color="Ghost" (click)="isModalOpen.set(false)" />
            <app-button
              text="Save"
              color="Primary"
              [disabled]="!valueTypeForm.valid || isSubmitting()"
              [loading]="isSubmitting()"
              (click)="saveValueType()" />
          </div>
        </div>
      </ng-template>
    </app-modal>
  `,
})
export class EsgValueTypeManagementComponent {
  private readonly dataDashboardService = inject(DataDashboardService);
  private readonly fb = inject(FormBuilder);

  readonly valueTypes = input.required<ValueTypeViewModel[]>();
  /** Emitted after value type changes so the parent can refresh lookup data. */
  readonly refresh = output<void>();

  protected readonly isModalOpen = signal(false);
  protected readonly isSubmitting = signal(false);
  protected readonly editingValueType = signal<ValueTypeViewModel | null>(null);

  protected readonly valueTypeForm: FormGroup = this.fb.group({
    typeCode: ['', [Validators.required, Validators.minLength(1)]],
    typeName: ['', [Validators.required, Validators.minLength(1)]],
  });

  protected readonly columnDefs = computed<ColDef<ValueTypeViewModel>[]>(() => [
    { field: 'typeCode', headerName: 'Code' },
    { field: 'typeName', headerName: 'Name' },
    { field: 'createdBy', headerName: 'Created By', width: 120 },
    {
      field: 'modifiedUtc',
      headerName: 'Modified Date',
      valueFormatter: (params: { value: number }) => new Date(params.value).toLocaleDateString(),
      filterValueGetter: (params: { data: ValueTypeViewModel | undefined }) =>
        params.data ? new Date(params.data.modifiedUtc).toLocaleDateString() : 'Unknown',
      width: 120,
    },
    { field: 'modifiedBy', headerName: 'Modified By', width: 120 },
    {
      headerName: '',
      width: 80,
      cellRenderer: EsgActionsCellRenderer,
      cellRendererParams: {
        onEdit: (data: ValueTypeViewModel) => this.openModal(data),
      },
      cellStyle: {
        display: 'flex',
        justifyContent: 'center',
        alignItems: 'center',
      },
    },
  ]);

  protected openModal(valueType?: ValueTypeViewModel): void {
    if (valueType) {
      this.editingValueType.set(valueType);
      this.valueTypeForm.patchValue({
        typeCode: valueType.typeCode,
        typeName: valueType.typeName,
      });
    } else {
      this.editingValueType.set(null);
      this.valueTypeForm.reset();
    }
    this.isModalOpen.set(true);
  }

  protected saveValueType(): void {
    if (!this.valueTypeForm.valid) {
      return;
    }

    this.isSubmitting.set(true);
    const bindingModel: ValueTypeBindingModel = this.valueTypeForm.value;
    const request = this.editingValueType()
      ? this.dataDashboardService.updateValueType(this.editingValueType()!.id, bindingModel)
      : this.dataDashboardService.addValueType(bindingModel);

    request.subscribe({
      next: () => {
        this.isSubmitting.set(false);
        this.isModalOpen.set(false);
        this.refresh.emit();
      },
      error: (error) => {
        this.isSubmitting.set(false);
        console.error('Failed to save value type', error);
      },
    });
  }

  protected deleteValueType(id: number): void {
    if (!confirm('Are you sure you want to delete this value type?')) {
      return;
    }

    this.dataDashboardService.removeValueType(id).subscribe({
      next: () => {
        this.isModalOpen.set(false);
        this.refresh.emit();
      },
      error: (error) => console.error('Failed to delete value type', error),
    });
  }
}
