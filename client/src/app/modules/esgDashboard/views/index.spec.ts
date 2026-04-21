import type { MockedObject } from 'vitest';
/* eslint-disable @typescript-eslint/no-explicit-any */

import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DataDashboardService } from 'app/modules/dataDashboards/services/data-dashboard.service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { of, throwError } from 'rxjs';
import {
  CardViewModel,
  ChartMetricViewModel,
  ChartTypeViewModel,
  ChartViewModel,
  DashboardViewModel,
  DataPointViewModel,
  MetricViewModel,
  SectionViewModel,
  TableViewModel,
  UnitOfMeasureViewModel,
} from '../../dataDashboards/viewmodels';
import { EsgDashboardIndex } from './index';

describe('EsgDashboardIndex', () => {
  let component: EsgDashboardIndex;
  let fixture: ComponentFixture<EsgDashboardIndex>;
  let mockCurrentUserService: Partial<MockedObject<CurrentUserService>>;
  let mockDataDashboardService: Partial<MockedObject<DataDashboardService>>;

  beforeEach(async () => {
    mockCurrentUserService = {
      getUser: vi.fn().mockReturnValue(of({ name: 'Test', claims: ['ESGDASHBOARD_ADMIN'] })),
    } as Partial<MockedObject<CurrentUserService>>;
    mockDataDashboardService = {
      getDashboards: vi.fn().mockReturnValue(of([])),
      getChartTypes: vi.fn().mockReturnValue(of([])),
      getCardTypes: vi.fn().mockReturnValue(of([])),
      getMetrics: vi.fn().mockReturnValue(of([])),
      getUnitOfMeasures: vi.fn().mockReturnValue(of([])),
      getDataPoints: vi.fn().mockReturnValue(of([])),
      getChartsByDashboard: vi.fn().mockReturnValue(of([])),
      getCardsByDashboard: vi.fn().mockReturnValue(of([])),
      getTablesByDashboard: vi.fn().mockReturnValue(of([])),
      getSectionsByDashboard: vi.fn().mockReturnValue(of([])),
      getChartMetrics: vi.fn().mockReturnValue(of([])),
      getDateOptionsByDashboard: vi.fn().mockReturnValue(of([])),
      getDateOptionsBySection: vi.fn().mockReturnValue(of([])),
    } as Partial<MockedObject<DataDashboardService>>;

    await TestBed.configureTestingModule({
      imports: [EsgDashboardIndex],
      providers: [
        { provide: CurrentUserService, useValue: mockCurrentUserService },
        { provide: DataDashboardService, useValue: mockDataDashboardService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(EsgDashboardIndex);
    component = fixture.componentInstance;

    mockDataDashboardService.getDashboards!.mockReturnValue(of([]));
    mockDataDashboardService.getChartTypes!.mockReturnValue(of([]));
    mockDataDashboardService.getCardTypes!.mockReturnValue(of([]));
    mockDataDashboardService.getMetrics!.mockReturnValue(of([]));
    mockDataDashboardService.getUnitOfMeasures!.mockReturnValue(of([]));
    mockDataDashboardService.getDataPoints!.mockReturnValue(of([]));
    mockDataDashboardService.getChartsByDashboard!.mockReturnValue(of([]));
    mockDataDashboardService.getCardsByDashboard!.mockReturnValue(of([]));
    mockDataDashboardService.getTablesByDashboard!.mockReturnValue(of([]));
    mockDataDashboardService.getChartMetrics!.mockReturnValue(of([]));
    mockDataDashboardService.getDateOptionsByDashboard!.mockReturnValue(of([]));
    mockDataDashboardService.getDateOptionsBySection!.mockReturnValue(of([]));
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

    mockDataDashboardService.getDashboards!.mockReturnValue(of(mockDashboards));
    mockDataDashboardService.getChartTypes!.mockReturnValue(of(mockChartTypes));
    mockDataDashboardService.getMetrics!.mockReturnValue(of(mockMetrics));
    mockDataDashboardService.getUnitOfMeasures!.mockReturnValue(of(mockUnitOfMeasures));
    mockDataDashboardService.getDataPoints!.mockReturnValue(of(mockDataPoints));

    component.ngOnInit();
    expect((component as any).isAdmin()).toBe(true);
    expect((component as any).dashboards()).toEqual(mockDashboards);
    expect((component as any).selectedDashboardId()).toBe(1);
  });

  it('should keep backend-provided dashboards and sort them by display order', () => {
    const mockDashboards = [
      {
        id: 1,
        name: 'Dashboard B',
        description: null,
        isPublic: false,
        displayOrder: 1,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
      {
        id: 2,
        name: 'Dashboard A',
        description: null,
        isPublic: true,
        displayOrder: 0,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as DashboardViewModel[];

    mockDataDashboardService.getDashboards!.mockReturnValue(of(mockDashboards));
    mockDataDashboardService.getChartTypes!.mockReturnValue(of([]));
    mockDataDashboardService.getMetrics!.mockReturnValue(of([]));
    mockDataDashboardService.getUnitOfMeasures!.mockReturnValue(of([]));
    mockDataDashboardService.getDataPoints!.mockReturnValue(of([]));

    component.ngOnInit();
    expect((component as any).dashboards()).toEqual([mockDashboards[1], mockDashboards[0]]);
  });

  it('should handle load dashboards error', () => {
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
    mockDataDashboardService.getDashboards!.mockReturnValue(
      throwError(() => new Error('Test error')),
    );

    component.ngOnInit();
    expect((component as any).isLoading()).toBe(false);
    expect(console.error).toHaveBeenCalledWith('Failed to load dashboards', expect.any(Error));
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
        content: null,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as ChartViewModel[];
    mockDataDashboardService.getChartsByDashboard!.mockReturnValue(of(mockCharts));

    (component as any).selectDashboard(1);
    expect((component as any).selectedDashboardId()).toBe(1);
    expect((component as any).charts()).toEqual(mockCharts);
  });

  it('should sort charts by display order without applying client-side visibility filters', () => {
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
        content: null,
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
        content: null,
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
        displayOrder: 2,
        refreshIntervalSeconds: 0,
        isActive: true,
        content: null,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as ChartViewModel[];
    mockDataDashboardService.getChartsByDashboard!.mockReturnValue(of(mockCharts));

    (component as any).selectDashboard(1);
    expect((component as any).charts().map((chart: ChartViewModel) => chart.id)).toEqual([2, 1, 3]);
  });

  it('should keep backend-provided sections and sort them by display order', () => {
    const mockSections = [
      {
        id: 1,
        dashboardId: 1,
        title: 'Visible Section',
        description: null,
        content: null,
        displayOrder: 0,
        columnCount: 2,
        columnSpan: 1,
        columnOffset: 0,
        isCollapsible: false,
        isCollapsedByDefault: false,
        constrainDateOptionsToDashboardRange: false,
        isActive: true,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
      {
        id: 2,
        dashboardId: 1,
        title: 'Hidden Section',
        description: null,
        content: null,
        displayOrder: 1,
        columnCount: 2,
        columnSpan: 1,
        columnOffset: 0,
        isCollapsible: false,
        isCollapsedByDefault: false,
        constrainDateOptionsToDashboardRange: false,
        isActive: false,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as SectionViewModel[];

    mockDataDashboardService.getSectionsByDashboard!.mockReturnValue(of(mockSections));

    (component as any).selectDashboard(1);

    expect((component as any).sections()).toEqual([mockSections[0], mockSections[1]]);
    expect((component as any).allDashboardContent()).toEqual([mockSections[0], mockSections[1]]);
  });

  it('should resolve the active dashboard range from the dashboard dropdown selection', () => {
    (component as any).onDateRangeChange({
      startDate: new Date(2026, 0, 1),
      endDate: new Date(2026, 2, 31),
    });

    expect((component as any).activeDashboardRange()).toEqual({
      startDate: new Date(2026, 0, 1),
      endDate: new Date(2026, 2, 31),
    });
  });

  it('should resolve the active dashboard range from the manual dashboard picker', () => {
    (component as any).selectedStartDate.set('2026-04-01');
    (component as any).selectedEndDate.set('2026-06-30');

    expect((component as any).activeDashboardRange()).toEqual({
      startDate: new Date(2026, 3, 1),
      endDate: new Date(2026, 5, 30),
    });
  });

  it('should not constrain section date options when the dashboard has no range selector', () => {
    (component as any).selectedDashboardId.set(7);
    (component as any).dashboards.set([
      {
        id: 7,
        name: 'ESG Overview',
        description: null,
        isPublic: true,
        displayOrder: 0,
        columnCount: 2,
        showDateRangePicker: false,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as DashboardViewModel[]);
    (component as any).dashboardDateOptions.set([]);

    expect((component as any).sectionDashboardRange()).toBeNull();
  });

  it('should constrain section date options when the dashboard has date options', () => {
    (component as any).selectedDashboardId.set(7);
    (component as any).dashboards.set([
      {
        id: 7,
        name: 'ESG Overview',
        description: null,
        isPublic: true,
        displayOrder: 0,
        columnCount: 2,
        showDateRangePicker: false,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as DashboardViewModel[]);
    (component as any).dashboardDateOptions.set([
      {
        id: 1,
        dashboardId: 7,
        sectionId: null,
        label: '2026 - Q1',
        dateRangeType: 'Quarterly',
        relativeCode: null,
        year: 2026,
        month: null,
        quarter: 1,
        customStartDate: '2026-01-01',
        customEndDate: '2026-03-31',
        displayOrder: 0,
        isDefault: true,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ]);

    expect((component as any).sectionDashboardRange()).toEqual(
      (component as any).activeDashboardRange(),
    );
  });

  it('should keep backend-provided cards and sort them by display order', () => {
    const mockCards = [
      {
        id: 1,
        dashboardId: 1,
        cardTypeId: 1,
        metricId: 1,
        sectionId: null,
        title: 'Visible Card',
        description: null,
        displayOrder: 0,
        isActive: true,
        prefix: null,
        suffix: null,
        columnSpan: 1,
        columnOffset: 0,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
      {
        id: 2,
        dashboardId: 1,
        cardTypeId: 1,
        metricId: 2,
        sectionId: null,
        title: 'Hidden Card',
        description: null,
        displayOrder: 1,
        isActive: false,
        prefix: null,
        suffix: null,
        columnSpan: 1,
        columnOffset: 0,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as CardViewModel[];

    mockDataDashboardService.getCardsByDashboard!.mockReturnValue(of(mockCards));

    (component as any).selectDashboard(1);

    expect((component as any).cards()).toEqual([mockCards[0], mockCards[1]]);
    expect((component as any).allDashboardContent()).toEqual([mockCards[0], mockCards[1]]);
  });

  it('should keep backend-provided tables and sort them by display order', () => {
    const mockTables = [
      {
        id: 1,
        dashboardId: 1,
        sectionId: null,
        metricId: 1,
        title: 'Visible Table',
        description: null,
        displayOrder: 0,
        isActive: true,
        columnSpan: 1,
        columnOffset: 0,
        backgroundColor: null,
        borderStyle: null,
        borderColor: null,
        showBorder: true,
        content: null,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
      {
        id: 2,
        dashboardId: 1,
        sectionId: null,
        metricId: 2,
        title: 'Hidden Table',
        description: null,
        displayOrder: 1,
        isActive: false,
        columnSpan: 1,
        columnOffset: 0,
        backgroundColor: null,
        borderStyle: null,
        borderColor: null,
        showBorder: true,
        content: null,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as TableViewModel[];

    mockDataDashboardService.getTablesByDashboard!.mockReturnValue(of(mockTables));

    (component as any).selectDashboard(1);

    expect((component as any).tables()).toEqual([mockTables[0], mockTables[1]]);
    expect((component as any).allDashboardContent()).toEqual([mockTables[0], mockTables[1]]);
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

  it('should identify table items without columns property', () => {
    const tableItem = {
      id: 7,
      dashboardId: 1,
      sectionId: null,
      metricId: null,
      title: 'Table item',
      description: null,
      displayOrder: 0,
      isActive: true,
      columnSpan: 1,
      columnOffset: 0,
      backgroundColor: 'bg-base-100',
      borderStyle: 'solid',
      borderColor: 'border-base-content',
      showBorder: true,
      content: null,
      createdUtc: 0,
      createdBy: '',
      modifiedUtc: 0,
      modifiedBy: '',
    };

    expect((component as any).isTable(tableItem)).toBe(true);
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

  it('should return all chart metrics in display order', () => {
    const fullMetrics = [
      {
        id: 1,
        chartId: 1,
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
        chartId: 1,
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
        chartId: 1,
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

    (component as any).chartMetrics.set(fullMetrics);

    expect((component as any).getChartMetrics(1)).toEqual([
      fullMetrics[1],
      fullMetrics[2],
      fullMetrics[0],
    ]);
  });

  it('should clamp dashboard item spans to the dashboard column count', () => {
    (component as any).selectedDashboardId.set(1);
    (component as any).dashboards.set([
      {
        id: 1,
        name: 'Environmental',
        description: null,
        isPublic: true,
        displayOrder: 0,
        columnCount: 3,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as DashboardViewModel[]);

    const classes = (component as any).getColumnClasses({
      id: 1,
      dashboardId: 1,
      sectionId: null,
      metricId: 1,
      title: 'Wide table',
      description: null,
      displayOrder: 0,
      isActive: true,
      columnSpan: 5,
      columnOffset: 0,
      backgroundColor: null,
      borderStyle: null,
      borderColor: null,
      showBorder: true,
      content: null,
      createdUtc: 0,
      createdBy: '',
      modifiedUtc: 0,
      modifiedBy: '',
    } as TableViewModel);

    expect(classes).toContain('lg:col-span-3');
    expect(classes).toContain('md:col-span-2');
    expect(classes).not.toContain('lg:col-span-5');
  });
});
