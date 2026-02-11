import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { ChartMetricViewModel, DataPointViewModel } from '../../../dataDashboards/viewmodels';
import { ChartFormComponent } from './chart-form';
import { DASHBOARD_RICH_TEXT_TOOLBAR_CONFIG } from './rich-text-toolbar-config';

describe('ChartFormComponent', () => {
  let component: ChartFormComponent;
  let fixture: ComponentFixture<ChartFormComponent>;
  type ChartFormTestAccess = ChartFormComponent & {
    selectedStartDate: { (): string; set: (value: string) => void };
    selectedEndDate: { (): string; set: (value: string) => void };
    filteredPreviewDataPoints: () => DataPointViewModel[];
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ChartFormComponent],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(ChartFormComponent);
    component = fixture.componentInstance;

    fixture.componentRef.setInput('isOpen', true);
    fixture.componentRef.setInput('metrics', [] as ChartMetricViewModel[]);
    fixture.componentRef.setInput('metricNames', new Map<number, string>());
    fixture.componentRef.setInput('unitOfMeasures', new Map<number, string>());
    fixture.componentRef.setInput('dataPoints', [] as DataPointViewModel[]);
    fixture.componentRef.setInput('getChartTypeCode', () => 'bar');
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should pass the shared toolbar config to the editor', () => {
    const editor = fixture.debugElement.query(By.directive(RichTextEditor))
      .componentInstance as RichTextEditor;
    expect(editor.toolbarConfig()).toEqual(DASHBOARD_RICH_TEXT_TOOLBAR_CONFIG);
  });

  it('should filter preview data points by chart metrics and selected date range', () => {
    const testAccess = component as ChartFormTestAccess;
    const metrics: ChartMetricViewModel[] = [
      {
        id: 1,
        chartId: 1,
        metricId: 101,
        displayOrder: 0,
        isVisibleByDefault: true,
        color: null,
        chartType: null,
        yAxisId: null,
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
    ];
    const dataPoints: DataPointViewModel[] = [
      {
        id: 1,
        metricId: 101,
        valueTypeId: 1,
        numericValue: 10,
        textValue: null,
        entryDateUtc: Date.parse('2025-06-01T12:00:00.000Z'),
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
      {
        id: 2,
        metricId: 101,
        valueTypeId: 1,
        numericValue: 20,
        textValue: null,
        entryDateUtc: Date.parse('2024-01-01T12:00:00.000Z'),
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
      {
        id: 3,
        metricId: 202,
        valueTypeId: 1,
        numericValue: 30,
        textValue: null,
        entryDateUtc: Date.parse('2025-06-01T12:00:00.000Z'),
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
    ];

    fixture.componentRef.setInput('metrics', metrics);
    fixture.componentRef.setInput('metricNames', new Map<number, string>([[101, 'Metric 101']]));
    fixture.componentRef.setInput('dataPoints', dataPoints);
    testAccess.selectedStartDate.set('2025-01-01');
    testAccess.selectedEndDate.set('2025-12-31');
    fixture.detectChanges();

    const filteredData = testAccess.filteredPreviewDataPoints();
    expect(filteredData).toHaveLength(1);
    expect(filteredData[0].id).toBe(1);
  });
});
