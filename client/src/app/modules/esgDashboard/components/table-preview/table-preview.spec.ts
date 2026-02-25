import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DataPointViewModel } from '../../../dataDashboards/viewmodels';
import { TableColumnViewModel } from '../../../dataDashboards/viewmodels/table';
import { TablePreviewComponent } from '../table-preview/table-preview';

describe('TablePreviewComponent', () => {
  let component: TablePreviewComponent;
  let fixture: ComponentFixture<TablePreviewComponent>;

  const dataPoints: DataPointViewModel[] = [];
  const columns: TableColumnViewModel[] = [];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TablePreviewComponent],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TablePreviewComponent);
    component = fixture.componentInstance;

    fixture.componentRef.setInput('content', 'Test Content');
    fixture.componentRef.setInput('dataPoints', dataPoints);
    fixture.componentRef.setInput('columns', columns);
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should filter rows by metric id when provided', () => {
    const rowData: DataPointViewModel[] = [
      {
        id: 1,
        metricId: 10,
        valueTypeId: 1,
        numericValue: 25,
        textValue: null,
        entryDateUtc: 1767182400000,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
      {
        id: 2,
        metricId: 20,
        valueTypeId: 1,
        numericValue: 40,
        textValue: null,
        entryDateUtc: 1769860800000,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
    ];

    fixture.componentRef.setInput('dataPoints', rowData);
    fixture.componentRef.setInput('metricId', 20);
    fixture.detectChanges();

    const filteredData = (
      component as unknown as {
        filteredDataPoints: () => DataPointViewModel[];
      }
    ).filteredDataPoints();

    expect(filteredData).toHaveLength(1);
    expect(filteredData[0].metricId).toBe(20);
  });

  it('should format date columns using UTC date', () => {
    const dateColumns: TableColumnViewModel[] = [
      {
        id: 1,
        tableId: 1,
        propertyName: 'entryDateUtc',
        headerName: 'Date',
        valueFormatter: 'date',
        displayOrder: 0,
        width: null,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
    ];

    fixture.componentRef.setInput('columns', dateColumns);
    fixture.detectChanges();

    const defs = (
      component as unknown as {
        columnDefs: () => {
          valueFormatter?: (params: { value: unknown }) => string;
        }[];
      }
    ).columnDefs();
    const formattedValue = defs[0].valueFormatter?.({ value: 1767182400000 });

    expect(formattedValue).toBe('2025-12-31');
  });

  it('should use fallback columns when none are configured', () => {
    fixture.componentRef.setInput('columns', []);
    fixture.detectChanges();

    const defs = (
      component as unknown as {
        columnDefs: () => {
          headerName?: string;
          field?: string;
          valueGetter?: (params: { data: DataPointViewModel | undefined }) => unknown;
        }[];
      }
    ).columnDefs();

    expect(defs).toHaveLength(2);
    expect(defs[0].headerName).toBe('Entry Date');
    expect(defs[0].field).toBe('entryDateUtc');
    expect(defs[1].headerName).toBe('Value');

    const value = defs[1].valueGetter?.({
      data: {
        id: 1,
        metricId: 10,
        valueTypeId: 1,
        numericValue: 99,
        textValue: null,
        entryDateUtc: 1767182400000,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
    });

    expect(value).toBe(99);
  });

  it('should pivot metric columns into ag-grid row data', () => {
    const rowData: DataPointViewModel[] = [
      {
        id: 1,
        metricId: 10,
        valueTypeId: 1,
        numericValue: 100,
        textValue: null,
        entryDateUtc: 1767182400000,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
      {
        id: 2,
        metricId: 20,
        valueTypeId: 1,
        numericValue: 200,
        textValue: null,
        entryDateUtc: 1767182400000,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
    ];
    const metricColumns: TableColumnViewModel[] = [
      {
        id: 1,
        tableId: 1,
        propertyName: 'entryDateUtc',
        headerName: 'Date',
        valueFormatter: 'date',
        displayOrder: 0,
        width: null,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
      {
        id: 2,
        tableId: 1,
        propertyName: 'metric:10',
        headerName: 'Scope 1',
        valueFormatter: 'number',
        displayOrder: 1,
        width: null,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
      {
        id: 3,
        tableId: 1,
        propertyName: 'metric:20',
        headerName: 'Scope 2',
        valueFormatter: 'number',
        displayOrder: 2,
        width: null,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
    ];

    fixture.componentRef.setInput('dataPoints', rowData);
    fixture.componentRef.setInput('columns', metricColumns);
    fixture.detectChanges();

    const pivotedRows = (
      component as unknown as {
        rowData: () => Record<string, unknown>[];
      }
    ).rowData();

    expect(pivotedRows).toHaveLength(1);
    expect(pivotedRows[0]['metric:10']).toBe(100);
    expect(pivotedRows[0]['metric:20']).toBe(200);
  });

  it('should keep multi-metric rows when metricId is set', () => {
    const rowData: DataPointViewModel[] = [
      {
        id: 1,
        metricId: 10,
        valueTypeId: 1,
        numericValue: 100,
        textValue: null,
        entryDateUtc: 1767182400000,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
      {
        id: 2,
        metricId: 20,
        valueTypeId: 1,
        numericValue: 200,
        textValue: null,
        entryDateUtc: 1767182400000,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
    ];
    const metricColumns: TableColumnViewModel[] = [
      {
        id: 1,
        tableId: 1,
        propertyName: 'entryDateUtc',
        headerName: 'Date',
        valueFormatter: 'date',
        displayOrder: 0,
        width: null,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
      {
        id: 2,
        tableId: 1,
        propertyName: 'metric:10',
        headerName: 'Scope 1',
        valueFormatter: 'number',
        displayOrder: 1,
        width: null,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
      {
        id: 3,
        tableId: 1,
        propertyName: 'metric:20',
        headerName: 'Scope 2',
        valueFormatter: 'number',
        displayOrder: 2,
        width: null,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
    ];

    fixture.componentRef.setInput('dataPoints', rowData);
    fixture.componentRef.setInput('columns', metricColumns);
    fixture.componentRef.setInput('metricId', 10);
    fixture.detectChanges();

    const pivotedRows = (
      component as unknown as {
        rowData: () => Record<string, unknown>[];
      }
    ).rowData();

    expect(pivotedRows).toHaveLength(1);
    expect(pivotedRows[0]['metric:10']).toBe(100);
    expect(pivotedRows[0]['metric:20']).toBe(200);
  });

  it('should leave missing metric values blank for number formatting', () => {
    const rowData: DataPointViewModel[] = [
      {
        id: 1,
        metricId: 10,
        valueTypeId: 1,
        numericValue: 100,
        textValue: null,
        entryDateUtc: 1767182400000,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
    ];
    const metricColumns: TableColumnViewModel[] = [
      {
        id: 1,
        tableId: 1,
        propertyName: 'entryDateUtc',
        headerName: 'Date',
        valueFormatter: 'date',
        displayOrder: 0,
        width: null,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
      {
        id: 2,
        tableId: 1,
        propertyName: 'metric:10',
        headerName: 'Scope 1',
        valueFormatter: 'number',
        displayOrder: 1,
        width: null,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
      {
        id: 3,
        tableId: 1,
        propertyName: 'metric:20',
        headerName: 'Scope 2',
        valueFormatter: 'number',
        displayOrder: 2,
        width: null,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
    ];

    fixture.componentRef.setInput('dataPoints', rowData);
    fixture.componentRef.setInput('columns', metricColumns);
    fixture.detectChanges();

    const defs = (
      component as unknown as {
        columnDefs: () => {
          colId?: string;
          valueFormatter?: (params: { value: unknown }) => string;
        }[];
      }
    ).columnDefs();
    const scope2ColDef = defs.find((def) => def.colId === 'metric:20');
    const formatted = scope2ColDef?.valueFormatter?.({ value: '' });

    expect(formatted).toBe('');
  });

  it('should aggregate numeric value across selected metrics per date', () => {
    const rowData: DataPointViewModel[] = [
      {
        id: 1,
        metricId: 10,
        valueTypeId: 1,
        numericValue: 100,
        textValue: null,
        entryDateUtc: 1767182400000,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
      {
        id: 2,
        metricId: 20,
        valueTypeId: 1,
        numericValue: 23.5,
        textValue: null,
        entryDateUtc: 1767182400000,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
      {
        id: 3,
        metricId: 10,
        valueTypeId: 2,
        numericValue: null,
        textValue:
          '{"type":"doc","content":[{"type":"paragraph","content":[{"type":"text","text":"N/A"}]}]}',
        entryDateUtc: 1769860800000,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
    ];
    const metricColumns: TableColumnViewModel[] = [
      {
        id: 1,
        tableId: 1,
        propertyName: 'entryDateUtc',
        headerName: 'Date',
        valueFormatter: 'date',
        displayOrder: 0,
        width: null,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
      {
        id: 2,
        tableId: 1,
        propertyName: 'metric:10',
        headerName: 'Scope 1',
        valueFormatter: 'number',
        displayOrder: 1,
        width: null,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
      {
        id: 3,
        tableId: 1,
        propertyName: 'metric:20',
        headerName: 'Scope 2',
        valueFormatter: 'number',
        displayOrder: 2,
        width: null,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
      {
        id: 4,
        tableId: 1,
        propertyName: 'numericValue',
        headerName: 'Value',
        valueFormatter: 'number',
        displayOrder: 3,
        width: null,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
    ];

    fixture.componentRef.setInput('dataPoints', rowData);
    fixture.componentRef.setInput('columns', metricColumns);
    fixture.detectChanges();

    const rows = (
      component as unknown as {
        rowData: () => Record<string, unknown>[];
      }
    ).rowData();

    expect(rows).toHaveLength(2);
    expect(rows[0]['numericValue']).toBe(123.5);
    expect(rows[1]['numericValue']).toBe('');
  });
});
