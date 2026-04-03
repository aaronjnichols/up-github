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
import {
  AbstractControl,
  FormControl,
  FormsModule,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { JSONContent } from '@tiptap/core';
import { ColDef } from 'ag-grid-community';
import { Button } from 'app/components/button/button';
import { DatePicker } from 'app/components/date-picker/date-picker';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { TiptapUtils } from 'app/components/rich-text-editor/tiptap-utils';
import { Table } from 'app/components/table/table';
import { DataDashboardService } from 'app/modules/dataDashboards/services/data-dashboard.service';
import {
  CategoryBindingModel,
  CategoryViewModel,
  DataPointBindingModel,
  DataPointViewModel,
  MetricBindingModel,
  MetricViewModel,
  UnitOfMeasureBindingModel,
  UnitOfMeasureViewModel,
  ValueTypeViewModel,
} from '../../../dataDashboards/viewmodels';
import { EsgActionsCellRenderer } from '../actions-cell-renderer';

type DataPointFormModel = {
  categoryId: FormControl<string>;
  metricId: FormControl<string>;
  valueTypeId: FormControl<string>;
  numericValue: FormControl<string>;
  textValue: FormControl<string>;
  entryDate: FormControl<string>;
};

type CategoryFormModel = {
  name: FormControl<string>;
};

type MetricFormModel = {
  name: FormControl<string>;
  dataType: FormControl<string>;
  unitOfMeasureId: FormControl<string>;
};

type UnitOfMeasureFormModel = {
  name: FormControl<string>;
};

@Component({
  selector: 'app-esg-data-point-management',
  host: {
    class: 'block flex flex-col flex-auto',
  },
  imports: [
    Button,
    CommonModule,
    DatePicker,
    FormsModule,
    InputText,
    Modal,
    ReactiveFormsModule,
    RichTextEditor,
    Table,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-button
      text="Add Data Point"
      icon="add"
      color="Primary"
      [fab]="true"
      (click)="openModal()" />
    <div class="flex h-full flex-auto flex-col space-y-4">
      @if (dataPoints().length > 0) {
        <app-table
          [rowData]="dataPoints()"
          [columnDefs]="columnDefs()"
          [fullScreen]="true"
          class="flex h-full flex-auto" />
      } @else {
        <div class="alert alert-info">
          <span>No data points found. Create one to get started.</span>
        </div>
      }
    </div>

    <app-modal [(visible)]="isModalOpen" title="Data Point Details" width="Large">
      <form
        id="dataPointForm"
        #dataPointFormRef="ngForm"
        [formGroup]="dataPointForm"
        class="my-4 flex flex-col space-y-4"
        (ngSubmit)="saveDataPoint()">
        <div class="grid grid-cols-2 gap-4">
          <div>
            <label for="categoryId" class="mb-2 block text-sm font-medium">Category</label>
            <div class="flex gap-2">
              <select
                id="categoryId"
                [formControl]="dataPointControls().categoryId"
                class="select-bordered select w-full flex-1"
                (change)="onCategoryChange($event)"
                required>
                <option value="" disabled>Select a category</option>
                @for (category of categories(); track category.id) {
                  <option [value]="category.id">{{ category.name }}</option>
                }
              </select>
              <app-button
                text="New"
                color="Info"
                (click)="openAddCategoryModal()"
                title="Add a new category" />
            </div>
          </div>
          <div>
            <label for="metricId" class="mb-2 block text-sm font-medium">Metric</label>
            <div class="flex gap-2">
              <select
                id="metricId"
                [formControl]="dataPointControls().metricId"
                class="select-bordered select w-full flex-1"
                (change)="onMetricChange()"
                required>
                <option value="" disabled>Select a metric</option>
                @for (metric of metricOptions(); track metric.id) {
                  <option [value]="metric.id">{{ metric.name }}</option>
                }
              </select>
              <app-button
                text="New"
                color="Info"
                [disabled]="!selectedCategory()"
                (click)="openAddMetricModal()"
                title="Add a new metric" />
            </div>
          </div>
        </div>
        <div>
          <label for="valueTypeId" class="mb-2 block text-sm font-medium">Value Type</label>
          <select
            id="valueTypeId"
            [formControl]="dataPointControls().valueTypeId"
            class="select-bordered select w-full"
            required>
            <option value="" disabled>Select a value type</option>
            @for (valueType of valueTypes(); track valueType.id) {
              <option [value]="valueType.id">
                {{ valueType.typeCode }} - {{ valueType.typeName }}
              </option>
            }
          </select>
        </div>
        @if (selectedMetricDataType() === 'Numeric') {
          <app-input-text
            [formControl]="dataPointControls().numericValue"
            label="Numeric Value"
            type="number"
            placeholder="Enter numeric value" />
        } @else if (selectedMetricDataType() === 'Text') {
          <label for="textValueId" class="mb-2 block text-sm font-medium">Text Value</label>
          <app-rich-text-editor
            id="textValueId"
            [control]="dataPointControls().textValue"
            [value]="textValueContent()"
            label=""
            placeholder="Enter text value"
            [showFooter]="false"
            [minHeight]="140"
            (valueChange)="onTextValueChange($event)" />
        }
        <div>
          <div class="mb-2 block text-sm font-medium">Entry Date</div>
          <app-date-picker
            [formControl]="dataPointControls().entryDate"
            class="w-full"></app-date-picker>
        </div>
      </form>
      <ng-template #footer>
        <div class="flex w-full items-center justify-between">
          <div>
            @if (editingDataPoint()) {
              <app-button
                text="Delete"
                classes="btn-soft"
                color="Error"
                (click)="deleteDataPoint(editingDataPoint()!.id)" />
            }
          </div>
          <div class="flex gap-2">
            <app-button text="Cancel" color="Ghost" (click)="isModalOpen.set(false)" />
            <app-button
              text="Save"
              color="Primary"
              type="submit"
              form="dataPointForm"
              [disabled]="!dataPointForm.valid || isSubmitting()"
              [loading]="isSubmitting()" />
          </div>
        </div>
      </ng-template>
    </app-modal>

    <app-modal [(visible)]="isAddCategoryModalOpen" title="Add Category" width="Medium">
      <form
        id="categoryForm"
        #categoryFormRef="ngForm"
        [formGroup]="categoryForm"
        class="space-y-4"
        (ngSubmit)="saveCategory()">
        <app-input-text
          [formControl]="categoryControls().name"
          label="Category Name"
          placeholder="Enter category name" />
      </form>
      <ng-template #footer>
        <div class="flex justify-end gap-2">
          <app-button text="Cancel" color="Ghost" (click)="isAddCategoryModalOpen.set(false)" />
          <app-button
            text="Save"
            color="Primary"
            type="submit"
            form="categoryForm"
            [disabled]="!categoryForm.valid || isAddingCategory()"
            [loading]="isAddingCategory()" />
        </div>
      </ng-template>
    </app-modal>

    <app-modal [(visible)]="isAddMetricModalOpen" title="Add Metric" width="Medium">
      <form
        id="metricForm"
        #metricFormRef="ngForm"
        [formGroup]="metricForm"
        class="space-y-4"
        (ngSubmit)="saveMetric()">
        <app-input-text
          [formControl]="metricControls().name"
          label="Metric Name"
          placeholder="Enter metric name" />
        <div>
          <label for="metricDataType" class="mb-2 block text-sm font-medium">Data Type</label>
          <select
            id="metricDataType"
            [formControl]="metricControls().dataType"
            class="select-bordered select w-full"
            (change)="onMetricFormDataTypeChange()">
            <option value="Numeric">Numeric</option>
            <option value="Text">Text</option>
          </select>
        </div>
        @if (metricControls().dataType.value === 'Numeric') {
          <div>
            <label for="unitOfMeasureId" class="mb-2 block text-sm font-medium">
              Unit of Measure
            </label>
            <div class="flex gap-2">
              <select
                id="unitOfMeasureId"
                [formControl]="metricControls().unitOfMeasureId"
                class="select-bordered select w-full flex-1"
                required>
                <option value="" disabled>Select a unit of measure</option>
                @for (unitOfMeasure of unitOfMeasures(); track unitOfMeasure.id) {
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
        <div class="flex justify-end gap-2">
          <app-button text="Cancel" color="Ghost" (click)="isAddMetricModalOpen.set(false)" />
          <app-button
            text="Save"
            color="Primary"
            type="submit"
            form="metricForm"
            [disabled]="!metricForm.valid || isAddingMetric()"
            [loading]="isAddingMetric()" />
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
          [formControl]="unitOfMeasureControls().name"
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
export class EsgDataPointManagementComponent {
  private readonly dataDashboardService = inject(DataDashboardService);
  private readonly fb = inject(NonNullableFormBuilder);

  readonly categories = input.required<CategoryViewModel[]>();
  readonly metrics = input.required<MetricViewModel[]>();
  readonly valueTypes = input.required<ValueTypeViewModel[]>();
  readonly unitOfMeasures = input.required<UnitOfMeasureViewModel[]>();
  readonly dataPoints = input.required<DataPointViewModel[]>();
  /** Emitted after data point changes so the parent can reload related ESG data. */
  readonly refresh = output<void>();

  protected readonly isModalOpen = signal(false);
  protected readonly isSubmitting = signal(false);
  protected readonly editingDataPoint = signal<DataPointViewModel | null>(null);
  protected readonly selectedCategory = signal<number | null>(null);
  protected readonly isAddCategoryModalOpen = signal(false);
  protected readonly isAddingCategory = signal(false);
  protected readonly isAddMetricModalOpen = signal(false);
  protected readonly isAddingMetric = signal(false);
  protected readonly isAddUnitOfMeasureModalOpen = signal(false);
  protected readonly isAddingUnitOfMeasure = signal(false);
  protected readonly pendingCategorySelection = signal<number | null>(null);
  protected readonly pendingMetricSelection = signal<number | null>(null);
  protected readonly selectedMetricDataType = signal<string | null>(null);
  protected readonly textValueContent = signal<JSONContent>(this.createEmptyRichTextContent());

  protected readonly dataPointForm = this.fb.group<DataPointFormModel>({
    categoryId: this.fb.control('', Validators.required),
    metricId: this.fb.control({ value: '', disabled: true }, Validators.required),
    valueTypeId: this.fb.control('', Validators.required),
    numericValue: this.fb.control('', [Validators.required, Validators.pattern(/^-?\d+(\.\d+)?$/)]),
    textValue: this.fb.control(''),
    entryDate: this.fb.control('', Validators.required),
  });

  protected readonly categoryForm = this.fb.group<CategoryFormModel>({
    name: this.fb.control('', [Validators.required, Validators.minLength(1)]),
  });

  protected readonly metricForm = this.fb.group<MetricFormModel>({
    name: this.fb.control('', [Validators.required, Validators.minLength(1)]),
    dataType: this.fb.control('Numeric', Validators.required),
    unitOfMeasureId: this.fb.control('', Validators.required),
  });

  protected readonly unitOfMeasureForm = this.fb.group<UnitOfMeasureFormModel>({
    name: this.fb.control('', [Validators.required, Validators.minLength(1)]),
  });

  constructor() {
    effect(() => {
      const pendingId = this.pendingCategorySelection();
      if (pendingId) {
        const categories = this.categories();
        if (categories.some((c) => c.id === pendingId)) {
          this.dataPointControls().categoryId.setValue(pendingId.toString());
          this.selectedCategory.set(pendingId);
          this.dataPointControls().metricId.enable();
          this.pendingCategorySelection.set(null);
        }
      }
    });

    effect(() => {
      const pendingId = this.pendingMetricSelection();
      if (pendingId) {
        const metrics = this.metrics();
        if (metrics.some((m) => m.id === pendingId)) {
          this.dataPointControls().metricId.setValue(pendingId.toString());
          this.pendingMetricSelection.set(null);
        }
      }
    });
  }

  protected readonly dataPointControls = computed(() => ({
    categoryId: this.dataPointForm.controls.categoryId,
    metricId: this.dataPointForm.controls.metricId,
    valueTypeId: this.dataPointForm.controls.valueTypeId,
    numericValue: this.dataPointForm.controls.numericValue,
    textValue: this.dataPointForm.controls.textValue,
    entryDate: this.dataPointForm.controls.entryDate,
  }));

  protected readonly categoryControls = computed(() => ({
    name: this.categoryForm.controls.name,
  }));

  protected readonly metricControls = computed(() => ({
    name: this.metricForm.controls.name,
    dataType: this.metricForm.controls.dataType,
    unitOfMeasureId: this.metricForm.controls.unitOfMeasureId,
  }));

  protected readonly unitOfMeasureControls = computed(() => ({
    name: this.unitOfMeasureForm.controls.name,
  }));

  protected readonly categoryOptions = computed(() =>
    this.categories().map((c) => ({ label: c.name, value: c.id })),
  );

  protected readonly metricOptions = computed(() => {
    const selectedCatId = this.selectedCategory();
    return this.metrics()
      .filter((m) => m.categoryId === selectedCatId)
      .sort((a, b) => a.name.localeCompare(b.name));
  });

  protected readonly unitOfMeasureOptions = computed(() =>
    this.unitOfMeasures().map((u) => ({ label: u.name, value: u.id })),
  );

  protected readonly valueTypeOptions = computed(() =>
    this.valueTypes().map((vt) => ({ label: `${vt.typeCode} - ${vt.typeName}`, value: vt.id })),
  );

  protected readonly columnDefs = computed<ColDef<DataPointViewModel>[]>(() => {
    const metricMap = new Map(this.metrics().map((m) => [m.id, m.name]));
    const valueTypeMap = new Map(this.valueTypes().map((vt) => [vt.id, vt.typeName]));
    const categoryMap = new Map(this.categories().map((c) => [c.id, c.name]));
    const getCategoryLabel = (value: number | string | null | undefined) =>
      this.formatCategoryLabel(value, metricMap, categoryMap);
    const getMetricLabel = (value: number | string | null | undefined) =>
      this.formatLookupLabel(value, metricMap);
    const getValueTypeLabel = (value: number | string | null | undefined) =>
      this.formatLookupLabel(value, valueTypeMap);

    return [
      {
        field: 'metricId',
        headerName: 'Category',
        valueFormatter: (params: { value: number | string | null | undefined }) =>
          getCategoryLabel(params.value),
        filterValueGetter: (params: { data: DataPointViewModel | undefined }) => {
          if (!params.data) return 'Unknown';
          const metric = this.metrics().find((m) => m.id === params.data?.metricId);
          return metric ? categoryMap.get(metric.categoryId) || 'Unknown' : 'Unknown';
        },
        filterParams: {
          valueFormatter: (params: { value: number | string | null | undefined }) =>
            getCategoryLabel(params.value),
        },
      },
      {
        field: 'metricId',
        headerName: 'Metric',
        valueFormatter: (params: { value: number | string | null | undefined }) =>
          getMetricLabel(params.value),
        filterValueGetter: (params: { data: DataPointViewModel | undefined }) =>
          (params.data ? metricMap.get(params.data.metricId) : undefined) || 'Unknown',
        filterParams: {
          valueFormatter: (params: { value: number | string | null | undefined }) =>
            getMetricLabel(params.value),
        },
      },
      {
        field: 'valueTypeId',
        headerName: 'Value Type',
        valueFormatter: (params: { value: number | string | null | undefined }) =>
          getValueTypeLabel(params.value),
        filterValueGetter: (params: { data: DataPointViewModel | undefined }) =>
          (params.data ? valueTypeMap.get(params.data.valueTypeId) : undefined) || 'Unknown',
        filterParams: {
          valueFormatter: (params: { value: number | string | null | undefined }) =>
            getValueTypeLabel(params.value),
        },
        width: 110,
      },
      {
        headerName: 'Value',
        width: 150,
        valueGetter: (params: { data: DataPointViewModel | undefined }) => {
          if (!params.data) return '';
          const metric = this.metrics().find((m) => m.id === params.data!.metricId);
          if (metric?.dataType === 'Text') return TiptapUtils.getPlainText(params.data.textValue);
          return params.data.numericValue != null
            ? new Intl.NumberFormat('en-US').format(params.data.numericValue)
            : '';
        },
      },
      {
        field: 'entryDateUtc',
        headerName: 'Entry Date',
        valueFormatter: (params: { value: number }) => new Date(params.value).toLocaleDateString(),
        filterValueGetter: (params: { data: DataPointViewModel | undefined }) =>
          params.data ? new Date(params.data.entryDateUtc).toLocaleDateString() : 'Unknown',
        width: 120,
      },
      { field: 'createdBy', headerName: 'Created By', width: 120 },
      {
        field: 'modifiedUtc',
        headerName: 'Modified Date',
        valueFormatter: (params: { value: number }) => new Date(params.value).toLocaleDateString(),
        filterValueGetter: (params: { data: DataPointViewModel | undefined }) =>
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
          onEdit: (data: DataPointViewModel) => this.openModal(data),
        },
        cellStyle: {
          display: 'flex',
          justifyContent: 'center',
          alignItems: 'center',
        },
      },
    ];
  });

  protected onCategoryChange(event: Event): void {
    const selectElement = event.target as HTMLSelectElement;
    const categoryId = parseInt(selectElement.value, 10);
    this.selectedCategory.set(categoryId);
    this.selectedMetricDataType.set(null);
    const metricControl = this.dataPointForm.get('metricId');
    if (categoryId) {
      metricControl?.enable();
    } else {
      metricControl?.disable();
    }
    metricControl?.reset();
    this.updateValueValidators(null);
  }

  protected onMetricChange(): void {
    const metricIdStr = this.dataPointForm.get('metricId')?.value;
    if (!metricIdStr) {
      this.selectedMetricDataType.set(null);
      this.updateValueValidators(null);
      return;
    }
    const metricId = parseInt(metricIdStr, 10);
    const metric = this.metrics().find((m) => m.id === metricId);
    const dataType = metric?.dataType ?? null;
    this.selectedMetricDataType.set(dataType);
    if (dataType === 'Text' && !this.editingDataPoint()) {
      this.dataPointControls().textValue.setValue('');
      this.textValueContent.set(this.createEmptyRichTextContent());
    }
    this.updateValueValidators(dataType);
  }

  protected onTextValueChange(value: JSONContent | null): void {
    const content = value ?? this.createEmptyRichTextContent();
    this.textValueContent.set(content);
    this.dataPointControls().textValue.setValue(JSON.stringify(content));
    this.dataPointControls().textValue.markAsTouched();
    this.dataPointControls().textValue.updateValueAndValidity();
  }

  private updateValueValidators(dataType: string | null): void {
    const numericControl = this.dataPointForm.get('numericValue');
    const textControl = this.dataPointForm.get('textValue');
    if (dataType === 'Numeric') {
      numericControl?.setValidators([Validators.required, Validators.pattern(/^-?\d+(\.\d+)?$/)]);
      textControl?.clearValidators();
      textControl?.setValue('');
    } else if (dataType === 'Text') {
      textControl?.setValidators([this.richTextRequiredValidator]);
      numericControl?.clearValidators();
      numericControl?.setValue('');
    } else {
      numericControl?.setValidators([Validators.required, Validators.pattern(/^-?\d+(\.\d+)?$/)]);
      textControl?.clearValidators();
      textControl?.setValue('');
    }
    numericControl?.updateValueAndValidity();
    textControl?.updateValueAndValidity();
  }

  protected openModal(dataPoint?: DataPointViewModel): void {
    if (dataPoint) {
      this.editingDataPoint.set(dataPoint);
      const metric = this.metrics().find((m) => m.id === dataPoint.metricId);
      this.selectedCategory.set(metric?.categoryId || null);
      this.selectedMetricDataType.set(metric?.dataType ?? null);
      const dateStr = new Date(dataPoint.entryDateUtc).toISOString().split('T')[0];
      this.dataPointForm.patchValue({
        categoryId: metric?.categoryId?.toString() || '',
        metricId: dataPoint.metricId.toString(),
        valueTypeId: dataPoint.valueTypeId.toString(),
        numericValue: dataPoint.numericValue?.toString() ?? '',
        textValue: dataPoint.textValue ?? '',
        entryDate: dateStr,
      });
      this.textValueContent.set(this.parseRichTextContent(dataPoint.textValue));
      const metricControl = this.dataPointForm.get('metricId');
      if (metric?.categoryId) {
        metricControl?.enable();
      }
      this.updateValueValidators(metric?.dataType ?? null);
    } else {
      this.editingDataPoint.set(null);
      this.selectedCategory.set(null);
      this.selectedMetricDataType.set(null);
      const today = new Date().toISOString().split('T')[0];
      this.dataPointForm.reset({
        categoryId: '',
        metricId: '',
        valueTypeId: '',
        numericValue: '',
        textValue: '',
        entryDate: today,
      });
      this.textValueContent.set(this.createEmptyRichTextContent());
      this.dataPointControls().metricId.disable();
      this.updateValueValidators(null);
    }
    this.isModalOpen.set(true);
  }

  protected saveDataPoint(): void {
    if (!this.dataPointForm.valid) {
      return;
    }

    this.isSubmitting.set(true);
    const formValue = this.dataPointForm.getRawValue();
    const date = new Date(`${formValue.entryDate}T12:00:00Z`);
    const isText = this.selectedMetricDataType() === 'Text';
    const bindingModel: DataPointBindingModel = {
      metricId: parseInt(formValue.metricId, 10),
      valueTypeId: parseInt(formValue.valueTypeId, 10),
      numericValue: isText ? null : parseFloat(formValue.numericValue),
      textValue: isText ? this.serializeRichTextValue(formValue.textValue) : null,
      entryDateUtc: date.getTime(),
    };

    const request = this.editingDataPoint()
      ? this.dataDashboardService.updateDataPoint(this.editingDataPoint()!.id, bindingModel)
      : this.dataDashboardService.addDataPoint(bindingModel);

    request.subscribe({
      next: () => {
        this.isSubmitting.set(false);
        this.isModalOpen.set(false);
        this.refresh.emit();
      },
      error: (error) => {
        this.isSubmitting.set(false);
        console.error('Failed to save data point', error);
      },
    });
  }

  protected deleteDataPoint(id: number): void {
    if (!confirm('Are you sure you want to delete this data point?')) {
      return;
    }

    this.dataDashboardService.removeDataPoint(id).subscribe({
      next: () => {
        this.isModalOpen.set(false);
        this.refresh.emit();
      },
      error: (error) => console.error('Failed to delete data point', error),
    });
  }

  protected openAddCategoryModal(): void {
    this.categoryForm.reset();
    this.isAddCategoryModalOpen.set(true);
  }

  protected saveCategory(): void {
    if (!this.categoryForm.valid) {
      return;
    }

    this.isAddingCategory.set(true);
    const bindingModel: CategoryBindingModel = this.categoryForm.value as CategoryBindingModel;
    bindingModel.applicationCode = 'ESG';
    this.dataDashboardService.addCategory(bindingModel).subscribe({
      next: (newCategory) => {
        this.isAddingCategory.set(false);
        this.isAddCategoryModalOpen.set(false);
        this.categoryForm.reset();
        this.pendingCategorySelection.set(newCategory.id);
        this.refresh.emit();
      },
      error: (error) => {
        this.isAddingCategory.set(false);
        console.error('Failed to save category', error);
      },
    });
  }

  protected openAddMetricModal(): void {
    this.metricForm.reset({ dataType: 'Numeric' });
    this.metricForm.get('unitOfMeasureId')?.setValidators([Validators.required]);
    this.metricForm.get('unitOfMeasureId')?.updateValueAndValidity();
    this.isAddMetricModalOpen.set(true);
  }

  protected saveMetric(): void {
    if (!this.metricForm.valid || !this.selectedCategory()) {
      return;
    }

    this.isAddingMetric.set(true);
    const formValue = this.metricForm.getRawValue();
    const isText = formValue.dataType === 'Text';
    const bindingModel: MetricBindingModel = {
      name: formValue.name,
      dataType: formValue.dataType,
      unitOfMeasureId: isText ? null : parseInt(formValue.unitOfMeasureId, 10),
      categoryId: this.selectedCategory()!,
    };
    this.dataDashboardService.addMetric(bindingModel).subscribe({
      next: (newMetric) => {
        this.isAddingMetric.set(false);
        this.isAddMetricModalOpen.set(false);
        this.metricForm.reset();
        this.pendingMetricSelection.set(newMetric.id);
        this.refresh.emit();
      },
      error: (error) => {
        this.isAddingMetric.set(false);
        console.error('Failed to save metric', error);
      },
    });
  }

  protected onMetricFormDataTypeChange(): void {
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

  protected openAddUnitOfMeasureModal(): void {
    this.unitOfMeasureForm.reset();
    this.isAddUnitOfMeasureModalOpen.set(true);
  }

  protected saveUnitOfMeasure(): void {
    if (!this.unitOfMeasureForm.valid) {
      return;
    }

    this.isAddingUnitOfMeasure.set(true);
    const bindingModel: UnitOfMeasureBindingModel = this.unitOfMeasureForm
      .value as UnitOfMeasureBindingModel;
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

  private richTextRequiredValidator(control: AbstractControl): ValidationErrors | null {
    const plainText = TiptapUtils.getPlainText(control.value as string);
    return plainText.trim().length > 0 ? null : { required: true };
  }

  private parseRichTextContent(value: string | null | undefined): JSONContent {
    if (!value) {
      return this.createEmptyRichTextContent();
    }
    const asPlainTextContent: JSONContent = {
      type: 'doc',
      content: [
        {
          type: 'paragraph',
          content: [{ type: 'text', text: value }],
        },
      ],
    };
    try {
      const parsed = JSON.parse(value);
      if (parsed && typeof parsed === 'object' && 'type' in parsed) {
        return parsed as JSONContent;
      }
    } catch {
      return asPlainTextContent;
    }
    return asPlainTextContent;
  }

  private createEmptyRichTextContent(): JSONContent {
    return {
      type: 'doc',
      content: [{ type: 'paragraph', content: [] }],
    };
  }

  private formatCategoryLabel(
    value: number | string | null | undefined,
    metricMap: ReadonlyMap<number, string>,
    categoryMap: ReadonlyMap<number, string>,
  ): string {
    if (typeof value === 'string') {
      return value.trim() ? value : 'Unknown';
    }
    if (typeof value !== 'number') {
      return 'Unknown';
    }
    const metric = this.metrics().find((m) => m.id === value);
    if (!metric) {
      return metricMap.get(value) || 'Unknown';
    }
    return categoryMap.get(metric.categoryId) || 'Unknown';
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

  private serializeRichTextValue(value: string | null | undefined): string | null {
    const content = this.parseRichTextContent(value);
    const plainText = TiptapUtils.getPlainText(content).trim();
    if (!plainText) {
      return null;
    }
    return JSON.stringify(content);
  }
}
