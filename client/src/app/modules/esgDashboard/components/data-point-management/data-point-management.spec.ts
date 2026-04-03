import { TestBed } from '@angular/core/testing';
import { FormBuilder, NonNullableFormBuilder } from '@angular/forms';
import { ColDef } from 'ag-grid-community';
import { DataDashboardService } from 'app/modules/dataDashboards/services/data-dashboard.service';
import { of } from 'rxjs';
import {
  CategoryViewModel,
  DataPointViewModel,
  MetricViewModel,
  UnitOfMeasureViewModel,
  ValueTypeViewModel,
} from '../../../dataDashboards/viewmodels';
import { EsgDataPointManagementComponent } from './data-point-management';

type DataPointManagementTestAccess = EsgDataPointManagementComponent & {
  openModal: (dataPoint?: DataPointViewModel) => void;
  categories: () => CategoryViewModel[];
  metrics: () => MetricViewModel[];
  valueTypes: () => ValueTypeViewModel[];
  unitOfMeasures: () => UnitOfMeasureViewModel[];
  dataPoints: () => DataPointViewModel[];
  columnDefs: () => ColDef<DataPointViewModel>[];
  textValueContent: () => { content?: { content?: { text?: string }[] }[] };
};

describe('EsgDataPointManagementComponent', () => {
  let component: DataPointManagementTestAccess;

  const now = Date.now();
  const categories: CategoryViewModel[] = [
    {
      id: 1,
      applicationCode: 'ESG',
      name: 'Energy',
      createdUtc: now,
      createdBy: 'test',
      modifiedUtc: now,
      modifiedBy: 'test',
    },
  ];
  const metrics: MetricViewModel[] = [
    {
      id: 101,
      categoryId: 1,
      name: 'kWh Use Equivalency (Scope 2)',
      dataType: 'Text',
      unitOfMeasureId: null,
      createdUtc: now,
      createdBy: 'test',
      modifiedUtc: now,
      modifiedBy: 'test',
    },
    {
      id: 102,
      categoryId: 1,
      name: 'Another Text Metric',
      dataType: 'Text',
      unitOfMeasureId: null,
      createdUtc: now,
      createdBy: 'test',
      modifiedUtc: now,
      modifiedBy: 'test',
    },
  ];
  const valueTypes: ValueTypeViewModel[] = [
    {
      id: 1,
      typeCode: 'ACT',
      typeName: 'Actual',
      createdUtc: now,
      createdBy: 'test',
      modifiedUtc: now,
      modifiedBy: 'test',
    },
  ];

  const createDataPoint = (
    id: number,
    metricId: number,
    textValue: string,
  ): DataPointViewModel => ({
    id,
    metricId,
    valueTypeId: 1,
    numericValue: null,
    textValue,
    entryDateUtc: now,
    createdUtc: now,
    createdBy: 'test',
    modifiedUtc: now,
    modifiedBy: 'test',
  });

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        FormBuilder,
        {
          provide: NonNullableFormBuilder,
          useFactory: (formBuilder: FormBuilder) => formBuilder.nonNullable,
          deps: [FormBuilder],
        },
        {
          provide: DataDashboardService,
          useValue: {
            addCategory: () => of({ id: 1 }),
            addMetric: () => of({ id: 1 }),
            addUnitOfMeasure: () => of({ id: 1 }),
            addDataPoint: () => of({}),
            updateDataPoint: () => of({}),
            removeDataPoint: () => of({}),
          },
        },
      ],
    });

    component = TestBed.runInInjectionContext(
      () => new EsgDataPointManagementComponent(),
    ) as DataPointManagementTestAccess;

    Object.defineProperties(component, {
      categories: { value: () => categories },
      metrics: { value: () => metrics },
      valueTypes: { value: () => valueTypes },
      unitOfMeasures: { value: () => [] },
      dataPoints: { value: () => [] },
    });
  });

  it('should update text editor content when switching between text metrics in edit mode', () => {
    const firstDataPoint = createDataPoint(
      1,
      101,
      JSON.stringify({
        type: 'doc',
        content: [{ type: 'paragraph', content: [{ type: 'text', text: 'First metric text' }] }],
      }),
    );
    const secondDataPoint = createDataPoint(
      2,
      102,
      JSON.stringify({
        type: 'doc',
        content: [{ type: 'paragraph', content: [{ type: 'text', text: 'Second metric text' }] }],
      }),
    );

    component.openModal(firstDataPoint);
    expect(component.textValueContent().content?.[0]?.content?.[0]?.text).toBe('First metric text');

    component.openModal(secondDataPoint);
    expect(component.textValueContent().content?.[0]?.content?.[0]?.text).toBe(
      'Second metric text',
    );
  });

  it('should convert plain text values into rich text content for edit mode', () => {
    const plainTextDataPoint = createDataPoint(3, 101, 'plain text value');

    component.openModal(plainTextDataPoint);

    expect(component.textValueContent().content?.[0]?.content?.[0]?.text).toBe('plain text value');
  });

  it('should format lookup-backed columns for cells and set filters', () => {
    const dataPoint = createDataPoint(4, 101, 'value');
    const columnDefs = component.columnDefs();
    const categoryColumn = columnDefs.find((column) => column.headerName === 'Category');
    const metricColumn = columnDefs.find((column) => column.headerName === 'Metric');
    const valueTypeColumn = columnDefs.find((column) => column.headerName === 'Value Type');
    const categoryValueFormatter = categoryColumn?.valueFormatter as
      | ((params: { value: number | string | null | undefined }) => string)
      | undefined;
    const metricValueFormatter = metricColumn?.valueFormatter as
      | ((params: { value: number | string | null | undefined }) => string)
      | undefined;
    const valueTypeValueFormatter = valueTypeColumn?.valueFormatter as
      | ((params: { value: number | string | null | undefined }) => string)
      | undefined;
    const categoryFilterValueGetter = categoryColumn?.filterValueGetter as
      | ((params: { data: DataPointViewModel | undefined }) => string)
      | undefined;
    const metricFilterValueGetter = metricColumn?.filterValueGetter as
      | ((params: { data: DataPointViewModel | undefined }) => string)
      | undefined;
    const valueTypeFilterValueGetter = valueTypeColumn?.filterValueGetter as
      | ((params: { data: DataPointViewModel | undefined }) => string)
      | undefined;

    expect(categoryValueFormatter?.({ value: 101 })).toBe('Energy');
    expect(metricValueFormatter?.({ value: 101 })).toBe('kWh Use Equivalency (Scope 2)');
    expect(valueTypeValueFormatter?.({ value: 1 })).toBe('Actual');

    const categoryFilterParams = categoryColumn?.filterParams as {
      valueFormatter?: (params: { value: number | string | null | undefined }) => string;
    };
    const metricFilterParams = metricColumn?.filterParams as {
      valueFormatter?: (params: { value: number | string | null | undefined }) => string;
    };
    const valueTypeFilterParams = valueTypeColumn?.filterParams as {
      valueFormatter?: (params: { value: number | string | null | undefined }) => string;
    };

    expect(categoryFilterParams.valueFormatter?.({ value: 'Energy' })).toBe('Energy');
    expect(metricFilterParams.valueFormatter?.({ value: 'kWh Use Equivalency (Scope 2)' })).toBe(
      'kWh Use Equivalency (Scope 2)',
    );
    expect(valueTypeFilterParams.valueFormatter?.({ value: 'Actual' })).toBe('Actual');

    expect(categoryFilterValueGetter?.({ data: dataPoint })).toBe('Energy');
    expect(metricFilterValueGetter?.({ data: dataPoint })).toBe('kWh Use Equivalency (Scope 2)');
    expect(valueTypeFilterValueGetter?.({ data: dataPoint })).toBe('Actual');
  });
});
