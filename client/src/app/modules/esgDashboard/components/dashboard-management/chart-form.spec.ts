import { CommonModule } from '@angular/common';
import { Component, provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { ChartMetricViewModel, DataPointViewModel } from '../../../dataDashboards/viewmodels';
import { ChartFormComponent } from './chart-form';
import { DASHBOARD_RICH_TEXT_TOOLBAR_CONFIG } from './rich-text-toolbar-config';

// Mock heavy libraries to prevent overhead of initializing ECharts and AG-Grid in tests
vi.mock('echarts', () => ({
  init: vi.fn(() => ({
    setOption: vi.fn(),
    resize: vi.fn(),
    dispose: vi.fn(),
    on: vi.fn(),
    off: vi.fn(),
  })),
}));

vi.mock('ag-grid-angular', () => ({
  AgGridAngular: class MockAgGridAngular {},
}));

vi.mock('ag-grid-enterprise', () => ({
  colorSchemeDark: {},
  themeQuartz: { withPart: vi.fn().mockReturnValue({ withPart: vi.fn().mockReturnValue({}) }) },
}));

@Component({
  template: `
    <app-chart-form
      [isOpen]="isOpen"
      [metrics]="metrics"
      [metricNames]="metricNames"
      [unitOfMeasures]="unitOfMeasures"
      [dataPoints]="dataPoints"
      [getChartTypeCode]="getChartTypeCode" />
  `,
  imports: [ChartFormComponent, CommonModule],
})
class HostComponent {
  isOpen = true;
  metrics: ChartMetricViewModel[] = [];
  metricNames = new Map<number, string>();
  unitOfMeasures = new Map<number, string>();
  dataPoints: DataPointViewModel[] = [];
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  getChartTypeCode = (id: number) => 'bar';
}

describe('ChartFormComponent', () => {
  let fixture: ComponentFixture<HostComponent>;
  let component: ChartFormComponent;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [HostComponent],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(HostComponent);
    fixture.detectChanges();
    component = fixture.debugElement.query(By.directive(ChartFormComponent)).componentInstance;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should pass the shared toolbar config to the editor', () => {
    const editor = fixture.debugElement.query(By.directive(RichTextEditor)).componentInstance;
    expect(editor.toolbarConfig()).toBe(DASHBOARD_RICH_TEXT_TOOLBAR_CONFIG);
  });

  it('should filter preview data points by chart metrics and selected date range', () => {
    const mockMetrics: ChartMetricViewModel[] = [
      {
        id: 1,
        chartId: 1,
        metricId: 101,
        color: '#ff0000',
        displayOrder: 1,
        label: 'Metric A',
      } as unknown as ChartMetricViewModel,
    ];

    const mockDataPoints: DataPointViewModel[] = [
      {
        id: 1,
        metricId: 101,
        numericValue: 10,
        entryDateUtc: 1704067200000,
        isDeleted: false,
      } as unknown as DataPointViewModel,
    ];

    fixture.componentInstance.metrics = mockMetrics;
    fixture.componentInstance.dataPoints = mockDataPoints;
    fixture.detectChanges();

    const access = component as unknown as {
      selectedStartDate: { set(value: string): void };
      selectedEndDate: { set(value: string): void };
      filteredPreviewDataPoints(): DataPointViewModel[];
    };

    access.selectedStartDate.set('2024-01-01');
    access.selectedEndDate.set('2024-01-01');
    fixture.detectChanges();

    const filtered = access.filteredPreviewDataPoints();
    expect(filtered.length).toBe(1);
  });
});
