import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  DataPointViewModel,
  MetricViewModel,
  SectionViewModel,
  TableViewModel,
} from '../../../dataDashboards/viewmodels';
import { TableFormComponent } from './table-form';

describe('TableFormComponent', () => {
  let component: TableFormComponent;
  let fixture: ComponentFixture<TableFormComponent>;

  const metrics: MetricViewModel[] = [
    {
      id: 10,
      categoryId: 1,
      name: 'Scope 1',
      dataType: 'Numeric',
      unitOfMeasureId: 1,
      createdUtc: 0,
      createdBy: 'user',
      modifiedUtc: 0,
      modifiedBy: 'user',
    },
    {
      id: 20,
      categoryId: 1,
      name: 'Scope 2',
      dataType: 'Numeric',
      unitOfMeasureId: 1,
      createdUtc: 0,
      createdBy: 'user',
      modifiedUtc: 0,
      modifiedBy: 'user',
    },
  ];

  const sections: SectionViewModel[] = [];
  const dataPoints: DataPointViewModel[] = [];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TableFormComponent],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TableFormComponent);
    component = fixture.componentInstance;

    fixture.componentRef.setInput('isOpen', true);
    fixture.componentRef.setInput('metrics', metrics);
    fixture.componentRef.setInput('sections', sections);
    fixture.componentRef.setInput('dataPoints', dataPoints);
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should initialize with default columns when creating', () => {
    const columnForms = (component as unknown as { columnForms: { length: number } }).columnForms;
    expect(columnForms.length).toBe(2);
  });

  it('should parse stored JSON content and load table columns when editing', () => {
    const table: TableViewModel = {
      id: 42,
      dashboardId: 5,
      sectionId: null,
      metricId: 10,
      title: 'Fleet Table',
      description: null,
      displayOrder: 0,
      isActive: true,
      columnSpan: 1,
      columnOffset: 0,
      backgroundColor: 'bg-base-100',
      borderStyle: 'solid',
      borderColor: 'border-base-content',
      showBorder: true,
      content:
        '{"type":"doc","content":[{"type":"paragraph","content":[{"type":"text","text":"Fleet content"}]}]}',
      createdUtc: 0,
      createdBy: 'user',
      modifiedUtc: 0,
      modifiedBy: 'user',
      columns: [
        {
          id: 1,
          tableId: 42,
          propertyName: 'entryDateUtc',
          headerName: 'Date',
          valueFormatter: 'date',
          displayOrder: 0,
          width: 120,
          createdUtc: 0,
          createdBy: 'user',
          modifiedUtc: 0,
          modifiedBy: 'user',
        },
      ],
    };

    fixture.componentRef.setInput('isOpen', false);
    fixture.componentRef.setInput('isEditing', true);
    fixture.componentRef.setInput('tableObj', table);
    fixture.detectChanges();

    fixture.componentRef.setInput('isOpen', true);
    fixture.detectChanges();

    const tableForm = (
      component as unknown as {
        tableForm: { controls: { content: { value: unknown } } };
      }
    ).tableForm;
    const columnForms = (component as unknown as { columnForms: { length: number } }).columnForms;

    expect(typeof tableForm.controls.content.value).toBe('object');
    expect(columnForms.length).toBe(1);
  });

  it('should add metric columns when metrics are assigned', () => {
    (
      component as unknown as {
        onMetricSelected: (metric: MetricViewModel) => void;
      }
    ).onMetricSelected(metrics[0]);
    (
      component as unknown as {
        onMetricSelected: (metric: MetricViewModel) => void;
      }
    ).onMetricSelected(metrics[1]);

    const columnForms = (
      component as unknown as {
        columnForms: {
          controls: { controls: { propertyName: { value: string } } }[];
        };
      }
    ).columnForms;

    const metricPropertyNames = columnForms.controls
      .map((column) => column.controls.propertyName.value)
      .filter((propertyName) => propertyName.startsWith('metric:'));

    expect(metricPropertyNames).toContain('metric:10');
    expect(metricPropertyNames).toContain('metric:20');
  });

  it('should only include selected metrics in column property options', () => {
    (
      component as unknown as {
        onMetricSelected: (metric: MetricViewModel) => void;
      }
    ).onMetricSelected(metrics[0]);

    const options = (
      component as unknown as {
        propertyOptions: () => { value: string }[];
      }
    ).propertyOptions();

    const metricOptionValues = options
      .map((option) => option.value)
      .filter((value) => value.startsWith('metric:'));

    expect(metricOptionValues).toContain('metric:10');
    expect(metricOptionValues).not.toContain('metric:20');
  });

  it('should sort available metrics alphabetically', () => {
    const availableMetrics = (
      component as unknown as {
        availableMetricsForSelection: () => MetricViewModel[];
      }
    ).availableMetricsForSelection();

    expect(availableMetrics.map((metric) => metric.name)).toEqual(['Scope 1', 'Scope 2']);
  });
});
