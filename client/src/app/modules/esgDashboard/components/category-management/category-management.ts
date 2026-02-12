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
import { CategoryBindingModel, CategoryViewModel } from '../../../dataDashboards/viewmodels';
import { EsgActionsCellRenderer } from '../actions-cell-renderer';

@Component({
  selector: 'app-esg-category-management',
  host: {
    class: 'block flex flex-col flex-auto',
  },
  imports: [CommonModule, ReactiveFormsModule, Button, InputText, Modal, Table],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-button text="Add Category" icon="add" color="Primary" [fab]="true" (click)="openModal()" />
    <div class="flex h-full flex-auto flex-col space-y-4">
      @if (categories().length > 0) {
        <app-table
          [rowData]="categories()"
          [columnDefs]="columnDefs()"
          [fullScreen]="true"
          class="flex h-full flex-auto" />
      } @else {
        <div class="alert alert-info">
          <span>No categories found. Create one to get started.</span>
        </div>
      }
    </div>

    <app-modal [(visible)]="isModalOpen" title="Category Details" width="Medium">
      <form
        id="categoryForm"
        #categoryFormRef="ngForm"
        [formGroup]="categoryForm"
        class="my-4 flex flex-col space-y-4"
        (ngSubmit)="saveCategory()">
        <app-input-text
          formControlName="name"
          label="Category Name"
          placeholder="Enter category name" />
      </form>
      <ng-template #footer>
        <div class="flex w-full items-center justify-between">
          <div>
            @if (editingCategory()) {
              <app-button
                text="Delete"
                classes="btn-soft"
                color="Error"
                (click)="deleteCategory(editingCategory()!.id)" />
            }
          </div>
          <div class="flex gap-2">
            <app-button text="Cancel" color="Ghost" (click)="isModalOpen.set(false)" />
            <app-button
              text="Save"
              color="Primary"
              type="submit"
              form="categoryForm"
              [disabled]="!categoryForm.valid || isSubmitting()"
              [loading]="isSubmitting()" />
          </div>
        </div>
      </ng-template>
    </app-modal>
  `,
})
export class EsgCategoryManagementComponent {
  private readonly dataDashboardService = inject(DataDashboardService);
  private readonly fb = inject(FormBuilder);

  readonly categories = input.required<CategoryViewModel[]>();
  /** Emitted after categories are added, updated, or deleted so the parent can reload data. */
  readonly refresh = output<void>();

  protected readonly isModalOpen = signal(false);
  protected readonly isSubmitting = signal(false);
  protected readonly editingCategory = signal<CategoryViewModel | null>(null);

  protected readonly categoryForm: FormGroup = this.fb.group({
    name: ['', [Validators.required, Validators.minLength(1)]],
  });

  protected readonly columnDefs = computed<ColDef<CategoryViewModel>[]>(() => [
    { field: 'name', headerName: 'Name' },
    { field: 'createdBy', headerName: 'Created By', width: 120 },
    {
      field: 'modifiedUtc',
      headerName: 'Modified Date',
      valueFormatter: (params: { value: number }) => new Date(params.value).toLocaleDateString(),
      filterValueGetter: (params: { data: CategoryViewModel | undefined }) =>
        params.data ? new Date(params.data.modifiedUtc).toLocaleDateString() : 'Unknown',
      width: 120,
    },
    { field: 'modifiedBy', headerName: 'Modified By', width: 120 },
    {
      headerName: '',
      width: 80,
      filter: false,
      cellRenderer: EsgActionsCellRenderer,
      cellRendererParams: {
        onEdit: (data: CategoryViewModel) => this.openModal(data),
      },
      cellStyle: {
        display: 'flex',
        justifyContent: 'center',
        alignItems: 'center',
      },
    },
  ]);

  protected openModal(category?: CategoryViewModel): void {
    if (category) {
      this.editingCategory.set(category);
      this.categoryForm.patchValue({ name: category.name });
    } else {
      this.editingCategory.set(null);
      this.categoryForm.reset();
    }
    this.isModalOpen.set(true);
  }

  protected saveCategory(): void {
    if (!this.categoryForm.valid) {
      return;
    }

    this.isSubmitting.set(true);
    const bindingModel: CategoryBindingModel = this.categoryForm.value;
    bindingModel.applicationCode = 'ESG';
    const request = this.editingCategory()
      ? this.dataDashboardService.updateCategory(this.editingCategory()!.id, bindingModel)
      : this.dataDashboardService.addCategory(bindingModel);

    request.subscribe({
      next: () => {
        this.isSubmitting.set(false);
        this.isModalOpen.set(false);
        this.refresh.emit();
      },
      error: (error) => {
        this.isSubmitting.set(false);
        console.error('Failed to save category', error);
      },
    });
  }

  protected deleteCategory(id: number): void {
    if (!confirm('Are you sure you want to delete this category?')) {
      return;
    }

    this.dataDashboardService.removeCategory(id).subscribe({
      next: () => {
        this.isModalOpen.set(false);
        this.refresh.emit();
      },
      error: (error) => console.error('Failed to delete category', error),
    });
  }
}
