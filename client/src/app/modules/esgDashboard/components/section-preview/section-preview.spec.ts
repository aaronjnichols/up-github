import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DataDashboardService } from 'app/modules/dataDashboards/services/data-dashboard.service';
import { of } from 'rxjs';
import {
  CardViewModel,
  ChartMetricViewModel,
  SectionViewModel,
} from '../../../dataDashboards/viewmodels';
import { SectionPreviewComponent } from './section-preview';

describe('SectionPreviewComponent', () => {
  let component: SectionPreviewComponent;
  let fixture: ComponentFixture<SectionPreviewComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SectionPreviewComponent],
      providers: [
        provideZonelessChangeDetection(),
        {
          provide: DataDashboardService,
          useValue: {
            getDateOptionsBySection: vi.fn().mockReturnValue(of([])),
            getDataPoints: vi.fn().mockReturnValue(of([])),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(SectionPreviewComponent);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('section', {
      id: 10,
      dashboardId: 1,
      title: 'Scope 3',
      description: null,
      content: null,
      displayOrder: 0,
      columnCount: 2,
      columnSpan: 1,
      columnOffset: 0,
      isCollapsible: false,
      isCollapsedByDefault: false,
      isActive: true,
      createdUtc: 0,
      createdBy: '',
      modifiedUtc: 0,
      modifiedBy: '',
    } as SectionViewModel);
    fixture.componentRef.setInput('cards', []);
    fixture.componentRef.setInput('charts', []);
    fixture.componentRef.setInput('tables', []);
    fixture.componentRef.setInput('chartTypes', []);
    fixture.componentRef.setInput('cardTypes', []);
    fixture.componentRef.setInput('chartMetrics', []);
    fixture.componentRef.setInput('cardAggregations', new Map());
    fixture.componentRef.setInput('dataPoints', []);
    fixture.componentRef.setInput('metricNamesMap', new Map());
    fixture.componentRef.setInput('unitOfMeasuresMap', new Map());
    fixture.detectChanges();
  });

  it('should return all chart metrics in display order', () => {
    const metrics = [
      {
        id: 1,
        chartId: 7,
        metricId: 1,
        displayOrder: 2,
        isVisibleByDefault: true,
        color: null,
        chartType: null,
        yAxisId: null,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
      {
        id: 2,
        chartId: 7,
        metricId: 2,
        displayOrder: 0,
        isVisibleByDefault: false,
        color: null,
        chartType: null,
        yAxisId: null,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
      {
        id: 3,
        chartId: 7,
        metricId: 3,
        displayOrder: 1,
        isVisibleByDefault: true,
        color: null,
        chartType: null,
        yAxisId: null,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as ChartMetricViewModel[];

    fixture.componentRef.setInput('chartMetrics', metrics);
    fixture.detectChanges();

    expect(component['getChartMetrics'](7)).toEqual([metrics[1], metrics[2], metrics[0]]);
  });

  it('should clamp item spans to the section column count', () => {
    fixture.componentRef.setInput('section', {
      ...component['section'](),
      columnCount: 3,
    } as SectionViewModel);

    const classes = component['getColumnClasses']({
      id: 1,
      dashboardId: 1,
      cardTypeId: 1,
      metricId: 1,
      sectionId: 10,
      title: 'Wide card',
      description: null,
      displayOrder: 0,
      isActive: true,
      prefix: null,
      suffix: null,
      columnSpan: 4,
      columnOffset: 0,
      createdUtc: 0,
      createdBy: '',
      modifiedUtc: 0,
      modifiedBy: '',
    } as CardViewModel);

    expect(classes).toContain('lg:col-span-3');
    expect(classes).toContain('md:col-span-2');
    expect(classes).not.toContain('lg:col-span-4');
  });
});
