/* eslint-disable @typescript-eslint/no-explicit-any */

import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DataDashboardService } from 'app/modules/dataDashboards/services/data-dashboard.service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { of, throwError } from 'rxjs';
import {
  ChartMetricViewModel,
  ChartTypeViewModel,
  ChartViewModel,
  DashboardViewModel,
  DataPointViewModel,
  MetricViewModel,
  UnitOfMeasureViewModel,
} from '../../dataDashboards/viewmodels';
import { EsgDashboardIndex } from './index';

describe('EsgDashboardIndex', () => {
  let component: EsgDashboardIndex;
  let fixture: ComponentFixture<EsgDashboardIndex>;
  let mockCurrentUserService: jasmine.SpyObj<CurrentUserService>;
  let mockDataDashboardService: jasmine.SpyObj<DataDashboardService>;

  beforeEach(async () => {
    mockCurrentUserService = jasmine.createSpyObj('CurrentUserService', [], {
      getUser: jasmine
        .createSpy('getUser')
        .and.returnValue(of({ name: 'Test', claims: ['ESG_DASHBOARD_ADMIN'] })),
    });
    mockDataDashboardService = jasmine.createSpyObj('DataDashboardService', [
      'getDashboards',
      'getChartTypes',
      'getCardTypes',
      'getMetrics',
      'getUnitOfMeasures',
      'getDataPoints',
      'getChartsByDashboard',
      'getCardsByDashboard',
      'getChartMetrics',
    ]);

    await TestBed.configureTestingModule({
      imports: [EsgDashboardIndex],
      providers: [
        { provide: CurrentUserService, useValue: mockCurrentUserService },
        { provide: DataDashboardService, useValue: mockDataDashboardService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(EsgDashboardIndex);
    component = fixture.componentInstance;

    mockDataDashboardService.getDashboards.and.returnValue(of([]));
    mockDataDashboardService.getChartTypes.and.returnValue(of([]));
    mockDataDashboardService.getCardTypes.and.returnValue(of([]));
    mockDataDashboardService.getMetrics.and.returnValue(of([]));
    mockDataDashboardService.getUnitOfMeasures.and.returnValue(of([]));
    mockDataDashboardService.getDataPoints.and.returnValue(of([]));
    mockDataDashboardService.getChartsByDashboard.and.returnValue(of([]));
    mockDataDashboardService.getCardsByDashboard.and.returnValue(of([]));
    mockDataDashboardService.getChartMetrics.and.returnValue(of([]));
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should initialize admin status and load dashboards on init', () => {
    const mockDashboards = [
      {
        id: 1,
        name: 'Test Dashboard',
        description: null,
        isPublic: true,
        displayOrder: 0,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as DashboardViewModel[];
    const mockChartTypes = [
      {
        id: 1,
        code: 'bar',
        name: 'Bar',
        description: '',
        isActive: true,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as ChartTypeViewModel[];
    const mockMetrics = [
      {
        id: 1,
        name: 'Test Metric',
        categoryId: 1,
        unitOfMeasureId: 1,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as MetricViewModel[];
    const mockDataPoints = [
      {
        id: 1,
        metricId: 1,
        valueTypeId: 1,
        numericValue: 100,
        entryDateUtc: 0,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as DataPointViewModel[];
    const mockUnitOfMeasures = [
      {
        id: 1,
        name: 'kg',
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as UnitOfMeasureViewModel[];

    mockDataDashboardService.getDashboards.and.returnValue(of(mockDashboards));
    mockDataDashboardService.getChartTypes.and.returnValue(of(mockChartTypes));
    mockDataDashboardService.getMetrics.and.returnValue(of(mockMetrics));
    mockDataDashboardService.getUnitOfMeasures.and.returnValue(of(mockUnitOfMeasures));
    mockDataDashboardService.getDataPoints.and.returnValue(of(mockDataPoints));

    component.ngOnInit();
    expect((component as any).isAdmin()).toBe(true);
    expect((component as any).dashboards()).toEqual(mockDashboards);
    expect((component as any).selectedDashboardId()).toBe(1);
  });

  it('should filter public dashboards', () => {
    const mockDashboards = [
      {
        id: 1,
        name: 'Public',
        description: null,
        isPublic: true,
        displayOrder: 0,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
      {
        id: 2,
        name: 'Private',
        description: null,
        isPublic: false,
        displayOrder: 1,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as DashboardViewModel[];

    mockDataDashboardService.getDashboards.and.returnValue(of(mockDashboards));
    mockDataDashboardService.getChartTypes.and.returnValue(of([]));
    mockDataDashboardService.getMetrics.and.returnValue(of([]));
    mockDataDashboardService.getUnitOfMeasures.and.returnValue(of([]));
    mockDataDashboardService.getDataPoints.and.returnValue(of([]));

    component.ngOnInit();
    expect((component as any).dashboards()).toEqual([mockDashboards[0]]);
  });

  it('should handle load dashboards error', () => {
    spyOn(console, 'error');
    mockDataDashboardService.getDashboards.and.returnValue(
      throwError(() => new Error('Test error')),
    );

    component.ngOnInit();
    expect((component as any).isLoading()).toBe(false);
    expect(console.error).toHaveBeenCalledWith('Failed to load dashboards', jasmine.any(Error));
  });

  it('should select dashboard and load charts', () => {
    const mockCharts = [
      {
        id: 1,
        dashboardId: 1,
        chartTypeId: 1,
        title: 'Test Chart',
        description: null,
        displayOrder: 0,
        refreshIntervalSeconds: 0,
        isActive: true,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as ChartViewModel[];
    mockDataDashboardService.getChartsByDashboard.and.returnValue(of(mockCharts));

    (component as any).selectDashboard(1);
    expect((component as any).selectedDashboardId()).toBe(1);
    expect((component as any).charts()).toEqual(mockCharts);
  });

  it('should filter active charts and sort by display order', () => {
    const mockCharts = [
      {
        id: 1,
        dashboardId: 1,
        chartTypeId: 1,
        title: 'Chart 1',
        description: null,
        displayOrder: 1,
        refreshIntervalSeconds: 0,
        isActive: true,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
      {
        id: 2,
        dashboardId: 1,
        chartTypeId: 1,
        title: 'Chart 2',
        description: null,
        displayOrder: 0,
        refreshIntervalSeconds: 0,
        isActive: false,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
      {
        id: 3,
        dashboardId: 1,
        chartTypeId: 1,
        title: 'Chart 3',
        description: null,
        displayOrder: 0,
        refreshIntervalSeconds: 0,
        isActive: true,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as ChartViewModel[];
    mockDataDashboardService.getChartsByDashboard.and.returnValue(of(mockCharts));

    (component as any).selectDashboard(1);
    expect((component as any).charts()).toEqual([mockCharts[2], mockCharts[0]]);
  });

  it('should compute selected dashboard', () => {
    (component as any).dashboards.set([
      {
        id: 1,
        name: 'Test',
        description: null,
        isPublic: true,
        displayOrder: 0,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as DashboardViewModel[]);
    (component as any).selectedDashboardId.set(1);
    expect((component as any).selectedDashboard()!.name).toBe('Test');
  });

  it('should return null for non-existent dashboard', () => {
    (component as any).selectedDashboardId.set(999);
    expect((component as any).selectedDashboard()).toBe(null);
  });

  it('should compute metric names map', () => {
    (component as any).metrics.set([
      {
        id: 1,
        name: 'Metric 1',
        categoryId: 1,
        unitOfMeasureId: 1,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
      {
        id: 2,
        name: 'Metric 2',
        categoryId: 1,
        unitOfMeasureId: 1,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as MetricViewModel[]);
    const map = (component as any).metricNamesMap();
    expect(map.get(1)).toBe('Metric 1');
    expect(map.get(2)).toBe('Metric 2');
  });

  it('should get chart type code', () => {
    (component as any).chartTypes.set([
      {
        id: 1,
        code: 'bar',
        name: 'Bar',
        description: '',
        isActive: true,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
      {
        id: 2,
        code: 'line',
        name: 'Line',
        description: '',
        isActive: true,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as ChartTypeViewModel[]);
    expect((component as any).getChartTypeCode(1)).toBe('bar');
    expect((component as any).getChartTypeCode(2)).toBe('line');
    expect((component as any).getChartTypeCode(999)).toBe('bar');
  });

  it('should get chart metrics for chart id', () => {
    const fullMetrics = [
      {
        id: 1,
        chartId: 1,
        metricId: 1,
        displayOrder: 0,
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
        chartId: 1,
        metricId: 2,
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
      {
        id: 3,
        chartId: 2,
        metricId: 3,
        displayOrder: 0,
        isVisibleByDefault: true,
        color: null,
        chartType: null,
        yAxisId: null,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ];
    (component as any).chartMetrics.set(fullMetrics as ChartMetricViewModel[]);
    expect((component as any).chartMetrics().length).toBe(3);
  });
});
